using System.Reflection;
using System.Text.Json;
using SkyWeave.Core.Models;

namespace SkyWeave.Core.Services;

public class StationFinder
{
    private const double SpatialBucketDegrees = 5.0;
    private static readonly List<AirportData> _allAirports;
    private static readonly Dictionary<string, AirportData> _byIcao;
    private static readonly Dictionary<(int LatBucket, int LonBucket), List<AirportData>> _spatialBuckets;

    static StationFinder()
    {
        _allAirports = LoadEmbeddedAirports();
        _byIcao = new Dictionary<string, AirportData>(_allAirports.Count, StringComparer.OrdinalIgnoreCase);
        _spatialBuckets = new Dictionary<(int, int), List<AirportData>>();

        foreach (var airport in _allAirports)
        {
            if (!string.IsNullOrWhiteSpace(airport.IcaoId))
            {
                _byIcao.TryAdd(airport.IcaoId.Trim(), airport);
            }

            var key = GetBucketKey(airport.Latitude, airport.Longitude);
            if (!_spatialBuckets.TryGetValue(key, out var list))
            {
                list = new List<AirportData>();
                _spatialBuckets[key] = list;
            }
            list.Add(airport);
        }
    }

    private static (int LatBucket, int LonBucket) GetBucketKey(double latitude, double longitude) =>
        ((int)Math.Floor(Math.Clamp(latitude, -90.0, 89.9999) / SpatialBucketDegrees),
         (int)Math.Floor(NormalizeLongitude(longitude) / SpatialBucketDegrees));

    private static double NormalizeLongitude(double longitude)
    {
        var lon = ((longitude + 180.0) % 360.0 + 360.0) % 360.0 - 180.0;
        return lon >= 180.0 ? -180.0 : lon;
    }

    public IReadOnlyList<AirportData> AllAirports => _allAirports;

    public static string FormatAirportLabel(AirportData? airport, string? fallbackIcao = null)
    {
        var icao = !string.IsNullOrWhiteSpace(airport?.IcaoId)
            ? airport!.IcaoId
            : (fallbackIcao ?? "----");
        if (airport != null && !string.IsNullOrWhiteSpace(airport.Name) &&
            !string.Equals(airport.Name.Trim(), icao, StringComparison.OrdinalIgnoreCase))
        {
            return $"{icao} — {airport.Name.Trim()}";
        }
        return icao;
    }

    public string FindNearestStation(double latitude, double longitude)
    {
        return FindNearestAirport(latitude, longitude)?.IcaoId
            ?? "KJFK";
    }

    public AirportData? FindNearestAirport(double latitude, double longitude)
    {
        var center = GetBucketKey(latitude, longitude);
        AirportData? best = null;
        var bestDist = double.MaxValue;
        var cosLat = Math.Max(0.1, Math.Cos(ToRadians(Math.Min(85.0, Math.Abs(latitude)))));

        for (int radius = 1; radius <= 6; radius++)
        {
            for (int dLat = -radius; dLat <= radius; dLat++)
            {
                for (int dLon = -radius; dLon <= radius; dLon++)
                {
                    if (radius > 1 && Math.Abs(dLat) < radius && Math.Abs(dLon) < radius)
                        continue;

                    var lonBucket = center.LonBucket + dLon;
                    if (lonBucket < -36) lonBucket += 72;
                    else if (lonBucket >= 36) lonBucket -= 72;

                    if (!_spatialBuckets.TryGetValue((center.LatBucket + dLat, lonBucket), out var bucket))
                        continue;

                    foreach (var airport in bucket)
                    {
                        var dist = CalculateDistance(latitude, longitude, airport.Latitude, airport.Longitude);
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            best = airport;
                        }
                    }
                }
            }

            if (best != null)
            {
                var latSteps = (int)Math.Ceiling(bestDist / (60.0 * SpatialBucketDegrees));
                var lonSteps = Math.Min(36, (int)Math.Ceiling(bestDist / (60.0 * SpatialBucketDegrees * cosLat)));
                if (radius >= Math.Max(latSteps, lonSteps))
                    break;
            }
        }

