using SkyWeave.Core.Models;
using SkyWeave.Core.Services;
using Xunit;

namespace SkyWeave.Core.Tests;

public class ManualFlightPlanTests
{
    private readonly StationFinder _stationFinder = new();

    [Fact]
    public async Task BuildManualPlanAsync_ValidFromToAirports_GeneratesGreatCircleWaypointsAndStages()
    {
        var svc = new ManualFlightPlanService(_stationFinder);

        var (ok, plan, error) = await svc.BuildManualPlanAsync(new ManualFlightPlanRequest(
            OriginIcao: "heca",
            DestinationIcao: "hegn",
            CruiseAltitudeFt: 29000,
            AlternateIcao: "hesn",
            AircraftType: "A320"));

        Assert.True(ok, error);
        Assert.NotNull(plan);
        Assert.Equal("HECA", plan!.Origin);
        Assert.Equal("HEGN", plan.Destination);
        Assert.Equal("HESN", plan.Alternate);
        Assert.Equal(29000, plan.CruiseAltitudeFt);
        Assert.Equal("MANUAL", plan.AiracCycle);
        Assert.True(plan.EstimatedTimeEnrouteMinutes >= 15);
        Assert.True(plan.Waypoints.Count >= 4);
        Assert.Equal("HECA", plan.Waypoints[0].Identifier);
        Assert.Equal("HEGN", plan.Waypoints[^1].Identifier);
        Assert.Contains(plan.Waypoints, w => w.Stage == WaypointStage.Climb);
        Assert.Contains(plan.Waypoints, w => w.Stage == WaypointStage.Cruise);
        Assert.Contains(plan.Waypoints, w => w.Stage == WaypointStage.Descent);
    }

