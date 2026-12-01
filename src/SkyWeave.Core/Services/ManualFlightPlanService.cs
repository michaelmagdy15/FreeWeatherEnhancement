using SkyWeave.Core.Builders;
using SkyWeave.Core.Fetchers;
using SkyWeave.Core.Models;

namespace SkyWeave.Core.Services;

public sealed record ManualFlightPlanRequest(
    string OriginIcao,
    string DestinationIcao,
    double CruiseAltitudeFt = 32000,
    string? AlternateIcao = null,
    string? AircraftType = null,
    string? IntermediateWaypointsCsv = null);

public sealed record RouteWaypointWeatherUpdate(
    string Identifier,
    double Latitude,
    double Longitude,
    double AltitudeFt,
    double WindDirectionDeg,
    double WindSpeedKt,
    double TemperatureC,
    int CloudLayerCount,
    string? MetarSummary = null);

public sealed record RouteWeatherRefreshSummary(
    string Origin,
    string Destination,
    int WaypointsUpdated,
    int CloudLayersFound,
    double AverageHeadwindKt,
    string OriginSummary,
    string DestinationSummary,
    DateTime RefreshedUtc,
    DateTime? NextRefreshUtc,
    int RefreshCount,
    IReadOnlyList<RouteWaypointWeatherUpdate> Samples);

/// <summary>
/// Builds operational <see cref="SimBriefPlan"/> routes from manual From/To ICAO inputs
/// and periodically refreshes METAR, winds aloft, temperature, and cloud layers along
/// the active route corridor.
/// </summary>
public class ManualFlightPlanService
{
    private const double EarthRadiusNm = 3440.065;
    private readonly StationFinder _stationFinder;
    private readonly MetarFetcher? _metarFetcher;
    private readonly WindsAloftFetcher? _windsAloftFetcher;
    private readonly WeatherCache? _cache;
    private readonly CloudLayerBuilder _cloudLayerBuilder = new();
    private readonly RouteHazardAnalyzer _hazardAnalyzer = new();

    public ManualFlightPlanService(
        StationFinder stationFinder,
        MetarFetcher? metarFetcher = null,
        WindsAloftFetcher? windsAloftFetcher = null,
        WeatherCache? cache = null)
    {
        _stationFinder = stationFinder ?? throw new ArgumentNullException(nameof(stationFinder));
        _metarFetcher = metarFetcher;
        _windsAloftFetcher = windsAloftFetcher;
        _cache = cache;
    }

