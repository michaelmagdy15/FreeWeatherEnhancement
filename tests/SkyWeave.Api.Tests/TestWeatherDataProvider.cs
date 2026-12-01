using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SkyWeave.Api;
using SkyWeave.Core.Decoders;
using SkyWeave.Core.Models;
using SkyWeave.Core.Plugins;

namespace SkyWeave.Api.Tests;

public class TestWeatherDataProvider : IWeatherDataProvider
{
    public bool HasPositionFix { get; set; } = true;
    public AircraftWeatherSnapshot? MockSnapshot { get; set; }
    private SkyWeaveOperationMode _operationMode = SkyWeaveOperationMode.LivePreset;
    private readonly SkyWeave.Core.Services.AtmosphereModService _atmosphereModService =
        new(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "skyweave-api-test-atmo-" + Guid.NewGuid().ToString("N")));
    public List<TropicalCyclone> MockCyclones { get; } = new();

    public SkyWeaveOperationMode OperationMode => _operationMode;
    public void SetOperationMode(SkyWeaveOperationMode mode) => _operationMode = mode;
    public IReadOnlyList<TropicalCyclone> GetActiveCyclones() => MockCyclones;
    public SkyWeave.Core.Services.AtmosphereModService? GetAtmosphereModService() => _atmosphereModService;

    public Task<ApiStatus> GetStatusAsync()
    {
        return Task.FromResult(new ApiStatus
        {
            IsRunning = true,
            Version = SkyWeave.Core.SkyWeaveVersion.Current,
            SimConnected = true,
            IsInjecting = true,
            CurrentStation = "KJFK",
            HasPositionFix = HasPositionFix,
            SequenceNumber = 1
        });
    }

    public Task<AircraftWeatherSnapshot?> GetAircraftSnapshotAsync()
    {
        if (MockSnapshot != null) return Task.FromResult<AircraftWeatherSnapshot?>(MockSnapshot);
        if (!HasPositionFix) return Task.FromResult<AircraftWeatherSnapshot?>(null);

        var state = new WeatherState
        {
            StationId = "KJFK",
            Latitude = 40.6399,
            Longitude = -73.7787,
            TemperatureCelsius = 22.5,
            DewpointCelsius = 15.0,
            AltimeterHpa = 1015.0,
            VisibilityMeters = 16093.44,
            WindDirectionDegrees = 180,
            WindSpeedKnots = 12,
            FlightCategory = "VFR"
        };

        return Task.FromResult<AircraftWeatherSnapshot?>(new AircraftWeatherSnapshot
        {
            SnapshotId = "test-snapshot-123",
            SequenceNumber = 1,
            TimestampUtc = DateTime.UtcNow,
            SimConnected = true,
            IsInjecting = true,
            HasPositionFix = true,
            Latitude = 40.6399,
            Longitude = -73.7787,
            AltitudeFeet = 5000,
            StationId = "KJFK",
            OperationMode = _operationMode.ToString(),
            State = state,
            Atis = new VatsimAtisInfo
            {
                IcaoId = "KJFK",
                AtisLetter = "B",
                AltimeterHpa = 1015.0,
                AltimeterInHg = 29.97,
                WindDirection = 180,
                WindSpeedKt = 12,
                RunwayInUse = "31L",
                RawText = "KJFK ATIS INFO BRAVO 1200Z 18012KT QNH 1015 RWY 31L"
            }
        });
    }

    public Task<WeatherState?> GetCurrentAircraftStateAsync()
    {
        if (!HasPositionFix) return Task.FromResult<WeatherState?>(null);

        return Task.FromResult<WeatherState?>(new WeatherState
        {
            StationId = "KJFK",
            Latitude = 40.6399,
            Longitude = -73.7787,
            TemperatureCelsius = 22.5,
            DewpointCelsius = 15.0,
            AltimeterHpa = 1015.0,
            VisibilityMeters = 16093.44,
            WindDirectionDegrees = 180,
            WindSpeedKnots = 12,
            FlightCategory = "VFR"
        });
    }

    public Task<WeatherState?> GetStateAsync(double? latitude = null, double? longitude = null, string? station = null)
    {
        if (latitude.HasValue && longitude.HasValue)
        {
            return Task.FromResult<WeatherState?>(new WeatherState
            {
                StationId = station ?? "CUSTOM",
                Latitude = latitude.Value,
                Longitude = longitude.Value,
                TemperatureCelsius = 22.5,
                DewpointCelsius = 15.0,
                AltimeterHpa = 1015.0,
                VisibilityMeters = 16093.44,
                WindDirectionDegrees = 180,
                WindSpeedKnots = 12,
                FlightCategory = "VFR"
            });
        }

        if (!string.IsNullOrWhiteSpace(station))
        {
            return Task.FromResult<WeatherState?>(new WeatherState
            {
                StationId = station,
                Latitude = 40.6399,
                Longitude = -73.7787,
                TemperatureCelsius = 22.5,
                DewpointCelsius = 15.0,
                AltimeterHpa = 1015.0,
                VisibilityMeters = 16093.44,
                WindDirectionDegrees = 180,
                WindSpeedKnots = 12,
                FlightCategory = "VFR"
            });
        }

        if (!HasPositionFix) return Task.FromResult<WeatherState?>(null);

        return Task.FromResult<WeatherState?>(new WeatherState
        {
            StationId = "KJFK",
            Latitude = 40.6399,
            Longitude = -73.7787,
            TemperatureCelsius = 22.5,
            DewpointCelsius = 15.0,
            AltimeterHpa = 1015.0,
            VisibilityMeters = 16093.44,
            WindDirectionDegrees = 180,
            WindSpeedKnots = 12,
            FlightCategory = "VFR"
        });
    }

    public Task<MetarData?> GetMetarAsync(double? latitude = null, double? longitude = null, string? station = null)
    {
        if (!latitude.HasValue && !longitude.HasValue && string.IsNullOrWhiteSpace(station) && !HasPositionFix)
        {
            return Task.FromResult<MetarData?>(null);
        }

        return Task.FromResult<MetarData?>(new MetarData
        {
            StationId = station ?? "KJFK",
            TemperatureCelsius = 22.5,
            FlightCategory = "VFR"
        });
    }

    public Task<List<WeatherHazard>?> GetHazardsAsync(double? latitude = null, double? longitude = null, string? station = null)
    {
        if (!latitude.HasValue && !longitude.HasValue && string.IsNullOrWhiteSpace(station) && !HasPositionFix)
        {
            return Task.FromResult<List<WeatherHazard>?>(null);
        }

        return Task.FromResult<List<WeatherHazard>?>(new List<WeatherHazard>
        {
            new() { Type = HazardType.TurbulenceSigmet, Description = "Moderate clear air turbulence", Severity = 0.5 }
        });
    }

    public Task<EfbSnapshot?> GetEfbSnapshotAsync(double? latitude = null, double? longitude = null, string? station = null)
    {
        bool isBriefing = (latitude.HasValue && longitude.HasValue) || !string.IsNullOrWhiteSpace(station);
        if (!isBriefing && !HasPositionFix)
        {
            return Task.FromResult<EfbSnapshot?>(null);
        }

        double effLat = latitude ?? 40.6399;
        double effLon = longitude ?? -73.7787;

        return Task.FromResult<EfbSnapshot?>(new EfbSnapshot
        {
            SnapshotId = Guid.NewGuid().ToString("N"),
            SequenceNumber = 1,
            TimestampUtc = DateTime.UtcNow,
            IsAircraftFollower = !isBriefing,
            HasPositionFix = true,
            StationId = station ?? "KJFK",
            RawMetar = "METAR KJFK 211200Z 18012KT 10SM CLR 22/15 A2997",
            ObservationTime = DateTime.UtcNow,
            FlightCategory = "VFR",
            TemperatureCelsius = 22.5,
            DewpointCelsius = 15.0,
            AltimeterHpa = 1015.0,
            VisibilityMeters = 16093.44,
            WindDirectionDegrees = 180,
            WindSpeedKnots = 12,
            Latitude = effLat,
            Longitude = effLon,
            CeilingFeet = 30000,
            FreezingLevelFeet = 14000,
            HumidityPercent = 60,
            WindsAloft = new List<WindLayer>
            {
                new() { AltitudeFeet = 3000, DirectionDegrees = 190, SpeedKnots = 15, TemperatureCelsius = 16 },
                new() { AltitudeFeet = 6000, DirectionDegrees = 200, SpeedKnots = 22, TemperatureCelsius = 10 }
            },
            Hazards = new List<WeatherHazard>
            {
                new() { Type = HazardType.TurbulenceSigmet, Description = "Moderate clear air turbulence", Severity = 0.5 }
            },
            RadarTimestamp = DateTime.UtcNow,
            RadarTileUrl = "https://tilecache.rainviewer.com/v2/radar/1690000000/256/2/1/1/2/1_1.png",
            SourceModelName = "HRRR CONUS 3 km",
            Atis = new VatsimAtisInfo
            {
                IcaoId = station ?? "KJFK",
                AtisLetter = "B",
                AltimeterHpa = 1015.0,
                AltimeterInHg = 29.97,
                WindDirection = 180,
                WindSpeedKt = 12,
                RunwayInUse = "31L",
                RawText = $"{station ?? "KJFK"} ATIS INFO BRAVO 1200Z 18012KT QNH 1015 RWY 31L"
            }
        });
    }

    public Task<VatsimAtisInfo?> GetAtisAsync(string? station = null)
    {
        var target = station ?? "KJFK";
        return Task.FromResult<VatsimAtisInfo?>(new VatsimAtisInfo
        {
            IcaoId = target,
            AtisLetter = "B",
            AltimeterHpa = 1015.0,
            AltimeterInHg = 29.97,
            WindDirection = 180,
            WindSpeedKt = 12,
            RunwayInUse = "31L",
            RawText = $"{target} ATIS INFO BRAVO 1200Z 18012KT QNH 1015 RWY 31L"
        });
    }

    public bool IsHistoricalMode { get; set; }
    public DateTime? HistoricalTargetUtc { get; set; }

    public Task SetHistoricalModeAsync(bool enabled, DateTime? targetUtc = null)
    {
        IsHistoricalMode = enabled;
        HistoricalTargetUtc = enabled ? (targetUtc ?? DateTime.UtcNow.Date.AddDays(-7).AddHours(12)) : null;
        return Task.CompletedTask;
    }

    public Task<WeatherState?> FetchHistoricalWeatherAsync(double latitude, double longitude, DateTime targetUtc, string? stationId = null)
    {
        return Task.FromResult<WeatherState?>(new WeatherState
        {
            StationId = stationId ?? "HIST",
            Latitude = latitude,
            Longitude = longitude,
            TemperatureCelsius = 16.0,
            AltimeterHpa = 1014.0,
            IsHistorical = true,
            HistoricalUtc = targetUtc,
            SourceModelName = "ERA5 Reanalysis (Historical)"
        });
    }

    public bool IsSandboxMode { get; set; }
    public SandboxWeatherScenario? CurrentSandboxScenario { get; set; }

    public Task SetSandboxModeAsync(bool enabled, SandboxWeatherScenario? scenario = null)
    {
        IsSandboxMode = enabled;
        CurrentSandboxScenario = enabled ? (scenario ?? SandboxWeatherScenario.CreateCrosswindLanding()) : null;
        return Task.CompletedTask;
    }

    public Task ApplySandboxScenarioAsync(SandboxWeatherScenario scenario)
    {
        IsSandboxMode = true;
        CurrentSandboxScenario = scenario;
        return Task.CompletedTask;
    }

    public Task ApplySandboxPresetAsync(string presetId)
    {
        IsSandboxMode = true;
        CurrentSandboxScenario = presetId.ToLowerInvariant() switch
        {
            "cat3_fog" or "fog" => SandboxWeatherScenario.CreateCat3Fog(),
            "crosswind" => SandboxWeatherScenario.CreateCrosswindLanding(),
            "supercell" or "thunderstorm" => SandboxWeatherScenario.CreateSupercellThunderstorm(),
            "mountain_wave" or "cat" => SandboxWeatherScenario.CreateMountainWaveCat(),
            "severe_icing" or "icing" => SandboxWeatherScenario.CreateSevereIcing(),
            "clear_calm" or "clear" => SandboxWeatherScenario.CreateClearAndCalm(),
            _ => SandboxWeatherScenario.CreateCrosswindLanding()
        };
        return Task.CompletedTask;
    }

    public List<AircraftTraffic> MockTraffic { get; set; } = new();
    public IReadOnlyList<AircraftTraffic> GetNearbyTraffic() => MockTraffic;
    public void SetTrafficSnapshot(IReadOnlyList<AircraftTraffic> traffic) => MockTraffic = traffic?.ToList() ?? new();
    public int TrafficCount => MockTraffic.Count;
    public bool HasWakeEncounter => MockTraffic.Any(t => t.IsInWakeZone);

    public DispatchBriefing? MockBriefing { get; set; }
    public string? MockBriefingHtml { get; set; } = "<!DOCTYPE html><html><body><h1>SkyWeave Dispatch Briefing</h1></body></html>";
    public Task<DispatchBriefing?> GenerateDispatchBriefingAsync() => Task.FromResult(MockBriefing);
    public Task<string?> GenerateDispatchBriefingHtmlAsync(bool darkMode = false) => Task.FromResult(MockBriefingHtml);

    public List<PluginInfo> MockPlugins { get; set; } = new();
    public IReadOnlyList<PluginInfo> GetInstalledPlugins() => MockPlugins;
    public bool SetPluginEnabled(string pluginId, bool enabled)
    {
        var match = MockPlugins.FirstOrDefault(p => p.PluginId == pluginId);
        if (match == null) return false;
        match.IsEnabled = enabled;
        match.Status = enabled ? "Loaded" : "Disabled";
        return true;
    }

    public RunwayWindReport? MockRunwayReport { get; set; }
    public Task<RunwayWindReport?> GetRunwayReportAsync(string? station = null)
    {
        if (MockRunwayReport != null) return Task.FromResult<RunwayWindReport?>(MockRunwayReport);
        var st = !string.IsNullOrWhiteSpace(station) ? station : "KJFK";
        var rpt = SkyWeave.Core.Services.RunwayWindCalculator.AnalyzeStationRunways(st, 180, 12, 18);
        return Task.FromResult<RunwayWindReport?>(rpt);
    }

    public SimBriefPlan? ActiveFlightPlan { get; set; }
    public SkyWeave.Core.Services.RouteWeatherRefreshSummary? MockRouteSummary { get; set; }
    public bool RouteAutoRefresh { get; set; } = true;
    public int RouteRefreshMinutes { get; set; } = 20;
    public DateTime? LastRouteRefresh { get; set; }
    public DateTime? NextRouteRefresh { get; set; }

    public SimBriefPlan? GetFlightPlan() => ActiveFlightPlan;
    public void SetFlightPlan(SimBriefPlan? plan) => ActiveFlightPlan = plan;
    public bool GetRouteAutoRefreshEnabled() => RouteAutoRefresh;
    public int GetRouteRefreshIntervalMinutes() => RouteRefreshMinutes;
    public void SetRouteAutoRefreshConfig(bool enabled, int intervalMinutes)
    {
        RouteAutoRefresh = enabled;
        RouteRefreshMinutes = Math.Clamp(intervalMinutes, 5, 120);
    }
    public SkyWeave.Core.Services.RouteWeatherRefreshSummary? GetRouteWeatherSummary() => MockRouteSummary;
    public DateTime? GetLastRouteRefreshUtc() => LastRouteRefresh;
    public DateTime? GetNextRouteRefreshUtc() => NextRouteRefresh;
    public void ClearFlightPlan()
    {
        ActiveFlightPlan = null;
        MockRouteSummary = null;
        LastRouteRefresh = null;
        NextRouteRefresh = null;
    }

    public async Task<(bool Success, SimBriefPlan? Plan, SkyWeave.Core.Services.RouteWeatherRefreshSummary? Summary, string? Error)> SetManualFlightPlanAsync(
        SkyWeave.Core.Services.ManualFlightPlanRequest request,
        CancellationToken ct = default)
    {
        var svc = new SkyWeave.Core.Services.ManualFlightPlanService(new SkyWeave.Core.Services.StationFinder());
        var (ok, plan, err) = await svc.BuildManualPlanAsync(request, ct);
        if (!ok || plan == null) return (false, null, null, err);
        ActiveFlightPlan = plan;
        var summary = await RefreshRouteWeatherAsync(ct);
        return (true, plan, summary, null);
    }

    public Task<SkyWeave.Core.Services.RouteWeatherRefreshSummary?> RefreshRouteWeatherAsync(CancellationToken ct = default)
    {
        if (ActiveFlightPlan == null) return Task.FromResult<SkyWeave.Core.Services.RouteWeatherRefreshSummary?>(null);
        var now = DateTime.UtcNow;
        LastRouteRefresh = now;
        NextRouteRefresh = RouteAutoRefresh ? now.AddMinutes(RouteRefreshMinutes) : null;
        MockRouteSummary = new SkyWeave.Core.Services.RouteWeatherRefreshSummary(
            ActiveFlightPlan.Origin,
            ActiveFlightPlan.Destination,
            ActiveFlightPlan.Waypoints.Count,
            3,
            -8.5,
            $"{ActiveFlightPlan.Origin}: VFR 140/10KT",
            $"{ActiveFlightPlan.Destination}: VFR 350/12KT",
            now,
            NextRouteRefresh,
            1,
            Array.Empty<SkyWeave.Core.Services.RouteWaypointWeatherUpdate>());
        return Task.FromResult<SkyWeave.Core.Services.RouteWeatherRefreshSummary?>(MockRouteSummary);
    }
}