    [Theory]
    [InlineData("", "KJFK")]
    [InlineData("HECA", "")]
    [InlineData("HECA", "HECA")]
    [InlineData("ZZZZ", "KJFK")]
    public async Task BuildManualPlanAsync_InvalidInputs_ReturnsHelpfulError(string from, string to)
    {
        var svc = new ManualFlightPlanService(_stationFinder);
        var (ok, plan, error) = await svc.BuildManualPlanAsync(new ManualFlightPlanRequest(from, to));

        Assert.False(ok);
        Assert.Null(plan);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public async Task RefreshRouteWeatherAsync_PrePopulatedCache_UpdatesWaypointsAndNextRefresh20Min()
    {
        var cache = new WeatherCache();
        using var http = new HttpClient();
        var metarFetcher = new SkyWeave.Core.Fetchers.MetarFetcher(http, _stationFinder);
        var windsFetcher = new SkyWeave.Core.Fetchers.WindsAloftFetcher(http);
        var svc = new ManualFlightPlanService(_stationFinder, metarFetcher, windsFetcher, cache);

        var (ok, plan, error) = await svc.BuildManualPlanAsync(new ManualFlightPlanRequest("HECA", "HEGN", 28000));
        Assert.True(ok, error);
        Assert.NotNull(plan);

        // Seed cache offline for origin/dest METARs and route sample wind profiles
        await cache.GetOrFetchAsync("metar:icao:HECA", () => Task.FromResult<MetarData?>(new MetarData
        {
            StationId = "HECA",
            FlightCategory = "VFR",
            WindDirectionDegrees = 140,
            WindSpeedKnots = 10,
            TemperatureCelsius = 24,
            AltimeterHpa = 1013,
            Clouds = new List<MetarCloud>
            {
                new() { Coverage = "FEW", BaseFeet = 2500, Type = "FEW" },
                new() { Coverage = "SCT", BaseFeet = 5000, Type = "SCT" }
            }
        }), TimeSpan.FromMinutes(10));

        await cache.GetOrFetchAsync("metar:icao:HEGN", () => Task.FromResult<MetarData?>(new MetarData
        {
            StationId = "HEGN",
            FlightCategory = "VFR",
            WindDirectionDegrees = 350,
            WindSpeedKnots = 14,
            TemperatureCelsius = 27,
            AltimeterHpa = 1011
        }), TimeSpan.FromMinutes(10));

        foreach (var wp in plan!.Waypoints)
        {
            var latKey = wp.Latitude.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            var lonKey = wp.Longitude.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            await cache.GetOrFetchAsync($"winds:{latKey},{lonKey}", () => Task.FromResult<WindsAloftData?>(new WindsAloftData
            {
                Latitude = wp.Latitude,
                Longitude = wp.Longitude,
                SourceModel = "OfflineTest",
                PressureLevels = new List<PressureLevelData>
                {
                    new() { PressureHpa = 1000, GeopotentialHeightMeters = 100, AltitudeMeters = 100, AltitudeFeet = 328, WindDirectionDegrees = 140, WindSpeedKnots = 10, TemperatureCelsius = 24, CloudCoverPercent = 25 },
                    new() { PressureHpa = 500, GeopotentialHeightMeters = 5500, AltitudeMeters = 5500, AltitudeFeet = 18045, WindDirectionDegrees = 260, WindSpeedKnots = 35, TemperatureCelsius = -14, CloudCoverPercent = 50 },
                    new() { PressureHpa = 300, GeopotentialHeightMeters = 9100, AltitudeMeters = 9100, AltitudeFeet = 29855, WindDirectionDegrees = 275, WindSpeedKnots = 65, TemperatureCelsius = -42, CloudCoverPercent = 30 }
                }
            }), TimeSpan.FromMinutes(20));
        }

        var summary = await svc.RefreshRouteWeatherAsync(plan, TimeSpan.FromMinutes(20), refreshCount: 1);

        Assert.Equal("HECA", summary.Origin);
        Assert.Equal("HEGN", summary.Destination);
        Assert.Equal(plan.Waypoints.Count, summary.WaypointsUpdated);
        Assert.True(summary.CloudLayersFound >= 3);
        Assert.NotNull(summary.NextRefreshUtc);
        Assert.Equal(20.0, (summary.NextRefreshUtc!.Value - summary.RefreshedUtc).TotalMinutes, 1);
        Assert.Contains("HECA", summary.OriginSummary);
        Assert.Contains("HEGN", summary.DestinationSummary);
        Assert.Equal(140, plan.Waypoints[0].WindDirection);
        Assert.Equal(350, plan.Waypoints[^1].WindDirection);

        // Enroute cruise waypoint must reflect geopotential-interpolated upper-level winds (~60 kt)
        var cruiseWp = plan.Waypoints.First(w => w.Stage == WaypointStage.Cruise);
        Assert.InRange(cruiseWp.WindSpeedKt, 45, 70);
        Assert.InRange(cruiseWp.TemperatureC, -46, -32);
    }

    [Fact]
    public void WeatherEngine_DefaultsTo20MinRouteAutoRefresh_AndClampsSafely()
    {
        using var engine = new WeatherEngine(_stationFinder);
        Assert.True(engine.RouteAutoRefreshEnabled);
        Assert.Equal(TimeSpan.FromMinutes(20), engine.RouteRefreshInterval);

        engine.SetRouteRefreshIntervalMinutes(1);
        Assert.Equal(TimeSpan.FromMinutes(5), engine.RouteRefreshInterval);

        engine.SetRouteRefreshIntervalMinutes(200);
        Assert.Equal(TimeSpan.FromMinutes(120), engine.RouteRefreshInterval);

        engine.SetRouteRefreshIntervalMinutes(20);
        Assert.Equal(TimeSpan.FromMinutes(20), engine.RouteRefreshInterval);

        engine.SetFlightPlan(new SimBriefPlan
        {
            Origin = "HECA",
            Destination = "HEGN",
            Waypoints = new List<SimBriefWaypoint>
            {
                new() { Identifier = "HECA", Latitude = 30.12, Longitude = 31.41, AltitudeFt = 382 },
                new() { Identifier = "HEGN", Latitude = 27.18, Longitude = 33.80, AltitudeFt = 52 }
            }
        });
        Assert.NotNull(engine.AnchorManager.FlightPlan);

        engine.ClearFlightPlan();
        Assert.Null(engine.AnchorManager.FlightPlan);
        Assert.Null(engine.LastRouteWeatherRefreshUtc);
        Assert.Null(engine.LastRouteWeatherSummary);
    }
}
