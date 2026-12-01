using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using SkyWeave.Core;
using SkyWeave.Core.Builders;
using SkyWeave.Core.Decoders;
using SkyWeave.Core.Fetchers;
using SkyWeave.Core.Models;
using SkyWeave.Core.Plugins;
using SkyWeave.Core.Services;

namespace SkyWeave.Api;

public class ApiStatus
{
    [JsonPropertyName("isRunning")]
    public bool IsRunning { get; set; } = true;

    [JsonPropertyName("version")]
    public string Version { get; set; } = SkyWeave.Core.SkyWeaveVersion.Current;

    [JsonPropertyName("simConnected")]
    public bool SimConnected { get; set; }

    [JsonPropertyName("isInjecting")]
    public bool IsInjecting { get; set; }

    [JsonPropertyName("currentStation")]
    public string CurrentStation { get; set; } = string.Empty;

    [JsonPropertyName("hasPositionFix")]
    public bool HasPositionFix { get; set; }

    [JsonPropertyName("sequenceNumber")]
    public long SequenceNumber { get; set; }

    [JsonPropertyName("isOnlineNetworkActive")]
    public bool IsOnlineNetworkActive { get; set; }

    [JsonPropertyName("onlineNetworkName")]
    public string? OnlineNetworkName { get; set; }

    [JsonPropertyName("isHistoricalMode")]
    public bool IsHistoricalMode { get; set; }

    [JsonPropertyName("historicalTargetUtc")]
    public DateTime? HistoricalTargetUtc { get; set; }

    [JsonPropertyName("isSandboxMode")]
    public bool IsSandboxMode { get; set; }

    [JsonPropertyName("sandboxScenarioName")]
    public string? SandboxScenarioName { get; set; }

    [JsonPropertyName("isOfflineMode")]
    public bool IsOfflineMode { get; set; }

    [JsonPropertyName("activeOfflinePackageName")]
    public string? ActiveOfflinePackageName { get; set; }

    [JsonPropertyName("trafficCount")]
    public int TrafficCount { get; set; }

    [JsonPropertyName("hasWakeEncounter")]
    public bool HasWakeEncounter { get; set; }

    [JsonPropertyName("structuralIcePercent")]
    public double? StructuralIcePercent { get; set; }

    [JsonPropertyName("operationMode")]
    public string OperationMode { get; set; } = "LivePreset";
}

public class AircraftWeatherSnapshot
{
    [JsonPropertyName("snapshotId")]
    public string SnapshotId { get; set; } = Guid.NewGuid().ToString("N");

    [JsonPropertyName("sequenceNumber")]
    public long SequenceNumber { get; set; }

    [JsonPropertyName("timestampUtc")]
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("simConnected")]
    public bool SimConnected { get; set; }

    [JsonPropertyName("isInjecting")]
    public bool IsInjecting { get; set; }

    [JsonPropertyName("hasPositionFix")]
    public bool HasPositionFix { get; set; }

    [JsonPropertyName("latitude")]
    public double? Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double? Longitude { get; set; }

    [JsonPropertyName("altitudeFeet")]
    public double? AltitudeFeet { get; set; }

    [JsonPropertyName("stationId")]
    public string StationId { get; set; } = string.Empty;

    [JsonPropertyName("state")]
    public WeatherState? State { get; set; }

    [JsonPropertyName("radarTimestamp")]
    public DateTime? RadarTimestamp { get; set; }

    [JsonPropertyName("radarTileUrl")]
    public string? RadarTileUrl { get; set; }

    [JsonPropertyName("isOnlineNetworkActive")]
    public bool IsOnlineNetworkActive { get; set; }

    [JsonPropertyName("onlineNetworkName")]
    public string? OnlineNetworkName { get; set; }

    [JsonPropertyName("atis")]
    public VatsimAtisInfo? Atis { get; set; }

    [JsonPropertyName("isHistoricalMode")]
    public bool IsHistoricalMode { get; set; }

    [JsonPropertyName("historicalTargetUtc")]
    public DateTime? HistoricalTargetUtc { get; set; }

    [JsonPropertyName("isSandboxMode")]
    public bool IsSandboxMode { get; set; }

    [JsonPropertyName("sandboxScenarioName")]
    public string? SandboxScenarioName { get; set; }

    [JsonPropertyName("isOfflineMode")]
    public bool IsOfflineMode { get; set; }

    [JsonPropertyName("activeOfflinePackageName")]
    public string? ActiveOfflinePackageName { get; set; }

    [JsonPropertyName("structuralIcePercent")]
    public double? StructuralIcePercent { get; set; }

    [JsonPropertyName("operationMode")]
    public string OperationMode { get; set; } = "LivePreset";
}

public class EfbSnapshot
{
    [JsonPropertyName("snapshotId")]
    public string SnapshotId { get; set; } = string.Empty;

    [JsonPropertyName("sequenceNumber")]
    public long SequenceNumber { get; set; }