        if (best != null)
            return best;

        foreach (var airport in _allAirports)
        {
            var dist = CalculateDistance(latitude, longitude, airport.Latitude, airport.Longitude);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = airport;
            }
        }

        return best;
    }

    public AirportData? FindStation(string? icao)
    {
        if (string.IsNullOrWhiteSpace(icao)) return null;
        return _byIcao.TryGetValue(icao.Trim(), out var match) ? match : null;
    }

    public List<AirportData> FindNearbyAirports(double latitude, double longitude, int maxResults = 12, double maxDistanceNm = 500)
    {
        var candidates = new List<(AirportData Airport, double Dist)>();
        var latRangeBuckets = (int)Math.Ceiling(maxDistanceNm / (60.0 * SpatialBucketDegrees)) + 1;
        var cosLat = Math.Max(0.15, Math.Cos(ToRadians(latitude)));
        var lonRangeBuckets = Math.Min(36, (int)Math.Ceiling(maxDistanceNm / (60.0 * SpatialBucketDegrees * cosLat)) + 1);
        var center = GetBucketKey(latitude, longitude);

        for (int dLat = -latRangeBuckets; dLat <= latRangeBuckets; dLat++)
        {
            for (int dLon = -lonRangeBuckets; dLon <= lonRangeBuckets; dLon++)
            {
                var lonBucket = center.LonBucket + dLon;
                if (lonBucket < -36) lonBucket += 72;
                else if (lonBucket >= 36) lonBucket -= 72;

                if (!_spatialBuckets.TryGetValue((center.LatBucket + dLat, lonBucket), out var bucket))
                    continue;

                foreach (var a in bucket)
                {
                    var d = CalculateDistance(latitude, longitude, a.Latitude, a.Longitude);
                    if (d <= maxDistanceNm)
                        candidates.Add((a, d));
                }
            }
        }

        return candidates
            .OrderBy(x => x.Dist)
            .Take(maxResults)
            .Select(x => x.Airport)
            .ToList();
    }

    public List<AirportData> GetAirportsByPrefix(string prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix)) return new List<AirportData>();
        var p = prefix.Trim();
        return _allAirports
            .Where(a => a.IcaoId.StartsWith(p, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public List<AirportData> GetAirportsInBounds(double minLat, double maxLat, double minLon, double maxLon)
    {
        return _allAirports
            .Where(a => a.Latitude >= minLat && a.Latitude <= maxLat &&
                        a.Longitude >= minLon && a.Longitude <= maxLon)
            .ToList();
    }

    private static List<AirportData> LoadEmbeddedAirports()
    {
        var airports = new List<AirportData>();

        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("airports.json", StringComparison.OrdinalIgnoreCase));

            if (resourceName == null)
                return GetFallbackAirports();

            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
                return GetFallbackAirports();

            using var reader = new StreamReader(stream);
            var json = reader.ReadToEnd();
            using var doc = JsonDocument.Parse(json);

            foreach (var item in doc.RootElement.EnumerateArray())
            {
                airports.Add(new AirportData
                {
                    IcaoId = item.GetProperty("i").GetString() ?? "",
                    Latitude = item.GetProperty("a").GetDouble(),
                    Longitude = item.GetProperty("o").GetDouble(),
                    ElevationFeet = (int)item.GetProperty("e").GetDouble(),
                    Name = "",
                    IataId = "",
                    Country = ""
                });
            }
        }
        catch
        {
            return GetFallbackAirports();
        }

        return airports.Count > 0 ? airports : GetFallbackAirports();
    }

    private static List<AirportData> GetFallbackAirports()
    {
        return new List<AirportData>
        {
            new() { IcaoId = "KJFK", Latitude = 40.6399, Longitude = -73.7787 },
            new() { IcaoId = "KLAX", Latitude = 33.9425, Longitude = -118.4081 },
            new() { IcaoId = "EGLL", Latitude = 51.4700, Longitude = -0.4543 },
            new() { IcaoId = "OMDB", Latitude = 25.2528, Longitude = 55.3644 },
        };
    }

    public static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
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

    private static double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }
}
