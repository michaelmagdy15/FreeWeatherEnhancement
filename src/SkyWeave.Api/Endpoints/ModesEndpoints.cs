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
    private static void MapModesEndpoints(WebApplication app)
    {
        // Weather Freeze endpoints
        var getFreezeHandler = (IWeatherDataProvider provider) =>
        {
            return Results.Ok(new
            {
                isFrozen = provider.IsWeatherFrozen,
                anchorState = provider.GetAnchorState()
            });
        };
        app.MapGet("/api/weather/freeze", getFreezeHandler);
        app.MapGet("/api/freeze", getFreezeHandler);

        var postFreezeHandler = async (HttpRequest request, IWeatherDataProvider provider) =>
        {
            bool targetFrozen;
            try
            {
                using var reader = new StreamReader(request.Body);
                var body = await reader.ReadToEndAsync();
                if (string.IsNullOrWhiteSpace(body))
                {
                    targetFrozen = !provider.IsWeatherFrozen;
                }
                else
                {
                    var json = System.Text.Json.JsonDocument.Parse(body);
                    if (json.RootElement.TryGetProperty("frozen", out var prop))
                    {
                        targetFrozen = prop.GetBoolean();
                    }
                    else
                    {
                        targetFrozen = !provider.IsWeatherFrozen;
                    }
                }
            }
            catch
            {
                targetFrozen = !provider.IsWeatherFrozen;
            }

            provider.SetWeatherFrozen(targetFrozen);
            return Results.Ok(new
            {
                isFrozen = provider.IsWeatherFrozen,
                message = targetFrozen ? "Weather frozen" : "Weather dynamic"
            });
        };
        app.MapPost("/api/weather/freeze", postFreezeHandler);
        app.MapPost("/api/freeze", postFreezeHandler);

        // ERA5 Historical Weather Replay endpoints
        app.MapGet("/api/historical", (IWeatherDataProvider provider) =>
        {
            return Results.Ok(new
            {
                isHistoricalMode = provider.IsHistoricalMode,
                historicalTargetUtc = provider.HistoricalTargetUtc
            });
        });

        app.MapPost("/api/historical", async (HttpRequest request, IWeatherDataProvider provider) =>
        {
            bool enabled = true;
            DateTime? targetUtc = null;
            try
            {
                using var reader = new StreamReader(request.Body);
                var body = await reader.ReadToEndAsync();
                if (!string.IsNullOrWhiteSpace(body))
                {
                    var json = System.Text.Json.JsonDocument.Parse(body);
                    if (json.RootElement.TryGetProperty("enabled", out var enabledProp))
                    {
                        enabled = enabledProp.GetBoolean();
                    }
                    if (json.RootElement.TryGetProperty("targetUtc", out var dateProp))
                    {
                        if (DateTime.TryParse(dateProp.GetString(), out var parsedDate))
                        {
                            targetUtc = DateTime.SpecifyKind(parsedDate, DateTimeKind.Utc);
                        }
                    }
                }
            }
            catch { }

            await provider.SetHistoricalModeAsync(enabled, targetUtc);
            return Results.Ok(new
            {
                isHistoricalMode = provider.IsHistoricalMode,
                historicalTargetUtc = provider.HistoricalTargetUtc,
                message = enabled ? $"Historical replay active ({provider.HistoricalTargetUtc:yyyy-MM-dd HH:00}Z)" : "Live weather active"
            });
        });

        app.MapGet("/api/historical/weather", async (IWeatherDataProvider provider, double? lat, double? lon, string? station, string? targetUtc) =>
        {
            DateTime queryUtc = DateTime.UtcNow.Date.AddDays(-7).AddHours(12);
            if (!string.IsNullOrWhiteSpace(targetUtc) && DateTime.TryParse(targetUtc, out var parsed))
            {
                queryUtc = DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
            }

            double queryLat = lat ?? 0;
            double queryLon = lon ?? 0;

            if (queryLat == 0 && queryLon == 0)
            {
                var snap = await provider.GetAircraftSnapshotAsync();
                if (snap?.Latitude != null && snap?.Longitude != null)
                {
                    queryLat = snap.Latitude.Value;
                    queryLon = snap.Longitude.Value;
                }
                else
                {
                    return Results.BadRequest(new { error = "Coordinates required: specify lat and lon or await sim position." });
                }
            }

            var histState = await provider.FetchHistoricalWeatherAsync(queryLat, queryLon, queryUtc, station);
            return histState == null
                ? Results.NotFound(new { error = "Unable to fetch ERA5 historical weather for specified parameters." })
                : Results.Ok(histState);
        });

        // Sandbox / Manual Weather Studio endpoints
        app.MapGet("/api/sandbox", (IWeatherDataProvider provider) =>
        {
            var presets = SandboxWeatherScenario.GetDefaultPresets().Select(p => new
            {
                id = p.Id,
                name = p.Name,
                description = p.Description
            });

            return Results.Ok(new
            {
                isSandboxMode = provider.IsSandboxMode,
                currentScenario = provider.CurrentSandboxScenario,
                availablePresets = presets
            });
        });

        app.MapPost("/api/sandbox", async (HttpRequest request, IWeatherDataProvider provider) =>
        {
            try
            {
                using var reader = new StreamReader(request.Body);
                var body = await reader.ReadToEndAsync();
                if (string.IsNullOrWhiteSpace(body))
                {
                    await provider.SetSandboxModeAsync(true);
                    return Results.Ok(new
                    {
                        isSandboxMode = provider.IsSandboxMode,
                        scenario = provider.CurrentSandboxScenario
                    });
                }

                var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var scenario = System.Text.Json.JsonSerializer.Deserialize<SandboxWeatherScenario>(body, options);
                if (scenario != null)
                {
                    await provider.ApplySandboxScenarioAsync(scenario);
                    return Results.Ok(new
                    {
                        isSandboxMode = provider.IsSandboxMode,
                        scenario = provider.CurrentSandboxScenario
                    });
                }

                return Results.BadRequest(new { error = "Invalid scenario payload" });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        app.MapPost("/api/sandbox/preset", async (HttpRequest request, IWeatherDataProvider provider, string? preset) =>
        {
            string? presetId = preset;
            if (string.IsNullOrWhiteSpace(presetId))
            {
                try
                {
                    using var reader = new StreamReader(request.Body);
                    var body = await reader.ReadToEndAsync();
                    if (!string.IsNullOrWhiteSpace(body))
                    {
                        var json = System.Text.Json.JsonDocument.Parse(body);
                        if (json.RootElement.TryGetProperty("preset", out var prop))
                        {
                            presetId = prop.GetString();
                        }
                    }
                }
                catch { }
            }

            if (string.IsNullOrWhiteSpace(presetId))
            {
                return Results.BadRequest(new { error = "preset identifier is required" });
            }

            await provider.ApplySandboxPresetAsync(presetId);
            return Results.Ok(new
            {
                isSandboxMode = provider.IsSandboxMode,
                scenario = provider.CurrentSandboxScenario
            });
        });

        app.MapPost("/api/sandbox/disable", async (IWeatherDataProvider provider) =>
        {
            await provider.SetSandboxModeAsync(false);
            return Results.Ok(new
            {
                isSandboxMode = provider.IsSandboxMode,
                message = "Sandbox disabled. Returned to live weather."
            });
        });

        // Offline Weather & Corridor Preloader Endpoints
        app.MapGet("/api/offline/packages", async (IWeatherDataProvider provider) =>
        {
            var packages = await provider.GetOfflinePackagesAsync();
            return Results.Ok(new
            {
                isOfflineMode = provider.IsOfflineMode,
                activePackageId = provider.ActiveOfflinePackageId,
                activePackageName = provider.ActiveOfflinePackageName,
                packages
            });
        });

        app.MapGet("/api/offline/active", async (IWeatherDataProvider provider) =>
        {
            var active = await provider.GetActiveOfflinePackageAsync();
            return active == null
                ? Results.NotFound(new { error = "no offline package active", isOfflineMode = false })
                : Results.Ok(active);
        });

        app.MapPost("/api/offline/activate", async (HttpRequest request, IWeatherDataProvider provider) =>
        {
            string? packageId = null;
            try
            {
                var body = await request.ReadFromJsonAsync<System.Text.Json.JsonElement>();
                if (body.ValueKind == System.Text.Json.JsonValueKind.Object && body.TryGetProperty("packageId", out var prop))
                {
                    packageId = prop.GetString();
                }
            }
            catch
            {
                // Accept empty body to activate first package / default
            }

            var ok = await provider.SetOfflineModeAsync(true, packageId);
            return Results.Ok(new
            {
                success = ok,
                isOfflineMode = provider.IsOfflineMode,
                activePackageId = provider.ActiveOfflinePackageId,
                activePackageName = provider.ActiveOfflinePackageName
            });
        });

        app.MapPost("/api/offline/deactivate", async (IWeatherDataProvider provider) =>
        {
            await provider.SetOfflineModeAsync(false);
            return Results.Ok(new
            {
                isOfflineMode = provider.IsOfflineMode,
                message = "Offline mode deactivated. Returned to live weather."
            });
        });

        app.MapPost("/api/offline/create", async (HttpRequest request, IWeatherDataProvider provider) =>
        {
            OfflinePackageCreateRequest? req = null;
            try
            {
                req = await request.ReadFromJsonAsync<OfflinePackageCreateRequest>();
            }
            catch
            {
                req = new OfflinePackageCreateRequest();
            }

            req ??= new OfflinePackageCreateRequest();
            var pkg = await provider.CreateOfflinePackageAsync(req);
            return pkg != null
                ? Results.Ok(pkg)
                : Results.BadRequest(new { error = "failed to create offline package" });
        });

        app.MapDelete("/api/offline/packages/{id}", async (string id, IWeatherDataProvider provider) =>
        {
            var ok = await provider.DeleteOfflinePackageAsync(id);
            return ok
                ? Results.Ok(new { success = true, deletedId = id })
                : Results.NotFound(new { error = "package not found or delete failed" });
        });

        app.MapGet("/api/offline/preset/egypt", async (IWeatherDataProvider provider) =>
        {
            var packages = await provider.GetOfflinePackagesAsync();
            var existing = packages.FirstOrDefault(p => p.RegionCode == "EG" || p.IcaoPrefix == "HE");
            if (existing != null)
            {
                await provider.SetOfflineModeAsync(true, existing.Id);
                return Results.Ok(new
                {
                    status = "existing_activated",
                    isOfflineMode = provider.IsOfflineMode,
                    packageId = existing.Id,
                    packageName = existing.Name,
                    stationCount = existing.StationCount
                });
            }

            var req = new OfflinePackageCreateRequest
            {
                Preset = "egypt",
                ActivateImmediately = true
            };
            var created = await provider.CreateOfflinePackageAsync(req);
            return Results.Ok(new
            {
                status = "created_and_activated",
                isOfflineMode = provider.IsOfflineMode,
                packageId = created?.Id,
                packageName = created?.Name,
                stationCount = created?.StationCount
            });
        });

        // Wave 2 Operation Mode Selector Endpoints
        app.MapGet("/api/mode", (IWeatherDataProvider provider) =>
        {
            var modes = Enum.GetValues<SkyWeaveOperationMode>().Select(m => new
            {
                id = m.ToString(),
                name = SkyWeaveOperationModeInfo.GetDisplayName(m),
                badge = SkyWeaveOperationModeInfo.GetShortBadge(m),
                description = SkyWeaveOperationModeInfo.GetDescription(m)
            });

            return Results.Ok(new
            {
                mode = provider.OperationMode.ToString(),
                badge = SkyWeaveOperationModeInfo.GetShortBadge(provider.OperationMode),
                modes
            });
        });

        app.MapPost("/api/mode", async (HttpRequest request, IWeatherDataProvider provider) =>
        {
            string? requestedMode = null;
            try
            {
                var doc = await request.ReadFromJsonAsync<System.Text.Json.JsonElement>();
                if (doc.ValueKind == System.Text.Json.JsonValueKind.Object && doc.TryGetProperty("mode", out var modeProp))
                {
                    requestedMode = modeProp.GetString();
                }
            }
            catch
            {
                return Results.BadRequest(new { error = "Invalid JSON payload; expected {\"mode\":\"SkyWeaveDirect|LivePreset|AtmosphereOnly\"}" });
            }

            if (string.IsNullOrWhiteSpace(requestedMode) || !Enum.TryParse<SkyWeaveOperationMode>(requestedMode, ignoreCase: true, out var parsedMode))
            {
                return Results.BadRequest(new { error = "Unsupported mode. Valid values: LivePreset, SkyWeaveDirect, AtmosphereOnly." });
            }

            provider.SetOperationMode(parsedMode);
            return Results.Ok(new
            {
                mode = provider.OperationMode.ToString(),
                badge = SkyWeaveOperationModeInfo.GetShortBadge(provider.OperationMode),
                description = SkyWeaveOperationModeInfo.GetDescription(provider.OperationMode)
            });
        });

        // Wave 2 Seasonal AtmosphereMod 0.8.0 Presets
        app.MapGet("/api/atmosphere/seasonal", (IWeatherDataProvider provider) =>
        {
            var svc = provider.GetAtmosphereModService();
            if (svc == null)
            {
                return Results.Ok(new
                {
                    autoSeasonalEnabled = false,
                    activeSeason = AtmosphereSeason.Spring.ToString(),
                    activeTimeOfDay = AtmosphereTimeOfDay.Daytime.ToString(),
                    slots = SeasonalAtmosphereCatalog.CreateDefaults().Values.ToList()
                });
            }

            return Results.Ok(new
            {
                autoSeasonalEnabled = svc.AutoSeasonalEnabled,
                activeSeason = svc.ActiveSeason.ToString(),
                activeTimeOfDay = svc.ActiveTimeOfDay.ToString(),
                slots = svc.LoadSeasonalPresets()
            });
        });

        app.MapPost("/api/atmosphere/seasonal", async (HttpRequest request, IWeatherDataProvider provider) =>
        {
            var svc = provider.GetAtmosphereModService();
            if (svc == null)
                return Results.BadRequest(new { error = "AtmosphereModService unavailable" });

            try
            {
                var doc = await request.ReadFromJsonAsync<System.Text.Json.JsonElement>();
                if (doc.ValueKind != System.Text.Json.JsonValueKind.Object)
                    return Results.BadRequest(new { error = "Expected JSON object" });

                if (doc.TryGetProperty("autoEnabled", out var autoProp) && (autoProp.ValueKind == System.Text.Json.JsonValueKind.True || autoProp.ValueKind == System.Text.Json.JsonValueKind.False))
                {
                    svc.AutoSeasonalEnabled = autoProp.GetBoolean();
                }

                if (doc.TryGetProperty("saveSlot", out var saveSlotEl) && saveSlotEl.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    var slot = System.Text.Json.JsonSerializer.Deserialize<SeasonalAtmosphereSlot>(
                        saveSlotEl.GetRawText(),
                        new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (slot != null)
                        svc.SaveSeasonalPreset(slot);
                }

                if (doc.TryGetProperty("season", out var seasonEl) && doc.TryGetProperty("timeOfDay", out var todEl) &&
                    Enum.TryParse<AtmosphereSeason>(seasonEl.GetString(), ignoreCase: true, out var parsedSeason) &&
                    Enum.TryParse<AtmosphereTimeOfDay>(todEl.GetString(), ignoreCase: true, out var parsedTod))
                {
                    svc.ApplySeasonalPreset(parsedSeason, parsedTod);
                }

                return Results.Ok(new
                {
                    autoSeasonalEnabled = svc.AutoSeasonalEnabled,
                    activeSeason = svc.ActiveSeason.ToString(),
                    activeTimeOfDay = svc.ActiveTimeOfDay.ToString(),
                    slots = svc.LoadSeasonalPresets()
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        // Wave 2 NHC Tropical Cyclone Feed & Keyless Satellite Map Overlay Config
        app.MapGet("/api/cyclones", (IWeatherDataProvider provider) =>
        {
            var cyclones = provider.GetActiveCyclones();
            return Results.Ok(new
            {
                count = cyclones.Count,
                cyclones
            });
        });

        app.MapGet("/api/satellite/config", (double? lat, double? lon, string? provider) =>
        {
            double queryLon = lon ?? 0.0;
            SatelliteLayerProvider requested = Enum.TryParse<SatelliteLayerProvider>(provider, ignoreCase: true, out var parsed)
                ? parsed
                : SatelliteLayerProvider.Auto;
            var resolved = SatelliteTileService.ResolveProvider(requested, queryLon);

            return Results.Ok(new
            {
                requestedProvider = requested.ToString(),
                resolvedProvider = resolved.ToString(),
                label = SatelliteTileService.GetDisplayLabel(resolved),
                tileUrlTemplate = SatelliteTileService.GetTemplateUrlForWebMap(resolved),
                attribution = "NASA GIBS / NOAA GOES / EUMETSAT View WMS (Keyless)",
                isMapOverlayOnly = true
            });
        });
    }
}