    [JsonPropertyName("timestampUtc")]
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("isAircraftFollower")]
    public bool IsAircraftFollower { get; set; } = true;

    [JsonPropertyName("hasPositionFix")]
    public bool HasPositionFix { get; set; }

    [JsonPropertyName("stationId")]
    public string StationId { get; set; } = string.Empty;

    [JsonPropertyName("rawMetar")]
    public string RawMetar { get; set; } = string.Empty;

    [JsonPropertyName("observationTime")]
    public DateTime ObservationTime { get; set; }

    [JsonPropertyName("flightCategory")]
    public string FlightCategory { get; set; } = "VFR";

    [JsonPropertyName("temperatureCelsius")]
    public double TemperatureCelsius { get; set; }

    [JsonPropertyName("dewpointCelsius")]
    public double DewpointCelsius { get; set; }

    [JsonPropertyName("altimeterHpa")]
    public double AltimeterHpa { get; set; }

    [JsonPropertyName("visibilityMeters")]
    public double VisibilityMeters { get; set; }

    [JsonPropertyName("windDirectionDegrees")]
    public double WindDirectionDegrees { get; set; }

    [JsonPropertyName("windSpeedKnots")]
    public double WindSpeedKnots { get; set; }

    [JsonPropertyName("windGustKnots")]
    public double? WindGustKnots { get; set; }

    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }

    [JsonPropertyName("ceilingFeet")]
    public double CeilingFeet { get; set; }

    [JsonPropertyName("freezingLevelFeet")]
    public double FreezingLevelFeet { get; set; }

    [JsonPropertyName("humidityPercent")]
    public double HumidityPercent { get; set; }

    [JsonPropertyName("cloudLayers")]
    public List<CloudLayer> CloudLayers { get; set; } = new();

    [JsonPropertyName("windsAloft")]
    public List<WindLayer> WindsAloft { get; set; } = new();

    [JsonPropertyName("hazards")]
    public List<WeatherHazard> Hazards { get; set; } = new();

    [JsonPropertyName("stormCells")]
    public List<StormCell> StormCells { get; set; } = new();

    [JsonPropertyName("radarTimestamp")]
    public DateTime? RadarTimestamp { get; set; }

    [JsonPropertyName("radarTileUrl")]
    public string? RadarTileUrl { get; set; }

    [JsonPropertyName("sourceModelName")]
    public string SourceModelName { get; set; } = "HRRR";

    [JsonPropertyName("taf")]
    public TafData? Taf { get; set; }

    [JsonPropertyName("isOnlineNetworkActive")]
    public bool IsOnlineNetworkActive { get; set; }

    [JsonPropertyName("onlineNetworkName")]
    public string? OnlineNetworkName { get; set; }

    [JsonPropertyName("atis")]
    public VatsimAtisInfo? Atis { get; set; }

    [JsonPropertyName("isHistoricalMode")]
    public bool IsHistoricalMode { get; set; }

    [JsonPropertyName("historicalTargetUtc")]
    public DateTime? HistoricalTargetUtc { get; set; }

    [JsonPropertyName("isSandboxMode")]
    public bool IsSandboxMode { get; set; }

    [JsonPropertyName("sandboxScenarioName")]
    public string? SandboxScenarioName { get; set; }

    [JsonPropertyName("isOfflineMode")]
    public bool IsOfflineMode { get; set; }

    [JsonPropertyName("activeOfflinePackageName")]
    public string? ActiveOfflinePackageName { get; set; }

    [JsonPropertyName("trafficCount")]
    public int TrafficCount { get; set; }

    [JsonPropertyName("hasWakeEncounter")]
    public bool HasWakeEncounter { get; set; }

    [JsonPropertyName("structuralIcePercent")]
    public double? StructuralIcePercent { get; set; }

    [JsonPropertyName("interpolatedStationIds")]
    public List<string> InterpolatedStationIds { get; set; } = new();

    [JsonPropertyName("spatialBlendSummary")]
    public string SpatialBlendSummary { get; set; } = string.Empty;

    [JsonPropertyName("runwayReport")]
    public RunwayWindReport? RunwayReport { get; set; }

    [JsonPropertyName("operationMode")]
    public string OperationMode { get; set; } = "LivePreset";

    [JsonPropertyName("destinationWeatherSummary")]
    public string? DestinationWeatherSummary { get; set; }

    [JsonPropertyName("activeCycloneCount")]
    public int ActiveCycloneCount { get; set; }
}

public interface IWeatherDataProvider
{
    Task<ApiStatus> GetStatusAsync();
    Task<AircraftWeatherSnapshot?> GetAircraftSnapshotAsync();
    Task<WeatherState?> GetCurrentAircraftStateAsync();
    Task<WeatherState?> GetStateAsync(double? latitude = null, double? longitude = null, string? station = null);
    Task<MetarData?> GetMetarAsync(double? latitude = null, double? longitude = null, string? station = null);
    Task<List<WeatherHazard>?> GetHazardsAsync(double? latitude = null, double? longitude = null, string? station = null);
    Task<EfbSnapshot?> GetEfbSnapshotAsync(double? latitude = null, double? longitude = null, string? station = null);
    Task<VatsimAtisInfo?> GetAtisAsync(string? station = null);

    bool IsHistoricalMode => false;
    DateTime? HistoricalTargetUtc => null;
    Task SetHistoricalModeAsync(bool enabled, DateTime? targetUtc = null) => Task.CompletedTask;
    Task<WeatherState?> FetchHistoricalWeatherAsync(double latitude, double longitude, DateTime targetUtc, string? stationId = null) => Task.FromResult<WeatherState?>(null);

    bool IsSandboxMode => false;
    SandboxWeatherScenario? CurrentSandboxScenario => null;
    Task SetSandboxModeAsync(bool enabled, SandboxWeatherScenario? scenario = null) => Task.CompletedTask;
    Task ApplySandboxScenarioAsync(SandboxWeatherScenario scenario) => Task.CompletedTask;
    Task ApplySandboxPresetAsync(string presetId) => Task.CompletedTask;

