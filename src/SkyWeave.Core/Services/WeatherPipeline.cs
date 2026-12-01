using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SkyWeave.Core.Builders;
using SkyWeave.Core.Decoders;
using SkyWeave.Core.Fetchers;
using SkyWeave.Core.Models;

namespace SkyWeave.Core.Services;

public sealed record PipelineData(
    MetarData Metar,
    WindsAloftData? Winds,
    List<CloudLayer> CloudLayers,
    List<WindLayer> WindLayers,
    List<IcingLayer> IcingLayers,
    List<TurbulenceLayer> TurbulenceLayers,
    List<StormCell> StormCells,
    List<WeatherHazard> Sigmets,
    List<LightningStrike> Lightning,
    double RadarPrecip,
    RadarFrame? RadarFrame,
    TafData? Taf,
    VatsimAtisInfo? Atis = null,
    IReadOnlyList<string>? InterpolatedStationIds = null,
    string SpatialBlendSummary = "")
{
    public static readonly PipelineData Empty = new(
        null!, null, new List<CloudLayer>(), new List<WindLayer>(),
        new List<IcingLayer>(), new List<TurbulenceLayer>(),
        new List<StormCell>(), new List<WeatherHazard>(),
        new List<LightningStrike>(), 0, null, null, null, Array.Empty<string>(), string.Empty);
}

public class WeatherPipeline
{
    private readonly WeatherCache _cache;
    private readonly MetarFetcher _metarFetcher;
    private readonly WindsAloftFetcher _windsAloftFetcher;
    private readonly SigmetFetcher _sigmetFetcher;
    private readonly LightningFetcher _lightningFetcher;
    private readonly RadarFetcher _radarFetcher;
    private readonly TafFetcher _tafFetcher;
    private readonly VatsimAtisFetcher? _vatsimAtisFetcher;
    
    private readonly CloudLayerBuilder _cloudLayerBuilder;
    private readonly WindLayerBuilder _windLayerBuilder;
    private readonly IcingCalculator _icingCalculator;
    private readonly TurbulenceCalculator _turbulenceCalculator;
    private readonly StormModeler _stormModeler;
    private readonly WakeTurbulenceEngine _wakeTurbulenceEngine;
    private readonly StationFinder _stationFinder;
    private readonly HazardAggregator _hazardAggregator;
    private readonly SpatialWeatherInterpolator _spatialInterpolator = new();

    public string? LastError { get; private set; }
    public double TurbulenceIntensityScale { get; set; } = 1.0;
    public bool WakeTurbulenceEnabled { get; set; } = true;
    public double WakeTurbulenceScale { get; set; } = 1.0;
    public double GustEnhancementScale { get; set; } = 1.0;
    public double ThunderstormIntensityScale { get; set; } = 1.0;
    public double PrecipitationScale { get; set; } = 1.0;
    public double AerosolScale { get; set; } = 1.0;
    public bool MultiStationInterpolationEnabled { get; set; } = true;
    public bool GenerateBoundaryFogLayer
    {
        get => _cloudLayerBuilder.GenerateBoundaryFogLayer;
        set => _cloudLayerBuilder.GenerateBoundaryFogLayer = value;
    }

    public bool PreferVatsimMetar
    {
        get => _metarFetcher.PreferVatsim;
        set => _metarFetcher.PreferVatsim = value;
    }
    public bool PreferIvaoMetar
    {
        get => _metarFetcher.PreferIvao;
        set => _metarFetcher.PreferIvao = value;
    }
    public bool AutoMatchOnlineAtcWeather { get; set; } = true;
    public bool PreferOnlineAtisQnh { get; set; } = true;
    public VatsimAtisFetcher? VatsimAtisFetcher => _vatsimAtisFetcher;
    public WeatherCache Cache => _cache;
    private readonly IOfflineWeatherService? _offlineService;
    public IOfflineWeatherService? OfflineService => _offlineService;

    private readonly SourceHealthTracker? _sourceHealth;

