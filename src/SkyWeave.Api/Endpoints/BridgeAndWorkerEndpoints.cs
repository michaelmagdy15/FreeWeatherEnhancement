using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SkyWeave.Core.Fetchers;
using SkyWeave.Core.Models;
using SkyWeave.Core.Plugins;
using SkyWeave.Core.Services;

namespace SkyWeave.Api;

public partial class WeatherApiServer
{
    private static void MapBridgeAndWorkerEndpoints(WebApplication app)
    {
        app.MapGet("/api/bridge/diag", (HttpRequest request) =>
        {
            var stage = request.Query["stage"].FirstOrDefault() ?? "diag";
            var status = request.Query["status"].FirstOrDefault() ?? "";
            if (string.Equals(stage, "push-ok", StringComparison.OrdinalIgnoreCase) ||
                stage.StartsWith("patched-v", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(status, "APPLIED", StringComparison.OrdinalIgnoreCase))
            {
                BridgeDiagVerified = true;
                BridgePanelPatched = true;
            }
            var qs = request.QueryString.HasValue ? request.QueryString.Value : "";
            BridgeDiagnosticLogged?.Invoke(null, $"stage={stage} {qs}");
            return Results.Ok(new { ok = true, verified = BridgeDiagVerified, panelPatched = BridgePanelPatched });
        });

        app.MapGet("/api/bridge/patch.js", () =>
        {
            BridgeDiagnosticLogged?.Invoke(null, "[BridgeDiag] Serving /api/bridge/patch.js to in-sim CoherentGT");
            var script = HotPatchScriptProvider?.Invoke() ?? "";
            return Results.Content(script, "application/javascript");
        });

        app.MapGet("/api/v1/weather/status", (IWeatherDataProvider provider) =>
        {
            long? workerAgeMs = LastInSimWorkerPollUtc == DateTime.MinValue
                ? null
                : (long)Math.Max(0, (DateTime.UtcNow - LastInSimWorkerPollUtc).TotalMilliseconds);
            return Results.Ok(new
            {
                ok = true,
                running = true,
                version = SkyWeave.Core.SkyWeaveVersion.Current,
                isFrozen = provider.IsWeatherFrozen,
                workerAgeMs
            });
        });

        app.MapGet("/api/v1/weather/diag", (HttpRequest request) =>
        {
            LastInSimWorkerPollUtc = DateTime.UtcNow;
            var stage = request.Query["stage"].FirstOrDefault() ?? "diag";
            var mode = request.Query["mode"].FirstOrDefault() ?? "";
            if ((int.TryParse(request.Query["applied"].FirstOrDefault(), out var appliedCount) && appliedCount > 0) ||
                (int.TryParse(request.Query["pushes"].FirstOrDefault(), out var pushesCount) && pushesCount > 0) ||
                string.Equals(stage, "push-ok", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(mode, "injecting", StringComparison.OrdinalIgnoreCase))
            {
                BridgeDiagVerified = true;
            }

            var qs = request.QueryString.HasValue ? request.QueryString.Value : "";
            BridgeDiagnosticLogged?.Invoke(null, $"[InSimWorker] stage={stage} {qs}");
            return Results.Ok(new { ok = true });
        });

        app.MapGet("/api/v1/weather/current", async (IWeatherDataProvider provider) =>
        {
            LastInSimWorkerPollUtc = DateTime.UtcNow;
            var snapshot = await provider.GetAircraftSnapshotAsync();
            if (snapshot?.State == null ||
                (snapshot.State.AltimeterHpa < 800 && string.IsNullOrWhiteSpace(snapshot.State.RawMetar)))
            {
                return Results.StatusCode(503);
            }

            var s = snapshot.State;
            var winds = s.WindsAloft != null && s.WindsAloft.Count > 0
                ? s.WindsAloft.OrderBy(w => w.AltitudeMeters).ToList()
                : [];
            var surfaceWind = winds.FirstOrDefault(w => w.IsSurfaceLayer) ?? winds.FirstOrDefault();
            var groundElevM = surfaceWind != null && double.IsFinite(surfaceWind.AltitudeMeters)
                ? Math.Round(Math.Max(0.0, surfaceWind.AltitudeMeters), 1)
                : 0.0;

            var mslTempC = Math.Round(s.TemperatureCelsius + 0.0065 * Math.Clamp(groundElevM, 0.0, 11000.0), 2);
            var qnhPa = Math.Round((s.AltimeterHpa > 800 && s.AltimeterHpa < 1100 ? s.AltimeterHpa : 1013.25) * 100.0, 1);

            double[] defaultLadderM = [0, 150.0, 914.4, 1828.8, 2743.2, 3657.6, 5486.4, 7315.2, 9144.0, 10363.2, 11887.2, 13411.2, 14935.2, 17068.8];
            var upperWinds = winds.Where(w => !w.IsSurfaceLayer && w.AltitudeMeters > groundElevM + 50.0).OrderBy(w => w.AltitudeMeters).ToList();
            var sfcDir = ((s.WindDirectionDegrees % 360.0) + 360.0) % 360.0;
            var sfcSpd = Math.Max(0.0, s.WindSpeedKnots);

            var windOut = new List<object>(14);
            for (var i = 0; i < 14; i++)
            {
                var altM = defaultLadderM[i];
                var aglM = altM - groundElevM;
                double dirDeg = sfcDir;
                // MSFS 2024 applies a 0.5x ground boundary-layer attenuation factor at surface elevation;
                // multiplying surface rungs by 2.0x makes in-sim AMBIENT WIND VELOCITY match the METAR 1:1.
                double spdKt = sfcSpd * 2.0;

                if (aglM > 200.0 && upperWinds.Count > 0)
                {
                    var upper = upperWinds.FirstOrDefault(w => w.AltitudeMeters >= altM) ?? upperWinds[^1];
                    var t = Math.Clamp((aglM - 200.0) / (760.0 - 200.0), 0.0, 1.0);
                    var blend = t * t * (3.0 - 2.0 * t);
                    var sfcCompSpd = sfcSpd * (2.0 - blend);
                    var uSfc = -sfcCompSpd * Math.Sin(sfcDir * Math.PI / 180.0);
                    var vSfc = -sfcCompSpd * Math.Cos(sfcDir * Math.PI / 180.0);
                    var uUp = -upper.SpeedKnots * Math.Sin(upper.DirectionDegrees * Math.PI / 180.0);
                    var vUp = -upper.SpeedKnots * Math.Cos(upper.DirectionDegrees * Math.PI / 180.0);
                    var uMix = uSfc + (uUp - uSfc) * blend;
                    var vMix = vSfc + (vUp - vSfc) * blend;
                    spdKt = Math.Sqrt(uMix * uMix + vMix * vMix);
                    dirDeg = ((Math.Atan2(-uMix, -vMix) * 180.0 / Math.PI) % 360.0 + 360.0) % 360.0;
                }

                windOut.Add(new
                {
                    altitudeM = altM,
                    directionDeg = Math.Round(dirDeg, 1),
                    speedKt = Math.Round(Math.Max(0.0, spdKt), 2),
                    turbulence = Math.Round(Math.Clamp(s.TurbulenceIndex, 0.0, 1.0), 2)
                });
            }

            var clouds = s.CloudLayers != null
                ? s.CloudLayers
                    .Where(c => c.CoveragePercent > 0.001)
                    .OrderBy(c => c.BaseMeters)
                    .Take(24)
                    .Select(c =>
                    {
                        var baseM = double.IsFinite(c.BaseMeters) && c.BaseMeters > 0
                            ? c.BaseMeters
                            : groundElevM + Math.Max(100.0, c.BaseFeetAgl * 0.3048);
                        var topM = double.IsFinite(c.TopMeters) && c.TopMeters > baseM
                            ? c.TopMeters
                            : Math.Max(baseM + 300.0, groundElevM + c.TopFeetAgl * 0.3048);
                        var cov01 = c.CoveragePercent > 1.0 ? c.CoveragePercent / 100.0 : c.CoveragePercent;
                        return new
                        {
                            baseM = Math.Round(baseM, 1),
                            topM = Math.Round(topM, 1),
                            coverage = Math.Round(Math.Clamp(cov01, 0.0, 1.0), 3),
                            density = Math.Round(Math.Clamp(c.Density > 0 ? c.Density : 0.65, 0.0, 1.0), 3),
                            scattering = c.IsConvective ? 0.0 : 0.90,
                            convective = c.IsConvective
                        };
                    })
                    .ToList()
                : [];

            if (s.VisibilityMeters > 0 && s.VisibilityMeters < 5000 && clouds.Count < 24)
            {
                var visCov = Math.Round(Math.Clamp(1.0 - (s.VisibilityMeters / 6000.0), 0.15, 0.95), 3);
                var visDen = Math.Round(Math.Clamp(1.0 - (s.VisibilityMeters / 7000.0), 0.35, 0.90), 3);
                clouds.Insert(0, new
                {
                    baseM = Math.Round(Math.Max(0.0, groundElevM - 30.0), 1),
                    topM = Math.Round(groundElevM + 220.0, 1),
                    coverage = visCov,
                    density = visDen,
                    scattering = 0.90,
                    convective = false
                });
            }

            var acAltM = snapshot.AltitudeFeet.HasValue && double.IsFinite(snapshot.AltitudeFeet.Value)
                ? Math.Round(snapshot.AltitudeFeet.Value * 0.3048, 1)
                : groundElevM;

            return Results.Ok(new
            {
                schemaVersion = 1,
                position = new { lat = Math.Round(s.Latitude, 4), lon = Math.Round(s.Longitude, 4) },
                groundElevationM = groundElevM,
                aircraftAltitudeM = acAltM,
                qnhPa,
                temperatureC = mslTempC,
                precipitationMmHr = Math.Round(Math.Max(0.0, s.PrecipitationRate), 2),
                thunderstorm = Math.Round(Math.Clamp(s.ThunderstormIntensity, 0.0, 1.0), 2),
                snowCoverM = 0.0,
                windSpeedUnit = "kt",
                instant = false,
                transitionScale = 0.25,
                simSpeed = 1.0,
                windLayers = windOut,
                cloudLayers = clouds,
                producedAt = new DateTimeOffset(snapshot.TimestampUtc == default ? DateTime.UtcNow : snapshot.TimestampUtc, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                degraded = false,
                modelOnly = false
            });
        });

        app.MapGet("/api/atmosphere", async (IWeatherDataProvider provider) =>
        {
            var atmoService = new AtmosphereModService();
            var tunables = atmoService.LoadTunables();
            bool installed = atmoService.IsInstalled(out int shaderCount, out bool hasAddon);
            var state = await provider.GetCurrentAircraftStateAsync();
            return Results.Ok(new
            {
                version = SkyWeave.Core.SkyWeaveVersion.AtmosphereModVersion,
                installed,
                compiledShaderCount = shaderCount,
                hasAddonBinary = hasAddon,
                dataFolder = atmoService.DataFolder,
                tunablesFilePath = atmoService.TunablesFilePath,
                enabled = tunables.Enabled,
                T = tunables.T,
                C = tunables.C,
                liveState = state?.Atmosphere
            });
        });

        app.MapPost("/api/atmosphere", async (HttpRequest request) =>
        {
            var atmoService = new AtmosphereModService();
            var tunables = atmoService.LoadTunables();

            using var doc = await System.Text.Json.JsonDocument.ParseAsync(request.Body);
            var root = doc.RootElement;

            if (root.TryGetProperty("reset", out var resetEl) && resetEl.ValueKind == System.Text.Json.JsonValueKind.True)
            {
                tunables.ResetToDefaults();
            }
            if (root.TryGetProperty("enabled", out var enEl) && (enEl.ValueKind == System.Text.Json.JsonValueKind.True || enEl.ValueKind == System.Text.Json.JsonValueKind.False))
            {
                tunables.Enabled = enEl.GetBoolean();
            }
            if (root.TryGetProperty("set", out var setEl) && setEl.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                foreach (var prop in setEl.EnumerateObject())
                {
                    if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.Number)
                    {
                        tunables.TrySetValue(prop.Name, prop.Value.GetDouble());
                    }
                }
            }

            bool saved = atmoService.SaveTunables(tunables);
            if (saved)
            {
                AtmosphereSettingsUpdated?.Invoke(null, tunables);
            }
            return Results.Ok(new
            {
                saved,
                enabled = tunables.Enabled,
                T = tunables.T,
                C = tunables.C
            });
        });
    }
}