    bool IsOfflineMode => false;
    string? ActiveOfflinePackageId => null;
    string? ActiveOfflinePackageName => null;
    Task<IReadOnlyList<OfflinePackageSummary>> GetOfflinePackagesAsync() => Task.FromResult<IReadOnlyList<OfflinePackageSummary>>(Array.Empty<OfflinePackageSummary>());
    Task<OfflineWeatherPackage?> GetActiveOfflinePackageAsync() => Task.FromResult<OfflineWeatherPackage?>(null);
    Task<bool> SetOfflineModeAsync(bool enabled, string? packageId = null) => Task.FromResult(false);
    Task<OfflineWeatherPackage?> CreateOfflinePackageAsync(OfflinePackageCreateRequest request, CancellationToken ct = default) => Task.FromResult<OfflineWeatherPackage?>(null);
    Task<bool> DeleteOfflinePackageAsync(string packageId) => Task.FromResult(false);

    bool IsWeatherFrozen => false;
    void SetWeatherFrozen(bool frozen) { }
    SkyAnchorState? GetAnchorState() => null;
    SimBriefPlan? GetFlightPlan() => null;
    void SetFlightPlan(SimBriefPlan? plan) { }
    Task<(bool Success, SimBriefPlan? Plan, RouteWeatherRefreshSummary? Summary, string? Error)> SetManualFlightPlanAsync(ManualFlightPlanRequest request, CancellationToken ct = default)
        => Task.FromResult<(bool, SimBriefPlan?, RouteWeatherRefreshSummary?, string?)>((false, null, null, "Not implemented"));
    Task<RouteWeatherRefreshSummary?> RefreshRouteWeatherAsync(CancellationToken ct = default)
        => Task.FromResult<RouteWeatherRefreshSummary?>(null);
    void ClearFlightPlan() => SetFlightPlan(null);
    RouteWeatherRefreshSummary? GetRouteWeatherSummary() => null;
    bool GetRouteAutoRefreshEnabled() => true;
    int GetRouteRefreshIntervalMinutes() => 20;
    void SetRouteAutoRefreshConfig(bool enabled, int intervalMinutes) { }
    DateTime? GetLastRouteRefreshUtc() => null;
    DateTime? GetNextRouteRefreshUtc() => null;
    SoundingProfileData? GetSoundingData(double? aircraftAltFeet = null) => null;
    SynopticMapData? GetSynopticData(double rangeMiles = 100.0) => null;
    IReadOnlyList<AircraftTraffic> GetNearbyTraffic() => Array.Empty<AircraftTraffic>();
    void SetTrafficSnapshot(IReadOnlyList<AircraftTraffic> traffic) { }
    int TrafficCount => 0;
    bool HasWakeEncounter => false;
    double? StructuralIcePercent => null;
    void SetStructuralIcePercent(double? icePercent) { }

    Task<DispatchBriefing?> GenerateDispatchBriefingAsync() => Task.FromResult<DispatchBriefing?>(null);
    IReadOnlyList<SourceHealthEntry> GetSourceHealth() => Array.Empty<SourceHealthEntry>();
    AtmosphereModService? GetAtmosphereModService() => null;
    Task<string?> GenerateDispatchBriefingHtmlAsync(bool darkMode = false) => Task.FromResult<string?>(null);
    IReadOnlyList<PluginInfo> GetInstalledPlugins() => Array.Empty<PluginInfo>();
    bool SetPluginEnabled(string pluginId, bool enabled) => false;

    GsxGroundState? GetGsxState() => null;
    void SetGsxState(GsxGroundState? state) { }
    Task RequestGsxServiceAsync(string service) => Task.CompletedTask;

    PostFlightSummaryReport GetPostFlightSummary() => new PostFlightSummaryGenerator().GenerateReport();
    Task<RunwayWindReport?> GetRunwayReportAsync(string? station = null) => Task.FromResult<RunwayWindReport?>(null);

    SkyWeaveOperationMode OperationMode => SkyWeaveOperationMode.LivePreset;
    void SetOperationMode(SkyWeaveOperationMode mode) { }
    IReadOnlyList<TropicalCyclone> GetActiveCyclones() => Array.Empty<TropicalCyclone>();
    Task<IReadOnlyList<TropicalCyclone>> RefreshActiveCyclonesAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<TropicalCyclone>>(Array.Empty<TropicalCyclone>());
}

public class EngineWeatherDataProvider : IWeatherDataProvider
{
    private readonly WeatherEngine _engine;
    private readonly StationFinder _stationFinder;
    private readonly PostFlightSummaryGenerator _postFlightTracker = new();
    private readonly object _snapshotLock = new();
    private long _sequenceNumber;
    private AircraftWeatherSnapshot? _latestAircraftSnapshot;

    public bool SimConnected { get; set; }
    public bool IsInjecting { get; set; }
    public string CurrentStation { get; set; } = string.Empty;
    public bool IsOnlineNetworkActive { get; set; }
    public string? OnlineNetworkName { get; set; }

    public bool IsWeatherFrozen => _engine.IsFrozen;

    public void SetWeatherFrozen(bool frozen)
    {
        _engine.IsFrozen = frozen;
    }

