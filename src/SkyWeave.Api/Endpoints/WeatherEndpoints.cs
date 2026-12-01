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
    private static void MapWeatherEndpoints(WebApplication app, bool allowLanAccess, int port, string? wwwrootDir)
    {
        // Health check endpoint
        app.MapGet("/health", (IWeatherDataProvider provider, IServiceProvider sp) =>
        {
            var engine = sp.GetService<WeatherEngine>();
            var localUrl = EfbConnectionHelper.GetLocalUrl(port);
            var lanUrls = allowLanAccess ? EfbConnectionHelper.GetLanUrls(port) : Array.Empty<string>();

            return Results.Ok(new
            {
                status = "ok",
                service = "SkyWeave",
                version = SkyWeave.Core.SkyWeaveVersion.Current,
                port,
                allowLanAccess,
                hasStaticAssets = wwwrootDir != null && File.Exists(Path.Combine(wwwrootDir, "index.html")),
                localUrl,
                lanUrls,
                lastError = engine?.LastError,
                timeUtc = DateTime.UtcNow
            });
        });

        // Status endpoint: { isRunning, version, simConnected, isInjecting, currentStation }
        var statusHandler = async (IWeatherDataProvider provider) =>
        {
            var status = await provider.GetStatusAsync();
            return Results.Ok(status);
        };
        app.MapGet("/api/status", statusHandler);
        app.MapGet("/status", statusHandler);

        // Snapshot endpoint: versioned snapshot of active aircraft weather state
        var snapshotHandler = async (HttpRequest request, IWeatherDataProvider provider) =>
        {
            var snapshot = await provider.GetAircraftSnapshotAsync();
            if (snapshot == null)
            {
                return Results.Json(new
                {
                    error = "weather data unavailable",
                    reason = "awaiting_sim_position",
                    message = "Awaiting simulator aircraft position fix. Connect MSFS or provide coordinates/station."
                }, statusCode: 503);
            }

            if (request.Query.ContainsKey("_"))
            {
                var now = DateTime.UtcNow;
                if ((now - _lastSnapshotPollLogUtc).TotalSeconds >= 10)
                {
                    _lastSnapshotPollLogUtc = now;
                    BridgeDiagnosticLogged?.Invoke(null, $"In-sim HTTP poll active (/api/snapshot, verified={BridgeDiagVerified}, panelPatched={BridgePanelPatched})");
                }
            }

            return Results.Ok(snapshot);
        };
        app.MapGet("/api/snapshot", snapshotHandler);
        app.MapGet("/snapshot", snapshotHandler);

        // EFB tablet snapshot endpoint
        var efbHandler = async (IWeatherDataProvider provider, double? lat, double? lon, string? station) =>
        {
            var snapshot = await provider.GetEfbSnapshotAsync(lat, lon, station);
            return snapshot == null
                ? Results.Json(new
                {
                    error = "weather data unavailable",
                    reason = "awaiting_sim_position",
                    message = "Awaiting simulator aircraft position fix. Connect MSFS or provide coordinates/station."
                }, statusCode: 503)
                : Results.Ok(snapshot);
        };
        app.MapGet("/api/efb", efbHandler);
        app.MapGet("/api/efb/snapshot", efbHandler);
        app.MapGet("/efb", efbHandler);

        app.MapGet("/api/sources/health", (IWeatherDataProvider provider) =>
            Results.Ok(provider.GetSourceHealth()));

        // State endpoint
        var stateHandler = async (IWeatherDataProvider provider, double? lat, double? lon, string? station) =>
        {
            var state = await provider.GetStateAsync(lat, lon, station);
            return state == null
                ? Results.Json(new
                {
                    error = "weather data unavailable",
                    reason = "awaiting_sim_position",
                    message = "Awaiting simulator aircraft position fix. Connect MSFS or provide coordinates/station."
                }, statusCode: 503)
                : Results.Json(state);
        };
        app.MapGet("/api/state", stateHandler);
        app.MapGet("/state", stateHandler);

        // METAR endpoint
        var metarHandler = async (IWeatherDataProvider provider, double? lat, double? lon, string? station) =>
        {
            var metar = await provider.GetMetarAsync(lat, lon, station);
            return metar == null
                ? Results.Json(new
                {
                    error = "metar unavailable",
                    reason = "awaiting_sim_position",
                    message = "Awaiting simulator aircraft position fix. Connect MSFS or provide coordinates/station."
                }, statusCode: 503)
                : Results.Json(metar);
        };
        app.MapGet("/api/metar", metarHandler);
        app.MapGet("/metar", metarHandler);

        // Hazards endpoint
        var hazardsHandler = async (IWeatherDataProvider provider, double? lat, double? lon, string? station) =>
        {
            var hazards = await provider.GetHazardsAsync(lat, lon, station);
            return hazards == null
                ? Results.Json(new
                {
                    error = "hazards unavailable",
                    reason = "awaiting_sim_position",
                    message = "Awaiting simulator aircraft position fix. Connect MSFS or provide coordinates/station."
                }, statusCode: 503)
                : Results.Json(hazards);
        };
        app.MapGet("/api/hazards", hazardsHandler);
        app.MapGet("/hazards", hazardsHandler);

        // Traffic endpoint: returns live SimConnect AI/multiplayer traffic within 15 NM and wake status
        app.MapGet("/api/traffic", (IWeatherDataProvider provider) =>
        {
            var traffic = provider.GetNearbyTraffic();
            return Results.Ok(new
            {
                count = traffic.Count,
                hasWakeEncounter = provider.HasWakeEncounter,
                traffic = traffic.Select(t => new
                {
                    callsign = t.Callsign,
                    latitude = t.Latitude,
                    longitude = t.Longitude,
                    altitudeFeet = t.AltitudeFeet,
                    headingDegrees = t.HeadingDegrees,
                    speedKnots = t.SpeedKnots,
                    groundSpeedKnots = t.GroundSpeedKnots,
                    weightClass = t.WeightClass.ToString(),
                    onGround = t.OnGround,
                    distanceNm = t.DistanceNm,
                    relativeBearingDegrees = t.RelativeBearingDegrees,
                    altitudeDeltaFeet = t.AltitudeDeltaFeet,
                    isInWakeZone = t.IsInWakeZone
                })
            });
        });

        // Online ATC Network ATIS endpoints
        Func<HttpRequest, IWeatherDataProvider, string?, Task<IResult>> atisHandler = async (HttpRequest request, IWeatherDataProvider provider, string? station) =>
        {
            var reqStation = !string.IsNullOrWhiteSpace(station) ? station : request.Query["station"].FirstOrDefault();
            var atis = await provider.GetAtisAsync(reqStation);
            if (atis == null)
            {
                return Results.Json(new
                {
                    error = "No ATIS available for station",
                    station = reqStation
                }, statusCode: 404);
            }
            return Results.Json(atis);
        };
        app.MapGet("/api/atis", atisHandler);
        app.MapGet("/atis", atisHandler);
        app.MapGet("/api/vatsim/atis", atisHandler);

        // Airport stations list for quick station switcher
        app.MapGet("/api/stations", () =>
        {
            var stations = _stationFinder.AllAirports.Select(a => new
            {
                icao = a.IcaoId,
                name = a.Name,
                lat = a.Latitude,
                lon = a.Longitude
            });
            return Results.Ok(stations);
        });

        // Runway crosswind and headwind analysis endpoints
        var runwaysHandler = async (IWeatherDataProvider provider, string? icao, HttpRequest request) =>
        {
            var stationParam = !string.IsNullOrWhiteSpace(icao)
                ? icao
                : (request.Query.TryGetValue("station", out var s) ? s.ToString() : (request.Query.TryGetValue("icao", out var c) ? c.ToString() : null));

            var report = await provider.GetRunwayReportAsync(stationParam);
            if (report == null)
            {
                var aircraftState = await provider.GetCurrentAircraftStateAsync();
                if (aircraftState != null && !string.IsNullOrWhiteSpace(aircraftState.StationId) &&
                    (string.IsNullOrWhiteSpace(stationParam) || string.Equals(aircraftState.StationId, stationParam, StringComparison.OrdinalIgnoreCase)))
                {
                    report = RunwayWindCalculator.AnalyzeStationRunways(
                        aircraftState.StationId,
                        aircraftState.WindDirectionDegrees,
                        aircraftState.WindSpeedKnots,
                        aircraftState.WindGustKnots,
                        plannedRunway: aircraftState.Atis?.RunwayInUse);
                }
            }

            if (report == null)
            {
                return Results.Json(new
                {
                    error = "Runway analysis unavailable for requested station",
                    station = stationParam ?? "CURRENT"
                }, statusCode: 404);
            }

            return Results.Json(report);
        };

        app.MapGet("/api/runways", (IWeatherDataProvider provider, HttpRequest request) => runwaysHandler(provider, null, request));
        app.MapGet("/api/runways/{icao}", (IWeatherDataProvider provider, string icao, HttpRequest request) => runwaysHandler(provider, icao, request));
        app.MapGet("/runways", (IWeatherDataProvider provider, HttpRequest request) => runwaysHandler(provider, null, request));

        // AtmosphereMod 0.8.0 optics, ozone climatology, cloud anchoring & tunables.ini endpoints
        app.MapGet("/runways/{icao}", (IWeatherDataProvider provider, string icao, HttpRequest request) => runwaysHandler(provider, icao, request));
    }
}