    public SourceHealthTracker? SourceHealth => _sourceHealth;
    public MetarFetcher MetarFetcher => _metarFetcher;
    public WindsAloftFetcher WindsAloftFetcher => _windsAloftFetcher;

    public WeatherPipeline(
        WeatherCache cache,
        MetarFetcher metarFetcher,
        WindsAloftFetcher windsAloftFetcher,
        SigmetFetcher sigmetFetcher,
        LightningFetcher lightningFetcher,
        RadarFetcher radarFetcher,
        TafFetcher tafFetcher,
        CloudLayerBuilder cloudLayerBuilder,
        WindLayerBuilder windLayerBuilder,
        IcingCalculator icingCalculator,
        TurbulenceCalculator turbulenceCalculator,
        StormModeler stormModeler,
        WakeTurbulenceEngine wakeTurbulenceEngine,
        StationFinder stationFinder,
        HazardAggregator hazardAggregator,
        VatsimAtisFetcher? vatsimAtisFetcher = null,
        IOfflineWeatherService? offlineService = null,
        SourceHealthTracker? sourceHealth = null)
    {
        _cache = cache;
        _metarFetcher = metarFetcher;
        _windsAloftFetcher = windsAloftFetcher;
        _sigmetFetcher = sigmetFetcher;
        _lightningFetcher = lightningFetcher;
        _radarFetcher = radarFetcher;
        _tafFetcher = tafFetcher;
        _cloudLayerBuilder = cloudLayerBuilder;
        _windLayerBuilder = windLayerBuilder;
        _icingCalculator = icingCalculator;
        _turbulenceCalculator = turbulenceCalculator;
        _stormModeler = stormModeler;
        _wakeTurbulenceEngine = wakeTurbulenceEngine;
        _stationFinder = stationFinder;
        _hazardAggregator = hazardAggregator;
        _vatsimAtisFetcher = vatsimAtisFetcher;
        _offlineService = offlineService;
        _sourceHealth = sourceHealth;
    }

    private async Task<TafData?> FetchTafAsync(double latitude, double longitude)
    {
        var tafKey = $"taf:{latitude:F4},{longitude:F4}";
        return await _cache.GetOrFetchAsync(
            tafKey,
            () => _tafFetcher.FetchTafByPositionAsync(latitude, longitude),
            TimeSpan.FromMinutes(30));
    }