    public bool IsHistoricalMode
    {
        get => _engine.IsHistoricalMode;
        set => _ = _engine.SetHistoricalModeAsync(value);
    }

    public DateTime? HistoricalTargetUtc
    {
        get => _engine.HistoricalTargetUtc;
        set { if (value.HasValue) _ = _engine.SetHistoricalTargetUtcAsync(value.Value); }
    }

    public Task SetHistoricalModeAsync(bool enabled, DateTime? targetUtc = null)
    {
        return _engine.SetHistoricalModeAsync(enabled, targetUtc);
    }

    public Task<WeatherState?> FetchHistoricalWeatherAsync(double latitude, double longitude, DateTime targetUtc, string? stationId = null)
    {
        return _engine.FetchHistoricalWeatherAsync(latitude, longitude, targetUtc, stationId);
    }

    public bool IsSandboxMode => _engine.IsSandboxMode;
    public SandboxWeatherScenario? CurrentSandboxScenario => _engine.CurrentSandboxScenario;
    public Task SetSandboxModeAsync(bool enabled, SandboxWeatherScenario? scenario = null) => _engine.SetSandboxModeAsync(enabled, scenario);
    public Task ApplySandboxScenarioAsync(SandboxWeatherScenario scenario) => _engine.ApplySandboxScenarioAsync(scenario);
    public Task ApplySandboxPresetAsync(string presetId) => _engine.ApplySandboxPresetAsync(presetId);

    public bool IsOfflineMode => _engine.IsOfflineMode;
    public string? ActiveOfflinePackageId => _engine.ActiveOfflinePackage?.Id;
    public string? ActiveOfflinePackageName => _engine.ActiveOfflinePackage?.Name;
    public Task<IReadOnlyList<OfflinePackageSummary>> GetOfflinePackagesAsync() => Task.FromResult(_engine.OfflineService.ListPackages());
    public Task<OfflineWeatherPackage?> GetActiveOfflinePackageAsync() => Task.FromResult(_engine.ActiveOfflinePackage);
    public Task<bool> SetOfflineModeAsync(bool enabled, string? packageId = null) => _engine.SetOfflineModeAsync(enabled, packageId);
    public async Task<OfflineWeatherPackage?> CreateOfflinePackageAsync(OfflinePackageCreateRequest request, CancellationToken ct = default) =>
        await _engine.OfflineService.CreatePackageAsync(request, ct);
    public Task<bool> DeleteOfflinePackageAsync(string packageId) => Task.FromResult(_engine.OfflineService.DeletePackage(packageId));

    public SkyAnchorState? GetAnchorState()
    {
        return _engine.CurrentAnchorState;
    }

    public SimBriefPlan? GetFlightPlan()
    {
        return _engine.AnchorManager.FlightPlan;
    }

    public void SetFlightPlan(SimBriefPlan? plan)
    {
        _engine.SetFlightPlan(plan);
    }

    public Task<(bool Success, SimBriefPlan? Plan, RouteWeatherRefreshSummary? Summary, string? Error)> SetManualFlightPlanAsync(
        ManualFlightPlanRequest request, CancellationToken ct = default)
        => _engine.SetManualFlightPlanAsync(request, ct);

    public Task<RouteWeatherRefreshSummary?> RefreshRouteWeatherAsync(CancellationToken ct = default)
        => _engine.RefreshActiveRouteWeatherAsync(ct);

    public void ClearFlightPlan() => _engine.ClearFlightPlan();
    public RouteWeatherRefreshSummary? GetRouteWeatherSummary() => _engine.LastRouteWeatherSummary;
    public bool GetRouteAutoRefreshEnabled() => _engine.RouteAutoRefreshEnabled;
    public int GetRouteRefreshIntervalMinutes() => (int)Math.Round(_engine.RouteRefreshInterval.TotalMinutes);
    public void SetRouteAutoRefreshConfig(bool enabled, int intervalMinutes)
    {
        _engine.SetRouteAutoRefreshEnabled(enabled);
        _engine.SetRouteRefreshIntervalMinutes(intervalMinutes);
    }
    public DateTime? GetLastRouteRefreshUtc() => _engine.LastRouteWeatherRefreshUtc;
    public DateTime? GetNextRouteRefreshUtc() => _engine.NextRouteWeatherRefreshUtc;

    private IReadOnlyList<AircraftTraffic> _trafficSnapshot = Array.Empty<AircraftTraffic>();

    public IReadOnlyList<AircraftTraffic> GetNearbyTraffic() => _trafficSnapshot;

    public void SetTrafficSnapshot(IReadOnlyList<AircraftTraffic> traffic)
    {
        _trafficSnapshot = traffic ?? Array.Empty<AircraftTraffic>();
    }

    public int TrafficCount => _trafficSnapshot.Count;

    public bool HasWakeEncounter =>
        _engine.CurrentState?.TurbulenceLayers.Any(l => l.Type == TurbulenceType.Wake) == true ||
        _trafficSnapshot.Any(t => t.IsInWakeZone);

    private double? _structuralIcePercent;

    public double? StructuralIcePercent =>
        _structuralIcePercent ?? _latestAircraftSnapshot?.State?.StructuralIcePercent ?? _engine.CurrentState?.StructuralIcePercent;

