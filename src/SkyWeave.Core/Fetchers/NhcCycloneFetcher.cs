using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyWeave.Core.Models;
using SkyWeave.Core.Services;

namespace SkyWeave.Core.Fetchers;

/// <summary>
/// Fetches active tropical cyclone bulletins from the keyless NOAA National Hurricane Center
/// (NHC) CurrentStorms.json feed with offline-safe parsing and source health tracking.
/// </summary>
public class NhcCycloneFetcher
{
    public const string DefaultUrl = "https://www.nhc.noaa.gov/CurrentStorms.json";

    private readonly HttpClient _httpClient;
    private readonly SourceHealthTracker? _healthTracker;

    public NhcCycloneFetcher(HttpClient? httpClient = null, SourceHealthTracker? healthTracker = null)
    {
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _healthTracker = healthTracker;
    }

    public async Task<List<TropicalCyclone>> FetchActiveCyclonesAsync(CancellationToken ct = default)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var json = await FetchRetry.WithRetryAsync<string>(
                async () =>
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, DefaultUrl);
                    req.Headers.UserAgent.ParseAdd($"SkyWeave/{SkyWeaveVersion.Current}");
                    using var resp = await _httpClient.SendAsync(req, ct).ConfigureAwait(false);
                    resp.EnsureSuccessStatusCode();
                    return await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                },
                maxRetries: 2,
                baseDelay: TimeSpan.FromMilliseconds(400)).ConfigureAwait(false);

            sw.Stop();
            if (string.IsNullOrWhiteSpace(json))
            {
                _healthTracker?.RecordFailure("NHC Cyclones", "Empty response", latencyMs: sw.ElapsedMilliseconds);
                return new List<TropicalCyclone>();
            }

            var storms = ParseCurrentStormsJson(json);
            _healthTracker?.RecordSuccess("NHC Cyclones", sw.ElapsedMilliseconds);
            return storms;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            sw.Stop();
            _healthTracker?.RecordFailure("NHC Cyclones", ex.Message, latencyMs: sw.ElapsedMilliseconds);
            return new List<TropicalCyclone>();
        }
    }

    public static List<TropicalCyclone> ParseCurrentStormsJson(string? json)
    {
        var result = new List<TropicalCyclone>();
        if (string.IsNullOrWhiteSpace(json))
            return result;

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("activeStorms", out var stormsEl) ||
                stormsEl.ValueKind != JsonValueKind.Array)
            {
                return result;
            }

            foreach (var item in stormsEl.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) continue;

                double lat = ReadFlexibleDouble(item, "latitudeNumeric") ?? ReadLatLonString(ReadString(item, "latitude"));
                double lon = ReadFlexibleDouble(item, "longitudeNumeric") ?? ReadLatLonString(ReadString(item, "longitude"));

                if (!double.IsFinite(lat) || !double.IsFinite(lon)) continue;
                if (Math.Abs(lat) < 1e-6 && Math.Abs(lon) < 1e-6) continue;

                var cyclone = new TropicalCyclone
                {
                    Id = ReadString(item, "id") ?? ReadString(item, "binNumber") ?? "STORM",
                    Name = ReadString(item, "name") ?? "Unnamed Disturbance",
                    Classification = ReadString(item, "classification") ?? "TC",
                    Latitude = Math.Clamp(lat, -90.0, 90.0),
                    Longitude = Math.Clamp(lon, -180.0, 180.0),
                    IntensityKnots = ReadFlexibleInt(item, "intensity") ?? 0,
                    PressureMb = ReadFlexibleInt(item, "pressure") ?? 0,
                    MovementDirDegrees = ReadFlexibleInt(item, "movementDir") ?? 0,
                    MovementSpeedKnots = ReadFlexibleInt(item, "movementSpeed") ?? 0,
                    LastUpdateUtc = DateTime.TryParse(ReadString(item, "lastUpdate"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var dt)
                        ? dt
                        : DateTime.UtcNow
                };

                result.Add(cyclone);
            }
        }
        catch
        {
            return new List<TropicalCyclone>();
        }

        return result;
    }

    private static string? ReadString(JsonElement obj, string prop)
    {
        if (!obj.TryGetProperty(prop, out var el)) return null;
        return el.ValueKind == JsonValueKind.String ? el.GetString() : el.ToString();
    }

    private static double? ReadFlexibleDouble(JsonElement obj, string prop)
    {
        if (!obj.TryGetProperty(prop, out var el)) return null;
        if (el.ValueKind == JsonValueKind.Number && el.TryGetDouble(out var d)) return d;
        if (el.ValueKind == JsonValueKind.String &&
            double.TryParse(el.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }
        return null;
    }

    private static int? ReadFlexibleInt(JsonElement obj, string prop)
    {
        var d = ReadFlexibleDouble(obj, prop);
        return d.HasValue ? (int)Math.Round(d.Value) : null;
    }

    private static double ReadLatLonString(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return double.NaN;
        raw = raw.Trim().ToUpperInvariant();
        double sign = 1.0;
        if (raw.EndsWith('S') || raw.EndsWith('W'))
        {
            sign = -1.0;
            raw = raw[..^1];
        }
        else if (raw.EndsWith('N') || raw.EndsWith('E'))
        {
            raw = raw[..^1];
        }

        return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var val)
            ? val * sign
            : double.NaN;
    }
}