    public async Task<(bool Success, SimBriefPlan? Plan, string? Error)> BuildManualPlanAsync(
        ManualFlightPlanRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            return (false, null, "Flight plan request is required.");

        var originIcao = NormalizeIcao(request.OriginIcao);
        var destIcao = NormalizeIcao(request.DestinationIcao);

        if (originIcao.Length < 3 || destIcao.Length < 3)
            return (false, null, "Both Origin (From) and Destination (To) ICAO codes are required (3-4 letters).");

        if (string.Equals(originIcao, destIcao, StringComparison.OrdinalIgnoreCase))
            return (false, null, "Origin and Destination airports must be different.");

        var originAirport = await ResolveAirportAsync(originIcao, ct);
        if (originAirport == null)
            return (false, null, $"Origin airport '{originIcao}' not found in airport database or live METAR feed.");

        var destAirport = await ResolveAirportAsync(destIcao, ct);
        if (destAirport == null)
            return (false, null, $"Destination airport '{destIcao}' not found in airport database or live METAR feed.");

        var altIcao = NormalizeIcao(request.AlternateIcao);
        var aircraftType = string.IsNullOrWhiteSpace(request.AircraftType)
            ? "MANUAL"
            : request.AircraftType.Trim().ToUpperInvariant();
        var cruiseAlt = Math.Clamp(
            double.IsFinite(request.CruiseAltitudeFt) && request.CruiseAltitudeFt > 0 ? request.CruiseAltitudeFt : 32000.0,
            1500.0,
            45000.0);

        // Anchor nodes: Origin -> valid optional intermediate airports -> Destination
        var anchors = new List<AirportData> { originAirport };
        if (!string.IsNullOrWhiteSpace(request.IntermediateWaypointsCsv))
        {
            var tokens = request.IntermediateWaypointsCsv
                .Split(new[] { ',', ' ', ';', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawToken in tokens)
            {
                var code = NormalizeIcao(rawToken);
                if (code.Length is < 3 or > 4 ||
                    string.Equals(code, originIcao, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(code, destIcao, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var via = _stationFinder.FindStation(code);
                if (via != null && !anchors.Any(a => string.Equals(a.IcaoId, via.IcaoId, StringComparison.OrdinalIgnoreCase)))
                {
                    anchors.Add(via);
                }
            }
        }
        anchors.Add(destAirport);

        double totalDistNm = 0;
        for (int i = 0; i < anchors.Count - 1; i++)
        {
            totalDistNm += StationFinder.CalculateDistance(
                anchors[i].Latitude, anchors[i].Longitude,
                anchors[i + 1].Latitude, anchors[i + 1].Longitude);
        }

        // Interpolate along each leg so routes always have origin, climb/cruise/descent enroute points, and destination.
        var waypoints = new List<SimBriefWaypoint>();
        double cumulativeDistNm = 0;
        int intermediateIdx = 1;

        for (int leg = 0; leg < anchors.Count - 1; leg++)
        {
            var a = anchors[leg];
            var b = anchors[leg + 1];
            double legDist = StationFinder.CalculateDistance(a.Latitude, a.Longitude, b.Latitude, b.Longitude);

            if (leg == 0)
            {
                waypoints.Add(new SimBriefWaypoint
                {
                    Identifier = a.IcaoId,
                    Latitude = a.Latitude,
                    Longitude = a.Longitude,
                    AltitudeFt = Math.Max(0, a.ElevationFeet),
                    TemperatureC = EstimateIsaTempC(Math.Max(0, a.ElevationFeet)),
                    Stage = WaypointStage.Climb
                });
            }
            else
            {
                double fracTotal = totalDistNm > 0 ? cumulativeDistNm / totalDistNm : 0.5;
                var stage = fracTotal < 0.18 ? WaypointStage.Climb : fracTotal > 0.82 ? WaypointStage.Descent : WaypointStage.Cruise;
                waypoints.Add(new SimBriefWaypoint
                {
                    Identifier = a.IcaoId,
                    Latitude = a.Latitude,
                    Longitude = a.Longitude,
                    AltitudeFt = cruiseAlt,
                    TemperatureC = EstimateIsaTempC(cruiseAlt),
                    Stage = stage
                });
            }

            int subSegments = anchors.Count == 2
                ? Math.Clamp((int)Math.Ceiling(legDist / 100.0), totalDistNm > 40 ? 4 : 2, 12)
                : Math.Clamp((int)Math.Ceiling(legDist / 120.0), 1, 6);

            for (int s = 1; s < subSegments; s++)
            {
                if (waypoints.Count >= 15) break;

                double legFrac = (double)s / subSegments;
                var pt = InterpolateGreatCircle(a.Latitude, a.Longitude, b.Latitude, b.Longitude, legFrac);
                double routeFrac = totalDistNm > 0 ? (cumulativeDistNm + legDist * legFrac) / totalDistNm : legFrac;

                WaypointStage stage;
                double altFt;
                string id;
                if (routeFrac <= 0.18)
                {
                    stage = WaypointStage.Climb;
                    altFt = Math.Round(a.ElevationFeet + (cruiseAlt - a.ElevationFeet) * Math.Min(1.0, routeFrac / 0.18));
                    id = intermediateIdx == 1 && totalDistNm > 40 ? "TOC" : $"WP{intermediateIdx:D2}";
                }
                else if (routeFrac >= 0.82)
                {
                    stage = WaypointStage.Descent;
                    double descFrac = (1.0 - routeFrac) / 0.18;
                    altFt = Math.Round(destAirport.ElevationFeet + (cruiseAlt - destAirport.ElevationFeet) * Math.Clamp(descFrac, 0.0, 1.0));
                    id = totalDistNm > 40 && s == subSegments - 1 ? "TOD" : $"WP{intermediateIdx:D2}";
                }
                else
                {
                    stage = WaypointStage.Cruise;
                    altFt = cruiseAlt;
                    id = $"WP{intermediateIdx:D2}";
                }

                waypoints.Add(new SimBriefWaypoint
                {
                    Identifier = id,
                    Latitude = Math.Round(pt.Lat, 4),
                    Longitude = Math.Round(pt.Lon, 4),
                    AltitudeFt = altFt,
                    TemperatureC = EstimateIsaTempC(altFt),
                    Stage = stage
                });
                intermediateIdx++;
            }

            cumulativeDistNm += legDist;
        }

        waypoints.Add(new SimBriefWaypoint
        {
            Identifier = destAirport.IcaoId,
            Latitude = destAirport.Latitude,
            Longitude = destAirport.Longitude,
            AltitudeFt = Math.Max(0, destAirport.ElevationFeet),
            TemperatureC = EstimateIsaTempC(Math.Max(0, destAirport.ElevationFeet)),
            Stage = WaypointStage.Descent
        });

        double estGroundSpeedKt = cruiseAlt >= 18000 ? 420.0 : cruiseAlt >= 10000 ? 220.0 : 135.0;
        double eteMinutes = Math.Max(15.0, Math.Round((totalDistNm / estGroundSpeedKt) * 60.0));
        string routeString = string.Join(" DCT ", anchors.Select(a => a.IcaoId));

        var plan = new SimBriefPlan
        {
            Origin = originAirport.IcaoId,
            Destination = destAirport.IcaoId,
            Alternate = altIcao,
            CruiseAltitudeFt = cruiseAlt,
            FlightNumber = $"MAN-{originAirport.IcaoId}-{destAirport.IcaoId}",
            AircraftType = aircraftType,
            RouteString = routeString,
            EstimatedTimeEnrouteMinutes = eteMinutes,
            AiracCycle = "MANUAL",
            NavigraphAirac = "Manual Route",
            Waypoints = waypoints
        };

        return (true, plan, null);
    }

    public async Task<RouteWeatherRefreshSummary> RefreshRouteWeatherAsync(
        SimBriefPlan plan,
        TimeSpan? nextRefreshInterval = null,
        int refreshCount = 1,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var refreshedUtc = DateTime.UtcNow;
        DateTime? nextUtc = nextRefreshInterval.HasValue && nextRefreshInterval.Value > TimeSpan.Zero
            ? refreshedUtc + nextRefreshInterval.Value
            : null;

        if (plan.Waypoints.Count == 0)
        {
            return new RouteWeatherRefreshSummary(
                plan.Origin,
                plan.Destination,
                WaypointsUpdated: 0,
                CloudLayersFound: 0,
                AverageHeadwindKt: 0,
                OriginSummary: $"{plan.Origin}: No waypoints",
                DestinationSummary: $"{plan.Destination}: No waypoints",
                RefreshedUtc: refreshedUtc,
                NextRefreshUtc: nextUtc,
                RefreshCount: refreshCount,
                Samples: Array.Empty<RouteWaypointWeatherUpdate>());
        }

        var originMetarTask = FetchStationMetarAsync(plan.Origin);
        var destMetarTask = FetchStationMetarAsync(plan.Destination);

        var sampleIndices = SelectSampleIndices(plan.Waypoints.Count, maxSamples: 6);
        var sampleTasks = sampleIndices.Select(async idx =>
        {
            var wp = plan.Waypoints[idx];
            var winds = await FetchWindsForPointAsync(wp.Latitude, wp.Longitude);
            return (Index: idx, Waypoint: wp, Winds: winds);
        }).ToList();

        await Task.WhenAll(originMetarTask, destMetarTask);
        var sampleResults = await Task.WhenAll(sampleTasks);

        var originMetar = await originMetarTask;
        var destMetar = await destMetarTask;

        // Populate every waypoint on the route from the nearest fetched winds-aloft column
        var validWinds = sampleResults
            .Where(s => s.Winds != null && s.Winds.PressureLevels.Count > 0)
            .Select(s => (s.Waypoint.Latitude, s.Waypoint.Longitude, Winds: s.Winds!))
            .ToList();

        for (int i = 0; i < plan.Waypoints.Count; i++)
        {
            var wp = plan.Waypoints[i];
            if (i == 0 && originMetar != null)
            {
                wp.WindDirection = originMetar.WindDirectionDegrees;
                wp.WindSpeedKt = originMetar.WindSpeedKnots;
                wp.TemperatureC = originMetar.TemperatureCelsius;
                continue;
            }

            if (i == plan.Waypoints.Count - 1 && destMetar != null)
            {
                wp.WindDirection = destMetar.WindDirectionDegrees;
                wp.WindSpeedKt = destMetar.WindSpeedKnots;
                wp.TemperatureC = destMetar.TemperatureCelsius;
                continue;
            }

            if (validWinds.Count > 0)
            {
                var nearest = validWinds.MinBy(v => StationFinder.CalculateDistance(wp.Latitude, wp.Longitude, v.Latitude, v.Longitude));
                var (dir, spd, tempC) = InterpolateAtAltitude(nearest.Winds, wp.AltitudeFt);
                wp.WindDirection = Math.Round(dir, 0);
                wp.WindSpeedKt = Math.Round(spd, 0);
                wp.TemperatureC = Math.Round(tempC, 1);
            }
        }

        int maxCloudLayers = 0;
        var sampleUpdates = new List<RouteWaypointWeatherUpdate>(sampleResults.Length);
        foreach (var sample in sampleResults)
        {
            var wp = sample.Waypoint;
            int cloudCount = 0;
            string? summaryText = null;

            MetarData? stationMetar = sample.Index == 0
                ? originMetar
                : sample.Index == plan.Waypoints.Count - 1
                    ? destMetar
                    : null;

            double elevFt = sample.Index == 0 || sample.Index == plan.Waypoints.Count - 1
                ? wp.AltitudeFt
                : 0;

            if (stationMetar != null || sample.Winds != null)
            {
                var layers = _cloudLayerBuilder.BuildCloudLayers(
                    stationMetar ?? new MetarData { StationId = wp.Identifier },
                    sample.Winds,
                    elevFt);
                cloudCount = layers.Count;
                if (cloudCount > maxCloudLayers)
                    maxCloudLayers = cloudCount;
            }

            if (stationMetar != null)
            {
                summaryText = FormatMetarSummary(stationMetar);
            }

            sampleUpdates.Add(new RouteWaypointWeatherUpdate(
                wp.Identifier,
                wp.Latitude,
                wp.Longitude,
                wp.AltitudeFt,
                wp.WindDirection,
                wp.WindSpeedKt,
                wp.TemperatureC,
                cloudCount,
                summaryText));
        }

        var routeProfile = _hazardAnalyzer.AnalyzeRoute(plan);
        var originSummary = originMetar != null ? FormatMetarSummary(originMetar) : $"{plan.Origin}: Winds {plan.Waypoints[0].WindDirection:000}/{plan.Waypoints[0].WindSpeedKt:00}KT";
        var destWp = plan.Waypoints[^1];
        var destSummary = destMetar != null ? FormatMetarSummary(destMetar) : $"{plan.Destination}: Winds {destWp.WindDirection:000}/{destWp.WindSpeedKt:00}KT";

        return new RouteWeatherRefreshSummary(
            plan.Origin,
            plan.Destination,
            plan.Waypoints.Count,
            maxCloudLayers,
            routeProfile.AverageHeadwindKt,
            originSummary,
            destSummary,
            refreshedUtc,
            nextUtc,
            refreshCount,
            sampleUpdates);
    }

    private async Task<AirportData?> ResolveAirportAsync(string icao, CancellationToken ct)
    {
        var airport = _stationFinder.FindStation(icao);
        if (airport != null) return airport;

        if (_metarFetcher == null) return null;
        try
        {
            var metar = await FetchStationMetarAsync(icao);
            if (metar?.Latitude != null && metar.Longitude != null)
            {
                return new AirportData
                {
                    IcaoId = icao,
                    Name = metar.StationName ?? icao,
                    Latitude = metar.Latitude.Value,
                    Longitude = metar.Longitude.Value,
                    ElevationFeet = (int)Math.Round((metar.ElevationMeters ?? 0.0) * WeatherUnits.MetersToFeet)
                };
            }
        }
        catch
        {
            // Return null below
        }
        return null;
    }

    private async Task<MetarData?> FetchStationMetarAsync(string icao)
    {
        if (_metarFetcher == null || string.IsNullOrWhiteSpace(icao))
            return null;

        var clean = NormalizeIcao(icao);
        try
        {
            if (_cache != null)
            {
                return await _cache.GetOrFetchAsync(
                    $"metar:icao:{clean}",
                    () => _metarFetcher.FetchMetarAsync(clean),
                    TimeSpan.FromMinutes(10));
            }
            return await _metarFetcher.FetchMetarAsync(clean);
        }
        catch
        {
            return null;
        }
    }

    private async Task<WindsAloftData?> FetchWindsForPointAsync(double lat, double lon)
    {
        if (_windsAloftFetcher == null)
            return null;

        var latKey = lat.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        var lonKey = lon.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        try
        {
            if (_cache != null)
            {
                return await _cache.GetOrFetchAsync(
                    $"winds:{latKey},{lonKey}",
                    () => _windsAloftFetcher.FetchWindsAloftAsync(lat, lon),
                    TimeSpan.FromMinutes(20));
            }
            return await _windsAloftFetcher.FetchWindsAloftAsync(lat, lon);
        }
        catch
        {
            return null;
        }
    }

    private static List<int> SelectSampleIndices(int count, int maxSamples)
    {
        if (count <= maxSamples)
            return Enumerable.Range(0, count).ToList();

        var indices = new SortedSet<int> { 0, count - 1 };
        int interiorSlots = maxSamples - 2;
        for (int k = 1; k <= interiorSlots; k++)
        {
            int idx = (int)Math.Round((double)k * (count - 1) / (interiorSlots + 1));
            indices.Add(Math.Clamp(idx, 1, count - 2));
        }
        return indices.ToList();
    }

    private static (double DirectionDeg, double SpeedKt, double TempC) InterpolateAtAltitude(
        WindsAloftData winds,
        double altitudeFt)
    {
        var ordered = winds.PressureLevels
            .OrderBy(p => p.GeopotentialHeightMeters)
            .ToList();

        if (ordered.Count == 0)
            return (0, 0, EstimateIsaTempC(altitudeFt));

        var altMeters = Math.Max(0.0, altitudeFt * WeatherUnits.FeetToMeters);
        if (altMeters <= ordered[0].GeopotentialHeightMeters)
            return (ordered[0].WindDirectionDegrees, ordered[0].WindSpeedKnots, ordered[0].TemperatureCelsius);

        var highest = ordered[^1];
        if (altMeters >= highest.GeopotentialHeightMeters)
            return (highest.WindDirectionDegrees, highest.WindSpeedKnots, highest.TemperatureCelsius);

        for (int i = 0; i < ordered.Count - 1; i++)
        {
            var lo = ordered[i];
            var hi = ordered[i + 1];
            if (altMeters >= lo.GeopotentialHeightMeters && altMeters <= hi.GeopotentialHeightMeters)
            {
                var span = hi.GeopotentialHeightMeters - lo.GeopotentialHeightMeters;
                var frac = span > 0 ? (altMeters - lo.GeopotentialHeightMeters) / span : 0.0;
                var dir = LerpAngle(lo.WindDirectionDegrees, hi.WindDirectionDegrees, frac);
                var spd = lo.WindSpeedKnots + (hi.WindSpeedKnots - lo.WindSpeedKnots) * frac;
                var temp = lo.TemperatureCelsius + (hi.TemperatureCelsius - lo.TemperatureCelsius) * frac;
                return (dir, spd, temp);
            }
        }

        return (highest.WindDirectionDegrees, highest.WindSpeedKnots, highest.TemperatureCelsius);
    }

    private static double LerpAngle(double fromDeg, double toDeg, double t)
    {
        var diff = ((toDeg - fromDeg + 540.0) % 360.0) - 180.0;
        return ((fromDeg + diff * t) % 360.0 + 360.0) % 360.0;
    }

    private static string FormatMetarSummary(MetarData m)
    {
        var qnh = m.AltimeterHpa > 0 ? $"Q{(int)Math.Round(m.AltimeterHpa)}" : "---";
        var cat = string.IsNullOrWhiteSpace(m.FlightCategory) ? "" : $"{m.FlightCategory} ";
        return $"{m.StationId}: {cat}{m.WindDirectionDegrees:000}/{m.WindSpeedKnots:00}KT {m.TemperatureCelsius:0}°C {qnh}".Trim();
    }

    private static double EstimateIsaTempC(double altFt) => Math.Max(-56.5, Math.Round(15.0 - 0.00198 * altFt, 1));

    private static string NormalizeIcao(string? raw) =>
        string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim().ToUpperInvariant();

    private static (double Lat, double Lon) InterpolateGreatCircle(double lat1, double lon1, double lat2, double lon2, double fraction)
    {
        double phi1 = lat1 * Math.PI / 180.0;
        double lam1 = lon1 * Math.PI / 180.0;
        double phi2 = lat2 * Math.PI / 180.0;
        double lam2 = lon2 * Math.PI / 180.0;

        double cosD = Math.Clamp(Math.Sin(phi1) * Math.Sin(phi2) + Math.Cos(phi1) * Math.Cos(phi2) * Math.Cos(lam2 - lam1), -1.0, 1.0);
        double d = Math.Acos(cosD);
        if (d < 1e-6)
            return (lat1 + (lat2 - lat1) * fraction, lon1 + (lon2 - lon1) * fraction);

        double sinD = Math.Sin(d);
        double a = Math.Sin((1 - fraction) * d) / sinD;
        double b = Math.Sin(fraction * d) / sinD;

        double x = a * Math.Cos(phi1) * Math.Cos(lam1) + b * Math.Cos(phi2) * Math.Cos(lam2);
        double y = a * Math.Cos(phi1) * Math.Sin(lam1) + b * Math.Cos(phi2) * Math.Sin(lam2);
        double z = a * Math.Sin(phi1) + b * Math.Sin(phi2);

        double lat = Math.Atan2(z, Math.Sqrt(x * x + y * y)) * 180.0 / Math.PI;
        double lon = Math.Atan2(y, x) * 180.0 / Math.PI;
        return (lat, lon);
    }
}