    public void SetStructuralIcePercent(double? icePercent)
    {
        lock (_snapshotLock)
        {
            _structuralIcePercent = icePercent.HasValue ? Math.Clamp(icePercent.Value, 0.0, 100.0) : null;
            if (_engine.CurrentState != null)
            {
                _engine.CurrentState.StructuralIcePercent = _structuralIcePercent;
            }
            if (_latestAircraftSnapshot != null)
            {
                _latestAircraftSnapshot.StructuralIcePercent = _structuralIcePercent;
                if (_latestAircraftSnapshot.State != null)
                {
                    _latestAircraftSnapshot.State.StructuralIcePercent = _structuralIcePercent;
                }
            }
        }
    }

    public SoundingProfileData? GetSoundingData(double? aircraftAltFeet = null)
    {
        var state = _engine.CurrentState;
        if (state == null) return null;
        var generator = new SoundingGenerator();
        return generator.Generate(state, aircraftAltFeet ?? _engine.AircraftAltitudeFeet);
    }

    public SynopticMapData? GetSynopticData(double rangeMiles = 100.0)
    {
        var state = _engine.CurrentState;
        if (state == null) return null;
        var generator = new SynopticMapGenerator();
        return generator.Generate(state, rangeMiles);
    }

    public IReadOnlyList<PluginInfo> GetInstalledPlugins() => _engine.PluginManager.GetInstalledPlugins();
    public bool SetPluginEnabled(string pluginId, bool enabled) => _engine.PluginManager.SetPluginEnabled(pluginId, enabled);

    public async Task<DispatchBriefing?> GenerateDispatchBriefingAsync()
    {
        var plan = GetFlightPlan();
        if (plan == null) return null;

        var depAirport = !string.IsNullOrWhiteSpace(plan.Origin) ? _stationFinder.FindStation(plan.Origin) : null;
        var destAirport = !string.IsNullOrWhiteSpace(plan.Destination) ? _stationFinder.FindStation(plan.Destination) : null;
        var altAirport = !string.IsNullOrWhiteSpace(plan.Alternate) ? _stationFinder.FindStation(plan.Alternate) : null;

        MetarData? depMetar = null, destMetar = null, altMetar = null;
        TafData? depTaf = null, destTaf = null, altTaf = null;

        try
        {
            if (!string.IsNullOrWhiteSpace(plan.Origin))
            {
                var depState = await _engine.FetchBriefingWeatherByStationAsync(plan.Origin);
                depMetar = depState.ToMetarData();
                depTaf = depState?.Taf;
            }
        }
        catch { }

        try
        {
            if (!string.IsNullOrWhiteSpace(plan.Destination))
            {
                var destState = await _engine.FetchBriefingWeatherByStationAsync(plan.Destination);
                destMetar = destState.ToMetarData();
                destTaf = destState?.Taf;
            }
        }
        catch { }

        try
        {
            if (!string.IsNullOrWhiteSpace(plan.Alternate))
            {
                var altState = await _engine.FetchBriefingWeatherByStationAsync(plan.Alternate);
                altMetar = altState.ToMetarData();
                altTaf = altState?.Taf;
            }
        }
        catch { }

        var analyzer = new RouteHazardAnalyzer();
        var hazardProfile = analyzer.AnalyzeRoute(
            plan,
            hazards: _engine.CurrentState?.Hazards,
            stormCells: _engine.CurrentState?.StormCells,
            turbulenceLayers: _engine.CurrentState?.TurbulenceLayers,
            icingLayers: _engine.CurrentState?.IcingLayers);

        var generator = new DispatchBriefingGenerator();
        return generator.BuildBriefing(
            plan,
            depMetar, depTaf,
            destMetar, destTaf,
            altMetar, altTaf,
            hazardProfile,
            depAirport, destAirport, altAirport);
    }

    public async Task<string?> GenerateDispatchBriefingHtmlAsync(bool darkMode = false)
    {
        var briefing = await GenerateDispatchBriefingAsync();
        if (briefing == null) return null;
        var generator = new DispatchBriefingGenerator();
        return generator.GenerateHtml(briefing, darkMode);
    }

    public EngineWeatherDataProvider(WeatherEngine engine, bool allowPositionOverride = false)
    {
        _engine = engine;
        _stationFinder = engine.StationFinder ?? new StationFinder();

        _engine.WeatherUpdated += OnWeatherUpdated;

        if (_engine.CurrentState != null)
        {
            UpdateSnapshot(_engine.CurrentState);
        }
    }

    private void OnWeatherUpdated(object? sender, WeatherState state)
    {
        UpdateSnapshot(state);
    }

    private void UpdateSnapshot(WeatherState state)
    {
        lock (_snapshotLock)
        {
            _sequenceNumber++;
            if (!string.IsNullOrWhiteSpace(state.StationId))
            {
                CurrentStation = state.StationId;
            }

            var radar = _engine.CurrentRadarFrame;
            if (!state.StructuralIcePercent.HasValue && _structuralIcePercent.HasValue)
            {
                state.StructuralIcePercent = _structuralIcePercent;
            }

            _latestAircraftSnapshot = new AircraftWeatherSnapshot
            {
                SnapshotId = Guid.NewGuid().ToString("N"),
                SequenceNumber = _sequenceNumber,
                TimestampUtc = DateTime.UtcNow,
                SimConnected = SimConnected,
                IsInjecting = IsInjecting || !_engine.PassiveMode,
                HasPositionFix = _engine.HasPositionFix,
                Latitude = state.Latitude,
                Longitude = state.Longitude,
                AltitudeFeet = _engine.AircraftAltitudeFeet,
                StationId = !string.IsNullOrWhiteSpace(state.StationId) ? state.StationId : CurrentStation,
                State = state,
                RadarTimestamp = radar?.Timestamp,
                RadarTileUrl = radar?.TileUrl,
                IsOnlineNetworkActive = IsOnlineNetworkActive,
                OnlineNetworkName = OnlineNetworkName,
                Atis = state.Atis,
                IsHistoricalMode = state.IsHistorical,
                HistoricalTargetUtc = state.HistoricalUtc,
                IsSandboxMode = state.IsSandbox,
                SandboxScenarioName = state.SandboxScenarioName,
                StructuralIcePercent = state.StructuralIcePercent ?? _structuralIcePercent,
                OperationMode = _engine.OperationMode.ToString()
            };

            _postFlightTracker.RecordSnapshot(state, HasWakeEncounter);
        }
    }