    private async Task<T?> TrackFetchAsync<T>(string sourceName, string cacheKey, Func<Task<T?>> fetcher, TimeSpan ttl, bool treatNullAsFailure = true)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var result = await _cache.GetOrFetchAsync(cacheKey, fetcher, ttl);
            sw.Stop();
            if (result != null || !treatNullAsFailure)
                _sourceHealth?.RecordSuccess(sourceName, sw.ElapsedMilliseconds);
            else
                _sourceHealth?.RecordFailure(sourceName, "No data returned", latencyMs: sw.ElapsedMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            sw.Stop();
            _sourceHealth?.RecordFailure(sourceName, ex.Message, latencyMs: sw.ElapsedMilliseconds);
            return default;
        }
    }

    public virtual async Task<PipelineData> FetchAllDataAsync(double latitude, double longitude, double altitudeFeet, DateTime modelTime, List<AircraftTraffic> traffic)
    {
        if (_offlineService?.IsOfflineMode == true && _offlineService.ActivePackage != null)
        {
            _sourceHealth?.RecordSuccess($"Offline: {_offlineService.ActivePackage.Name}", 0);
            return FetchOfflineData(latitude, longitude, altitudeFeet, modelTime, traffic, _offlineService.ActivePackage);
        }

        var latKey = latitude.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        var lonKey = longitude.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        var coarseLat = latitude.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
        var coarseLon = longitude.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);

        var metarTask = TrackFetchAsync(
            "AWC METAR",
            $"metar:{latKey},{lonKey}",
            () => _metarFetcher.FetchMetarByPositionAsync(latitude, longitude),
            TimeSpan.FromMinutes(5));

        var windsTask = TrackFetchAsync(
            "Open-Meteo Winds",
            $"winds:{latKey},{lonKey}",
            () => _windsAloftFetcher.FetchWindsAloftAsync(latitude, longitude),
            TimeSpan.FromMinutes(30));

        var tafTask = TrackFetchAsync(
            "AWC TAF",
            $"taf:{coarseLat},{coarseLon}",
            () => _tafFetcher.FetchTafByPositionAsync(latitude, longitude),
            TimeSpan.FromMinutes(30),
            treatNullAsFailure: false);

        var sigmetTask = TrackFetchAsync(
            "AWC SIGMET",
            "sigmets",
            () => _sigmetFetcher.FetchSigmetsAsync(),
            TimeSpan.FromMinutes(10));

        var lightningTask = TrackFetchAsync(
            "Blitzortung",
            $"lightning:{coarseLat},{coarseLon}",
            () => _lightningFetcher.FetchNearbyStrikesAsync(latitude, longitude, 100, 50),
            TimeSpan.FromMinutes(1));

        var radarPrecipTask = TrackFetchAsync<double?>(
            "RainViewer",
            $"radar-precip:{coarseLat},{coarseLon}",
            async () => (double?)await _radarFetcher.GetPrecipitationAtPositionAsync(latitude, longitude),
            TimeSpan.FromMinutes(1));

        var radarFrameTask = TrackFetchAsync(
            "RainViewer Tiles",
            "radar-frame",
            () => _radarFetcher.GetLatestRadarFrameAsync(),
            TimeSpan.FromMinutes(2),
            treatNullAsFailure: false);

        await Task.WhenAll(metarTask, windsTask, tafTask, sigmetTask, lightningTask, radarPrecipTask, radarFrameTask);

        var metar = metarTask.Result;
        var windsAloft = windsTask.Result;

        if (metar == null && windsAloft != null && windsAloft.PressureLevels.Count > 0)
        {
            var nearestAirport = _stationFinder.FindNearestAirport(latitude, longitude);
            metar = SynthesizeModelSurfaceMetar(windsAloft, nearestAirport);
        }

        if (metar == null)
        {
            LastError = "Failed to fetch METAR data";
            return PipelineData.Empty;
        }

        var taf = tafTask.Result;
        var sigmets = sigmetTask.Result ?? new List<WeatherHazard>();
        var lightning = lightningTask.Result ?? new List<LightningStrike>();
        var radarPrecip = radarPrecipTask.Result ?? 0.0;
        var radarFrame = radarFrameTask.Result;

        var station = _stationFinder.FindStation(metar.StationId)
            ?? (metar.Latitude.HasValue && metar.Longitude.HasValue
                ? new AirportData
                {
                    IcaoId = metar.StationId,
                    Name = metar.StationName ?? metar.StationId,
                    Latitude = metar.Latitude.Value,
                    Longitude = metar.Longitude.Value,
                    ElevationFeet = (int)Math.Round((metar.ElevationMeters ?? 0.0) * WeatherUnits.MetersToFeet)
                }
                : null)
            ?? _stationFinder.FindNearestAirport(latitude, longitude);
        if (station == null)
        {
            LastError = $"Station elevation unavailable for {metar.StationId}; cannot build MSL weather layers";
            throw new InvalidOperationException(LastError);
        }

        IReadOnlyList<string> interpolatedStationIds = new List<string> { metar.StationId };
        string spatialBlendSummary = $"Single-station {metar.StationId}";

        if (MultiStationInterpolationEnabled)
        {
            var primaryDistNm = StationFinder.CalculateDistance(latitude, longitude, station.Latitude, station.Longitude);
            var samples = new List<StationObservationSample>
            {
                new(station, metar, primaryDistNm)
            };

            if (primaryDistNm > SpatialWeatherInterpolator.DefaultAirportLockRadiusNm)
            {
                var nearbyCandidates = _stationFinder
                    .FindNearbyAirports(latitude, longitude, maxResults: 4, maxDistanceNm: SpatialWeatherInterpolator.DefaultMaxBlendRadiusNm)
                    .Where(a => !string.Equals(a.IcaoId, station.IcaoId, StringComparison.OrdinalIgnoreCase))
                    .Take(3)
                    .ToList();

                var candidateTasks = nearbyCandidates.Select(async candidate =>
                {
                    try
                    {
                        var candidateKey = $"metar:icao:{candidate.IcaoId.ToUpperInvariant()}";
                        var candidateMetar = await _cache.GetOrFetchAsync(
                            candidateKey,
                            () => _metarFetcher.FetchMetarAsync(candidate.IcaoId),
                            TimeSpan.FromMinutes(10));
                        if (candidateMetar != null && !string.IsNullOrWhiteSpace(candidateMetar.StationId))
                        {
                            var distNm = StationFinder.CalculateDistance(latitude, longitude, candidate.Latitude, candidate.Longitude);
                            return new StationObservationSample(candidate, candidateMetar, distNm);
                        }
                    }
                    catch { /* IDW fallback to primary station */ }
                    return null;
                }).ToList();

                var resolved = await Task.WhenAll(candidateTasks);
                foreach (var sample in resolved)
                {
                    if (sample != null)
                        samples.Add(sample);
                }
            }

            var blend = _spatialInterpolator.BlendObservations(latitude, longitude, altitudeFeet, samples);
            metar = blend.BlendedMetar;
            interpolatedStationIds = blend.StationIds;
            spatialBlendSummary = blend.Summary;
        }

        var cloudLayers = _cloudLayerBuilder.BuildCloudLayers(metar, windsAloft, station.ElevationFeet);
        var windLayers = _windLayerBuilder.BuildWindLayers(metar, windsAloft, station.ElevationFeet);
        var icingLayers = _icingCalculator.CalculateIcingLayers(cloudLayers, windLayers);
        var stormCells = _stormModeler.ModelStorms(lightning, sigmets, latitude, longitude, modelTime, windsAloft);
        var turbulenceLayers = _turbulenceCalculator.CalculateTurbulenceLayers(
            windLayers, cloudLayers, stormCells, altitudeFeet, station.ElevationFeet);
        
        turbulenceLayers = ApplyWakeTurbulence(turbulenceLayers, windLayers, latitude, longitude, altitudeFeet, traffic);
        ScaleTurbulenceLayers(turbulenceLayers);

        VatsimAtisInfo? atis = null;
        if (_vatsimAtisFetcher != null && !string.IsNullOrWhiteSpace(metar.StationId))
        {
            var atisKey = $"atis:{metar.StationId.ToUpperInvariant()}";
            atis = await _cache.GetOrFetchAsync(
                atisKey,
                () => _vatsimAtisFetcher.GetAtisAsync(metar.StationId),
                TimeSpan.FromSeconds(30));
        }

        return new PipelineData(metar, windsAloft, cloudLayers, windLayers, icingLayers,
            turbulenceLayers, stormCells, sigmets, lightning, radarPrecip, radarFrame, taf, atis,
            interpolatedStationIds, spatialBlendSummary);
    }

    public virtual WeatherState BuildWeatherState(
        PipelineData data, double latitude, double longitude, double altitudeFeet)
    {
        var metar = data.Metar;
        var metarPrecip = _hazardAggregator.CalculatePrecipitationRate(metar);
        double precipRate;
        if (metarPrecip > 0)
        {
            precipRate = metarPrecip + (data.RadarPrecip > 0 ? data.RadarPrecip * 5.0 : 0);
        }
        else if (metar.Clouds.Any(c => c.Coverage == "OVC" || c.Coverage == "BKN") && data.RadarPrecip > 1.0)
        {
            precipRate = data.RadarPrecip;
        }
        else
        {
            precipRate = 0.0;
        }

        var thunderstormIntensity = Math.Clamp(_hazardAggregator.CalculateThunderstormIntensity(metar, data.Sigmets, data.Lightning, data.StormCells) * ThunderstormIntensityScale, 0, 1);
        var gustKnots = metar.WindGustKnots.HasValue ? metar.WindGustKnots.Value * GustEnhancementScale : (double?)null;
        var hazards = new List<WeatherHazard>(data.Sigmets);
        var activeWake = data.TurbulenceLayers.FirstOrDefault(t => t.Type == TurbulenceType.Wake && altitudeFeet >= t.BaseFeet - 500 && altitudeFeet <= t.TopFeet + 500);
        if (activeWake != null)
        {
            hazards.Add(new WeatherHazard
            {
                Id = "WAKE-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(),
                Type = HazardType.TurbulenceSigmet,
                Severity = (double)activeWake.Intensity,
                Description = $"⚠️ Wake Vortex Encounter: {activeWake.Intensity} aircraft wake turbulence",
                AltitudeMinFeet = Math.Max(0, activeWake.BaseFeet),
                AltitudeMaxFeet = activeWake.TopFeet,
                ValidFrom = DateTime.UtcNow,
                ValidTo = DateTime.UtcNow.AddMinutes(5),
                Latitude = latitude,
                Longitude = longitude,
                RawText = $"WAKE TURBULENCE ENCOUNTER {activeWake.Intensity}"
            });
        }

        var surfaceState = RunwayWetnessCalculator.CalculateSurfaceState(
            metar,
            data.Winds,
            precipRate * PrecipitationScale,
            metar.TemperatureCelsius,
            metar.DewpointCelsius,
            metar.WindSpeedKnots);

        var surfaceWindLayer = data.WindLayers.FirstOrDefault(w => w.IsSurfaceLayer);
        double stationElevMeters = surfaceWindLayer != null
            ? (surfaceWindLayer.AltitudeMeters > 0 ? surfaceWindLayer.AltitudeMeters : surfaceWindLayer.AltitudeFeet * WeatherUnits.FeetToMeters)
            : 0.0;

        var atmosphereState = AtmosphereModCalculator.ComputeState(
            metar,
            latitude,
            longitude,
            stationElevMeters,
            metar.ObservationTime != default ? metar.ObservationTime : DateTime.UtcNow);

        var state = new WeatherState
        {
            ObservationTime = metar.ObservationTime,
            StationId = metar.StationId,
            RawMetar = metar.RawText,
            Latitude = latitude,
            Longitude = longitude,
            TemperatureCelsius = metar.TemperatureCelsius,
            DewpointCelsius = metar.DewpointCelsius,
            PressureHpa = metar.AltimeterHpa,
            AltimeterHpa = metar.AltimeterHpa,
            VisibilityMeters = metar.VisibilityMeters,
            FlightCategory = metar.FlightCategory,
            WindDirectionDegrees = metar.WindDirectionDegrees,
            WindSpeedKnots = metar.WindSpeedKnots,
            WindGustKnots = gustKnots,
            CloudLayers = CloudLayerBuilder.PrioritizeCloudLayers(data.CloudLayers, altitudeFeet),
            WindsAloft = data.WindLayers,
            Hazards = hazards,
            IcingLayers = data.IcingLayers,
            TurbulenceLayers = data.TurbulenceLayers,
            StormCells = data.StormCells,
            PrecipitationRate = surfaceState.EffectivePrecipitationRateMmHr,
            RunwayWetnessRatio = surfaceState.WetnessRatio,
            Past12HourRainfallMm = surfaceState.Past12HourRainfallMm,
            EstimatedDryingTimeHours = surfaceState.EstimatedDryingTimeHours,
            RunwaySurfaceSummary = surfaceState.Summary,
            HumidityPercent = Meteorology.CalculateRelativeHumidity(metar.TemperatureCelsius, metar.DewpointCelsius),
            FreezingLevelFeet = _hazardAggregator.CalculateFreezingLevel(data.WindLayers),
            CeilingFeet = _hazardAggregator.CalculateCeiling(metar),
            IcingIndex = _hazardAggregator.CalculateIcingIndex(data.IcingLayers),
            TurbulenceIndex = _hazardAggregator.CalculateTurbulenceIndex(data.TurbulenceLayers, data.Lightning, altitudeFeet),
            ThunderstormIntensity = thunderstormIntensity,
            AerosolDensity = Math.Clamp(_hazardAggregator.CalculateAerosolDensity(metar.VisibilityMeters) * AerosolScale, 0, 1),
            ConvectiveAvailablePotentialEnergy = data.Winds?.ConvectiveAvailablePotentialEnergy,
            LiftedIndex = data.Winds?.LiftedIndex,
            SourceModelName = data.Winds?.SourceModel ?? "Unknown",
            DataAgeMinutes = data.Winds?.DataAgeMinutes ?? 0,
            Taf = data.Taf,
            Atis = data.Atis,
            InterpolatedStationIds = data.InterpolatedStationIds != null
                ? new List<string>(data.InterpolatedStationIds)
                : new List<string> { metar.StationId },
            SpatialBlendSummary = !string.IsNullOrWhiteSpace(data.SpatialBlendSummary)
                ? data.SpatialBlendSummary
                : $"Single-station {metar.StationId}",
            Atmosphere = atmosphereState
        };

        if (AutoMatchOnlineAtcWeather && data.Atis != null)
        {
            if (PreferOnlineAtisQnh && data.Atis.AltimeterHpa.HasValue)
            {
                state.AltimeterHpa = data.Atis.AltimeterHpa.Value;
                state.PressureHpa = data.Atis.AltimeterHpa.Value;
            }

            if (data.Atis.WindDirection.HasValue && data.Atis.WindSpeedKt.HasValue)
            {
                state.WindDirectionDegrees = data.Atis.WindDirection.Value;
                state.WindSpeedKnots = data.Atis.WindSpeedKt.Value;
                if (data.Atis.WindGustKt.HasValue)
                {
                    state.WindGustKnots = data.Atis.WindGustKt.Value;
                }

                var surfaceWind = state.WindsAloft.FirstOrDefault(w => w.IsSurfaceLayer);
                if (surfaceWind != null)
                {
                    surfaceWind.DirectionDegrees = data.Atis.WindDirection.Value;
                    surfaceWind.SpeedKnots = data.Atis.WindSpeedKt.Value;
                    if (data.Atis.WindGustKt.HasValue)
                    {
                        surfaceWind.GustSpeedKnots = data.Atis.WindGustKt.Value;
                    }
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(metar.StationId))
        {
            state.RunwayReport = RunwayWindCalculator.AnalyzeStationRunways(
                metar.StationId,
                state.WindDirectionDegrees,
                state.WindSpeedKnots,
                state.WindGustKnots,
                plannedRunway: data.Atis?.RunwayInUse);
            if (state.RunwayReport != null)
            {
                state.RunwayReport.SurfaceCondition = surfaceState;
            }
        }

        // TAF remains available for briefing; forecasts must not overwrite observations.
        return state;
    }

    private List<TurbulenceLayer> ApplyWakeTurbulence(
        List<TurbulenceLayer> turbulenceLayers, List<WindLayer> windLayers, double latitude, double longitude, double altitudeFeet, List<AircraftTraffic> traffic)
    {
        if (!WakeTurbulenceEnabled) return turbulenceLayers;

        var airport = _stationFinder.FindNearestAirport(latitude, longitude);
        if (airport == null) return turbulenceLayers;

        var airportDistanceNm = CalculateDistanceNm(latitude, longitude, airport.Latitude, airport.Longitude);

        var safeTraffic = traffic ?? new List<AircraftTraffic>();
        var nearbyAirborneCount = safeTraffic.Count(t =>
            !t.OnGround &&
            CalculateDistanceNm(airport.Latitude, airport.Longitude, t.Latitude, t.Longitude) <= 12.0);
        var airportTrafficDensity = Math.Min(1.0, nearbyAirborneCount * 0.15);

        var wakeLayers = _wakeTurbulenceEngine.CalculateWakeLayers(
            latitude, longitude, altitudeFeet,
            safeTraffic, windLayers,
            airport.Latitude, airport.Longitude, airportDistanceNm, airportTrafficDensity);

        if (wakeLayers.Count == 0) return turbulenceLayers;

        var combined = new List<TurbulenceLayer>(turbulenceLayers);
        combined.AddRange(wakeLayers);
        return combined;
    }

    private void ScaleTurbulenceLayers(List<TurbulenceLayer> turbulenceLayers)
    {
        foreach (var layer in turbulenceLayers)
        {
            var scale = layer.Type == TurbulenceType.Wake ? WakeTurbulenceScale : TurbulenceIntensityScale;
            if (scale <= 0)
            {
                layer.Intensity = TurbulenceIntensity.None;
                continue;
            }

            var scaled = (int)Math.Round((int)layer.Intensity * scale);
            layer.Intensity = (TurbulenceIntensity)Math.Clamp(scaled, (int)TurbulenceIntensity.None, (int)TurbulenceIntensity.Extreme);
        }
    }

    private static MetarData SynthesizeModelSurfaceMetar(
        WindsAloftData windsAloft,
        AirportData? nearestAirport)
    {
        var lowest = windsAloft.PressureLevels
            .OrderBy(p => p.GeopotentialHeightMeters)
            .First();

        var stationId = nearestAirport != null && !string.IsNullOrWhiteSpace(nearestAirport.IcaoId)
            ? nearestAirport.IcaoId
            : "MODL";

        var tempC = Math.Clamp(lowest.TemperatureCelsius, -60, 55);
        var rh = Math.Clamp(lowest.RelativeHumidity > 0 ? lowest.RelativeHumidity : 60, 5, 100);
        var dewpointC = Math.Min(tempC, tempC - ((100.0 - rh) / 5.0));
        var windDir = ((Math.Round(lowest.WindDirectionDegrees) % 360) + 360) % 360;
        var windSpd = Math.Clamp(lowest.WindSpeedKnots, 0, 120);

        // Estimate sea-level pressure from 1000 hPa geopotential height (hypsometric approximation ~0.12 hPa/m)
        var level1000 = windsAloft.PressureLevels.FirstOrDefault(p => p.PressureHpa == 1000) ?? lowest;
        var qnhHpa = level1000.PressureHpa == 1000 && double.IsFinite(level1000.GeopotentialHeightMeters)
            ? Math.Clamp(1000.0 + level1000.GeopotentialHeightMeters * 0.12, 950.0, 1050.0)
            : 1013.25;

        var now = DateTime.UtcNow;
        var rawMetar = $"{stationId} {now:ddHHmm}Z {(int)windDir:D3}{(int)Math.Round(windSpd):D2}KT 9999 " +
                       $"{FormatMetarTemp((int)Math.Round(tempC))}/{FormatMetarTemp((int)Math.Round(dewpointC))} " +
                       $"Q{(int)Math.Round(qnhHpa):D4} RMK MODEL SYNTHESIS ({windsAloft.SourceModel})";

        return new MetarData
        {
            StationId = stationId,
            ObservationTime = now,
            RawText = rawMetar,
            TemperatureCelsius = tempC,
            DewpointCelsius = dewpointC,
            AltimeterHpa = qnhHpa,
            WindDirectionDegrees = windDir,
            WindSpeedKnots = windSpd,
            VisibilityMeters = 10000,
            FlightCategory = "VFR"
        };
    }

    private static string FormatMetarTemp(int tempC) =>
        tempC < 0 ? $"M{Math.Abs(tempC):D2}" : $"{tempC:D2}";

    private double CalculateDistanceNm(double lat1, double lon1, double lat2, double lon2)
    {
        var R = 3440.065;
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private PipelineData FetchOfflineData(
        double latitude,
        double longitude,
        double altitudeFeet,
        DateTime modelTime,
        List<AircraftTraffic> traffic,
        OfflineWeatherPackage package)
    {
        var metar = package.FindNearestMetar(latitude, longitude, _stationFinder);
        if (metar == null)
        {
            LastError = $"No station weather available in offline package {package.Name}";
            return PipelineData.Empty;
        }

        var windsAloft = package.FindNearestWinds(latitude, longitude);
        package.Tafs.TryGetValue(metar.StationId, out var taf);

        var station = _stationFinder.AllAirports.FirstOrDefault(a =>
            string.Equals(a.IcaoId, metar.StationId, StringComparison.OrdinalIgnoreCase))
            ?? _stationFinder.FindNearestAirport(latitude, longitude)
            ?? new AirportData { IcaoId = metar.StationId, Latitude = latitude, Longitude = longitude, ElevationFeet = 0 };

        IReadOnlyList<string> interpolatedStationIds = new List<string> { metar.StationId };
        string spatialBlendSummary = $"[OFFLINE: {package.Name}] Single-station {metar.StationId}";

        var effectiveMetar = metar;
        if (MultiStationInterpolationEnabled && package.Stations.Count > 1)
        {
            var primaryDistNm = StationFinder.CalculateDistance(latitude, longitude, station.Latitude, station.Longitude);
            var samples = new List<StationObservationSample>
            {
                new(station, metar, primaryDistNm)
            };

            if (primaryDistNm > SpatialWeatherInterpolator.DefaultAirportLockRadiusNm)
            {
                foreach (var kvp in package.Stations)
                {
                    if (string.Equals(kvp.Key, station.IcaoId, StringComparison.OrdinalIgnoreCase)) continue;
                    var candidateAirport = _stationFinder.FindStation(kvp.Key);
                    if (candidateAirport == null) continue;

                    var distNm = StationFinder.CalculateDistance(latitude, longitude, candidateAirport.Latitude, candidateAirport.Longitude);
                    if (distNm <= SpatialWeatherInterpolator.DefaultMaxBlendRadiusNm)
                    {
                        samples.Add(new StationObservationSample(candidateAirport, kvp.Value, distNm));
                    }
                }
            }

            if (samples.Count > 1)
            {
                var blend = _spatialInterpolator.BlendObservations(latitude, longitude, altitudeFeet, samples);
                effectiveMetar = blend.BlendedMetar;
                interpolatedStationIds = blend.StationIds;
                spatialBlendSummary = $"[OFFLINE: {package.Name}] {blend.Summary}";
            }
        }

        var cloudLayers = _cloudLayerBuilder.BuildCloudLayers(effectiveMetar, windsAloft, station.ElevationFeet);
        var windLayers = _windLayerBuilder.BuildWindLayers(effectiveMetar, windsAloft, station.ElevationFeet);
        var icingLayers = _icingCalculator.CalculateIcingLayers(cloudLayers, windLayers);
        var stormCells = _stormModeler.ModelStorms(new List<LightningStrike>(), package.Hazards, latitude, longitude, modelTime, windsAloft);
        var turbulenceLayers = _turbulenceCalculator.CalculateTurbulenceLayers(
            windLayers, cloudLayers, stormCells, altitudeFeet, station.ElevationFeet);

        turbulenceLayers = ApplyWakeTurbulence(turbulenceLayers, windLayers, latitude, longitude, altitudeFeet, traffic);
        ScaleTurbulenceLayers(turbulenceLayers);

        return new PipelineData(
            effectiveMetar,
            windsAloft,
            cloudLayers,
            windLayers,
            icingLayers,
            turbulenceLayers,
            stormCells,
            package.Hazards,
            new List<LightningStrike>(),
            0.0,
            null,
            taf,
            null,
            interpolatedStationIds,
            spatialBlendSummary);
    }

    private double ToRadians(double degrees) => degrees * Math.PI / 180;
}