    public Task<ApiStatus> GetStatusAsync()
    {
        lock (_snapshotLock)
        {
            var station = _latestAircraftSnapshot?.StationId;
            if (string.IsNullOrWhiteSpace(station))
                station = CurrentStation;

            return Task.FromResult(new ApiStatus
            {
                IsRunning = _engine.IsRunning,
                Version = SkyWeave.Core.SkyWeaveVersion.Current,
                SimConnected = SimConnected,
                IsInjecting = IsInjecting || (_engine.IsRunning && !_engine.PassiveMode),
                CurrentStation = station ?? string.Empty,
                HasPositionFix = _engine.HasPositionFix,
                SequenceNumber = _sequenceNumber,
                IsOnlineNetworkActive = IsOnlineNetworkActive,
                OnlineNetworkName = OnlineNetworkName,
                IsHistoricalMode = _engine.IsHistoricalMode,
                HistoricalTargetUtc = _engine.HistoricalTargetUtc,
                IsSandboxMode = _engine.IsSandboxMode,
                SandboxScenarioName = _engine.CurrentSandboxScenario?.Name,
                IsOfflineMode = _engine.IsOfflineMode,
                ActiveOfflinePackageName = _engine.ActiveOfflinePackage?.Name,
                TrafficCount = TrafficCount,
                HasWakeEncounter = HasWakeEncounter,
                StructuralIcePercent = StructuralIcePercent,
                OperationMode = _engine.OperationMode.ToString()
            });
        }
    }

    public Task<AircraftWeatherSnapshot?> GetAircraftSnapshotAsync()
    {
        lock (_snapshotLock)
        {
            if (!_engine.HasPositionFix)
            {
                return Task.FromResult<AircraftWeatherSnapshot?>(null);
            }

            if (_latestAircraftSnapshot == null && _engine.CurrentState != null)
            {
                UpdateSnapshot(_engine.CurrentState);
            }

            if (_latestAircraftSnapshot != null)
            {
                _latestAircraftSnapshot.OperationMode = _engine.OperationMode.ToString();
                _latestAircraftSnapshot.IsInjecting = IsInjecting || (_engine.IsRunning && !_engine.PassiveMode);
            }

            return Task.FromResult(_latestAircraftSnapshot);
        }
    }

    public Task<WeatherState?> GetCurrentAircraftStateAsync()
    {
        lock (_snapshotLock)
        {
            if (!_engine.HasPositionFix)
            {
                return Task.FromResult<WeatherState?>(null);
            }

            return Task.FromResult(_latestAircraftSnapshot?.State ?? _engine.CurrentState);
        }
    }

    public async Task<WeatherState?> GetStateAsync(double? latitude = null, double? longitude = null, string? station = null)
    {
        if (TryResolveBriefingTarget(latitude, longitude, station, out var reqLat, out var reqLon, out var reqAlt, out var invalidStation))
        {
            return await _engine.FetchBriefingWeatherAsync(reqLat, reqLon, reqAlt);
        }

        if (invalidStation)
        {
            return null;
        }

        // Return active aircraft state (null if awaiting position)
        lock (_snapshotLock)
        {
            if (!_engine.HasPositionFix) return null;
            return _latestAircraftSnapshot?.State ?? _engine.CurrentState;
        }
    }

    public async Task<MetarData?> GetMetarAsync(double? latitude = null, double? longitude = null, string? station = null)
    {
        var state = await GetStateAsync(latitude, longitude, station);
        if (state == null) return null;

        return BuildMetarFromState(state);
    }

    public async Task<List<WeatherHazard>?> GetHazardsAsync(double? latitude = null, double? longitude = null, string? station = null)
    {
        var state = await GetStateAsync(latitude, longitude, station);
        return state?.Hazards;
    }

    public async Task<EfbSnapshot?> GetEfbSnapshotAsync(double? latitude = null, double? longitude = null, string? station = null)
    {
        if (TryResolveBriefingTarget(latitude, longitude, station, out var reqLat, out var reqLon, out var reqAlt, out var invalidStation))
        {
            var briefingState = await _engine.FetchBriefingWeatherAsync(reqLat, reqLon, reqAlt);
            if (briefingState == null) return null;

            var snap = BuildEfbSnapshot(
                briefingState,
                snapshotId: Guid.NewGuid().ToString("N"),
                sequenceNumber: 0,
                timestampUtc: DateTime.UtcNow,
                isAircraftFollower: false,
                hasPositionFix: true,
                radar: _engine.CurrentRadarFrame,
                isOnlineNetworkActive: IsOnlineNetworkActive,
                onlineNetworkName: OnlineNetworkName);
            snap.OperationMode = OperationMode.ToString();
            return snap;
        }

        if (invalidStation)
        {
            return null;
        }

        // Return active aircraft snapshot
        var aircraftSnapshot = await GetAircraftSnapshotAsync();
        if (aircraftSnapshot?.State == null)
        {
            return null;
        }

        if (aircraftSnapshot.State.StructuralIcePercent == null && StructuralIcePercent.HasValue)
        {
            aircraftSnapshot.State.StructuralIcePercent = StructuralIcePercent;
        }

        var activeSnap = BuildEfbSnapshot(
            aircraftSnapshot.State,
            snapshotId: aircraftSnapshot.SnapshotId,
            sequenceNumber: aircraftSnapshot.SequenceNumber,
            timestampUtc: aircraftSnapshot.TimestampUtc,
            isAircraftFollower: true,
            hasPositionFix: aircraftSnapshot.HasPositionFix,
            radar: _engine.CurrentRadarFrame,
            isOnlineNetworkActive: IsOnlineNetworkActive,
            onlineNetworkName: OnlineNetworkName,
            trafficCount: TrafficCount,
            hasWakeEncounter: HasWakeEncounter);
        activeSnap.OperationMode = OperationMode.ToString();
        return activeSnap;
    }

    public async Task<VatsimAtisInfo?> GetAtisAsync(string? station = null)
    {
        var targetStation = !string.IsNullOrWhiteSpace(station)
            ? station.Trim().ToUpperInvariant()
            : (!string.IsNullOrWhiteSpace(CurrentStation) ? CurrentStation : _latestAircraftSnapshot?.StationId);

        if (string.IsNullOrWhiteSpace(targetStation))
            return null;

        return await _engine.GetVatsimAtisAsync(targetStation);
    }

    private bool TryResolveBriefingTarget(
        double? latitude, double? longitude, string? station,
        out double reqLat, out double reqLon, out double reqAlt,
        out bool briefingRequestedButInvalid)
    {
        reqLat = 0;
        reqLon = 0;
        reqAlt = 0;
        briefingRequestedButInvalid = false;

        if (latitude.HasValue && longitude.HasValue)
        {
            reqLat = latitude.Value;
            reqLon = longitude.Value;
            if (!string.IsNullOrWhiteSpace(station))
            {
                var airport = _stationFinder.AllAirports.FirstOrDefault(a =>
                    string.Equals(a.IcaoId, station.Trim(), StringComparison.OrdinalIgnoreCase));
                if (airport != null)
                {
                    reqAlt = airport.ElevationFeet;
                }
            }
            return true;
        }

        if (!string.IsNullOrWhiteSpace(station))
        {
            var airport = _stationFinder.AllAirports.FirstOrDefault(a =>
                string.Equals(a.IcaoId, station.Trim(), StringComparison.OrdinalIgnoreCase));
            if (airport != null)
            {
                reqLat = airport.Latitude;
                reqLon = airport.Longitude;
                reqAlt = airport.ElevationFeet;
                return true;
            }

            briefingRequestedButInvalid = true;
            return false;
        }

        return false;
    }

    public static MetarData BuildMetarFromState(WeatherState state)
    {
        return new MetarData
        {
            StationId = state.StationId,
            ObservationTime = state.ObservationTime,
            TemperatureCelsius = state.TemperatureCelsius,
            DewpointCelsius = state.DewpointCelsius,
            WindDirectionDegrees = state.WindDirectionDegrees,
            WindSpeedKnots = state.WindSpeedKnots,
            WindGustKnots = state.WindGustKnots,
            VisibilityMeters = state.VisibilityMeters,
            AltimeterHpa = state.AltimeterHpa,
            FlightCategory = state.FlightCategory,
            RawText = state.RawMetar ?? string.Empty,
            Clouds = state.CloudLayers?.Select(c => new MetarCloud
            {
                Coverage = c.Type.ToString(),
                BaseFeet = (int)(c.BaseFeetAgl > 0 ? c.BaseFeetAgl : c.BaseMeters / WeatherUnits.FeetToMeters),
                Type = c.Type.ToString()
            }).ToList() ?? new List<MetarCloud>()
        };
    }

    public static EfbSnapshot BuildEfbSnapshot(
        WeatherState state,
        string snapshotId,
        long sequenceNumber,
        DateTime timestampUtc,
        bool isAircraftFollower,
        bool hasPositionFix,
        RadarFrame? radar,
        bool isOnlineNetworkActive = false,
        string? onlineNetworkName = null,
        int trafficCount = 0,
        bool hasWakeEncounter = false)
    {
        var rawMetar = !string.IsNullOrWhiteSpace(state.RawMetar)
            ? state.RawMetar
            : $"{state.StationId} {state.ObservationTime:ddHHmm}Z {state.WindDirectionDegrees:000}{state.WindSpeedKnots:00}KT {state.VisibilityMeters / 1609.344:0}SM {state.FlightCategory} {state.TemperatureCelsius:0}/{state.DewpointCelsius:0} A{(state.AltimeterHpa * 0.02952998751 * 100):0000}";

        return new EfbSnapshot
        {
            SnapshotId = snapshotId,
            SequenceNumber = sequenceNumber,
            TimestampUtc = timestampUtc,
            IsAircraftFollower = isAircraftFollower,
            HasPositionFix = hasPositionFix,
            StationId = state.StationId,
            RawMetar = rawMetar,
            ObservationTime = state.ObservationTime != default ? state.ObservationTime : DateTime.UtcNow,
            FlightCategory = !string.IsNullOrWhiteSpace(state.FlightCategory) ? state.FlightCategory : "VFR",
            TemperatureCelsius = state.TemperatureCelsius,
            DewpointCelsius = state.DewpointCelsius,
            AltimeterHpa = state.AltimeterHpa > 0 ? state.AltimeterHpa : 1013.25,
            VisibilityMeters = state.VisibilityMeters,
            WindDirectionDegrees = state.WindDirectionDegrees,
            WindSpeedKnots = state.WindSpeedKnots,
            WindGustKnots = state.WindGustKnots,
            Latitude = state.Latitude,
            Longitude = state.Longitude,
            CeilingFeet = state.CeilingFeet,
            FreezingLevelFeet = state.FreezingLevelFeet,
            HumidityPercent = state.HumidityPercent,
            CloudLayers = state.CloudLayers ?? new(),
            WindsAloft = state.WindsAloft ?? new(),
            Hazards = state.Hazards ?? new(),
            StormCells = state.StormCells ?? new(),
            RadarTimestamp = radar?.Timestamp,
            RadarTileUrl = radar?.TileUrl,
            SourceModelName = state.SourceModelName ?? "HRRR",
            Taf = state.Taf,
            Atis = state.Atis,
            IsOnlineNetworkActive = isOnlineNetworkActive,
            OnlineNetworkName = onlineNetworkName,
            IsHistoricalMode = state.IsHistorical,
            HistoricalTargetUtc = state.HistoricalUtc,
            IsSandboxMode = state.IsSandbox,
            SandboxScenarioName = state.SandboxScenarioName,
            TrafficCount = trafficCount > 0 ? trafficCount : (state.TurbulenceLayers?.Any(l => l.Type == TurbulenceType.Wake) == true ? 1 : 0),
            HasWakeEncounter = hasWakeEncounter || state.TurbulenceLayers?.Any(l => l.Type == TurbulenceType.Wake) == true,
            StructuralIcePercent = state.StructuralIcePercent,
            InterpolatedStationIds = state.InterpolatedStationIds ?? new(),
            SpatialBlendSummary = state.SpatialBlendSummary ?? string.Empty,
            RunwayReport = state.RunwayReport,
            DestinationWeatherSummary = state.DestinationWeatherSummary,
            ActiveCycloneCount = state.ActiveCyclones?.Count ?? 0
        };
    }

    public PostFlightSummaryReport GetPostFlightSummary() =>
        _postFlightTracker.GenerateReport(_latestAircraftSnapshot?.State ?? _engine.CurrentState);

    private GsxGroundState? _gsxState;
    private Func<string, Task>? _gsxServiceHandler;

    public void RegisterGsxServiceHandler(Func<string, Task> handler)
    {
        _gsxServiceHandler = handler;
    }

    public GsxGroundState? GetGsxState() => _gsxState;

    public void SetGsxState(GsxGroundState? state)
    {
        _gsxState = state;
    }

    public async Task RequestGsxServiceAsync(string service)
    {
        if (_gsxServiceHandler != null)
        {
            await _gsxServiceHandler.Invoke(service);
        }
    }

    public async Task<RunwayWindReport?> GetRunwayReportAsync(string? station = null)
    {
        if (string.IsNullOrWhiteSpace(station))
        {
            var currentState = _latestAircraftSnapshot?.State ?? _engine.CurrentState;
            if (currentState?.RunwayReport != null)
                return currentState.RunwayReport;

            if (currentState != null && !string.IsNullOrWhiteSpace(currentState.StationId))
            {
                return RunwayWindCalculator.AnalyzeStationRunways(
                    currentState.StationId,
                    currentState.WindDirectionDegrees,
                    currentState.WindSpeedKnots,
                    currentState.WindGustKnots,
                    plannedRunway: currentState.Atis?.RunwayInUse);
            }

            return null;
        }

        var normalizedStation = station.Trim().ToUpperInvariant();
        try
        {
            var weatherState = await _engine.FetchBriefingWeatherByStationAsync(normalizedStation);
            if (weatherState != null)
            {
                var atis = await GetAtisAsync(normalizedStation);
                return RunwayWindCalculator.AnalyzeStationRunways(
                    normalizedStation,
                    weatherState.WindDirectionDegrees,
                    weatherState.WindSpeedKnots,
                    weatherState.WindGustKnots,
                    plannedRunway: atis?.RunwayInUse);
            }
        }
        catch
        {
            // Fallback gracefully (NFR-R4)
        }

        return null;
    }

    public IReadOnlyList<SourceHealthEntry> GetSourceHealth() => _engine.SourceHealth.GetSnapshot();

    public AtmosphereModService? GetAtmosphereModService() => _engine.AtmosphereMod;

    public SkyWeaveOperationMode OperationMode => _engine.OperationMode;

    public void SetOperationMode(SkyWeaveOperationMode mode) => _engine.SetOperationMode(mode);

    public IReadOnlyList<TropicalCyclone> GetActiveCyclones() => _engine.ActiveCyclones;

    public Task<IReadOnlyList<TropicalCyclone>> RefreshActiveCyclonesAsync(CancellationToken ct = default)
        => _engine.RefreshActiveCyclonesAsync(ct);
}
