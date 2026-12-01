using SkyWeave.Core.Builders;
using SkyWeave.Core.Decoders;
using SkyWeave.Core.Fetchers;
using SkyWeave.Core.Injectors;
using SkyWeave.Core.Models;
using SkyWeave.Core.Plugins;

namespace SkyWeave.Core.Services;

public class WeatherEngine : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly WeatherPipeline _pipeline;
    private readonly AtmosphericModeler _modeler;
    private readonly SmoothingPipeline _smoothingPipeline;
    private readonly WprGenerator _wprGenerator;
    private readonly StationFinder _stationFinder;
    private readonly SkyAnchorManager _anchorManager;
    private readonly PluginManager _pluginManager;
    private readonly AtmosphereModService _atmosphereModService;
    private readonly IOfflineWeatherService _offlineService;
    private readonly ManualFlightPlanService _manualFlightPlanService;
    private readonly NhcCycloneFetcher _nhcCycloneFetcher;

    private CancellationTokenSource? _refreshCts;
    private CancellationTokenSource? _routeRefreshCts;
    private readonly SemaphoreSlim _routeRefreshLock = new(1, 1);
    private int _routeRefreshCount;
    private bool _isUpdating;
    private bool _isRunning;
    private bool _passiveMode;
    private SkyWeaveOperationMode _operationMode = SkyWeaveOperationMode.LivePreset;
    private DateTime _lastCycloneFetchUtc = DateTime.MinValue;
    private double _lastLatitude;
    private double _lastLongitude;
    private double _lastAltitudeFeet;
    private DateTime _lastModelTime;

    public event EventHandler<WeatherState>? WeatherUpdated;
    public event EventHandler<string>? WprGenerated;
    public event EventHandler<string>? ErrorOccurred;
    public event EventHandler<PassiveWeatherData>? PassiveDataReceived;
    public event EventHandler<SkyWeaveOperationMode>? OperationModeChanged;

    public string? LastError => _pipeline.LastError;
    public WeatherState? CurrentState => _smoothingPipeline.GetCurrentState();
    public bool IsRunning => _isRunning;
    public bool PassiveMode => _passiveMode;
    public SkyWeaveOperationMode OperationMode => _operationMode;
    public IReadOnlyList<TropicalCyclone> ActiveCyclones { get; private set; } = Array.Empty<TropicalCyclone>();
    public bool GenerateBoundaryFogLayer
    {
        get => _pipeline.GenerateBoundaryFogLayer;
        set => _pipeline.GenerateBoundaryFogLayer = value;
    }
    public bool HasPositionFix { get; private set; }
    public double AircraftLatitude => _lastLatitude;
    public double AircraftLongitude => _lastLongitude;
    public double AircraftAltitudeFeet => _lastAltitudeFeet;
    public StationFinder StationFinder => _stationFinder;
    public WeatherPipeline Pipeline => _pipeline;
    public SkyAnchorManager AnchorManager => _anchorManager;
    public SkyAnchorState CurrentAnchorState { get; private set; } = new();
    public PluginManager PluginManager => _pluginManager;
    public AtmosphereModService AtmosphereMod => _atmosphereModService;

    public bool IsFrozen
    {
        get => _anchorManager.IsManualFrozen;
        set
        {
            _anchorManager.IsManualFrozen = value;
            if (!value)
            {
                _ = UpdateWeatherAsync();
            }
        }
    }

    public void Freeze() => IsFrozen = true;
    public void Unfreeze() => IsFrozen = false;

    public void SetFlightPlan(SimBriefPlan? plan)
    {
        _anchorManager.SetFlightPlan(plan);
        if (plan == null)
        {
            StopRouteRefreshLoop();
            LastRouteWeatherRefreshUtc = null;
            NextRouteWeatherRefreshUtc = null;
            LastRouteWeatherSummary = null;
            _routeRefreshCount = 0;
        }
        else if (RouteAutoRefreshEnabled)
        {
            RestartRouteRefreshLoop();
        }
    }

    public void SetRoute(string? originIcao, string? destinationIcao) => _anchorManager.SetRoute(originIcao, destinationIcao);

    public ManualFlightPlanService ManualFlightPlan => _manualFlightPlanService;
    public bool RouteAutoRefreshEnabled { get; private set; } = true;
    public TimeSpan RouteRefreshInterval { get; private set; } = TimeSpan.FromMinutes(20);
    public DateTime? LastRouteWeatherRefreshUtc { get; private set; }
    public DateTime? NextRouteWeatherRefreshUtc { get; private set; }
    public RouteWeatherRefreshSummary? LastRouteWeatherSummary { get; private set; }
    public event EventHandler<RouteWeatherRefreshSummary>? RouteWeatherRefreshed;

    public void SetRouteRefreshIntervalMinutes(int minutes)
    {
        var clamped = Math.Clamp(minutes, 5, 120);
        RouteRefreshInterval = TimeSpan.FromMinutes(clamped);
        if (LastRouteWeatherRefreshUtc.HasValue)
        {
            NextRouteWeatherRefreshUtc = RouteAutoRefreshEnabled
                ? LastRouteWeatherRefreshUtc.Value + RouteRefreshInterval
                : null;
        }

        if (_anchorManager.FlightPlan != null && RouteAutoRefreshEnabled)
        {
            RestartRouteRefreshLoop();
        }
    }

    public void SetRouteAutoRefreshEnabled(bool enabled)
    {
        RouteAutoRefreshEnabled = enabled;
        if (!enabled)
        {
            StopRouteRefreshLoop();
            NextRouteWeatherRefreshUtc = null;
        }
        else if (_anchorManager.FlightPlan != null)
        {
            NextRouteWeatherRefreshUtc = (LastRouteWeatherRefreshUtc ?? DateTime.UtcNow) + RouteRefreshInterval;
            RestartRouteRefreshLoop();
        }
    }

    public async Task<(bool Success, SimBriefPlan? Plan, RouteWeatherRefreshSummary? Summary, string? Error)> SetManualFlightPlanAsync(
        ManualFlightPlanRequest request,
        CancellationToken ct = default)
    {
        var (ok, plan, error) = await _manualFlightPlanService.BuildManualPlanAsync(request, ct);
        if (!ok || plan == null)
            return (false, null, null, error);

        _routeRefreshCount = 0;
        SetFlightPlan(plan);
        var summary = await RefreshActiveRouteWeatherAsync(ct);
        return (true, plan, summary, null);
    }

    public async Task<RouteWeatherRefreshSummary?> RefreshActiveRouteWeatherAsync(CancellationToken ct = default)
    {
        var plan = _anchorManager.FlightPlan;
        if (plan == null)
            return null;

        await _routeRefreshLock.WaitAsync(ct);
        try
        {
            _routeRefreshCount++;
            var nextInterval = RouteAutoRefreshEnabled ? RouteRefreshInterval : (TimeSpan?)null;
            var summary = await _manualFlightPlanService.RefreshRouteWeatherAsync(plan, nextInterval, _routeRefreshCount, ct);
            LastRouteWeatherRefreshUtc = summary.RefreshedUtc;
            NextRouteWeatherRefreshUtc = summary.NextRefreshUtc;
            LastRouteWeatherSummary = summary;

            try
            {
                RouteWeatherRefreshed?.Invoke(this, summary);
            }
            catch
            {
                // UI subscriber errors must not break background route updates
            }

            if (_isRunning && HasPositionFix && !CurrentAnchorState.IsFrozen)
            {
                await UpdateWeatherAsync();
            }

            return summary;
        }
        finally
        {
            _routeRefreshLock.Release();
        }
    }

    public void ClearFlightPlan() => SetFlightPlan(null);

    private void RestartRouteRefreshLoop()
    {
        StopRouteRefreshLoop();
        _routeRefreshCts = new CancellationTokenSource();
        var token = _routeRefreshCts.Token;
        _ = RunRouteRefreshLoopAsync(token);
    }

    private void StopRouteRefreshLoop()
    {
        try
        {
            _routeRefreshCts?.Cancel();
            _routeRefreshCts?.Dispose();
        }
        catch { }
        _routeRefreshCts = null;
    }

    private async Task RunRouteRefreshLoopAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(RouteRefreshInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                if (_anchorManager.FlightPlan == null || !RouteAutoRefreshEnabled)
                    continue;

                try
                {
                    await RefreshActiveRouteWeatherAsync(token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    ErrorOccurred?.Invoke(this, $"Route weather auto-refresh error: {ex.Message}");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromMinutes(15);
    public List<LightningStrike> RecentStrikes { get; private set; } = new();
    public List<StormCell> DetectedStormCells { get; private set; } = new();
    private readonly SemaphoreSlim _updateLock = new(1, 1);
    private readonly object _trafficLock = new();
    private List<AircraftTraffic> _trafficSnapshot = new();
    public SourceHealthTracker SourceHealth { get; }
    public List<AircraftTraffic> TrafficSnapshot
    {
        get
        {
            lock (_trafficLock)
            {
                return new List<AircraftTraffic>(_trafficSnapshot);
            }
        }
        set
        {
            lock (_trafficLock)
            {
                _trafficSnapshot = value != null ? new List<AircraftTraffic>(value) : new List<AircraftTraffic>();
            }
        }
    }
    public RadarFrame? CurrentRadarFrame { get; private set; }

    public double TurbulenceIntensityScale
    {
        get => _pipeline.TurbulenceIntensityScale;
        set => _pipeline.TurbulenceIntensityScale = value;
    }
    public bool WakeTurbulenceEnabled
    {
        get => _pipeline.WakeTurbulenceEnabled;
        set => _pipeline.WakeTurbulenceEnabled = value;
    }
    public double WakeTurbulenceScale
    {
        get => _pipeline.WakeTurbulenceScale;
        set => _pipeline.WakeTurbulenceScale = value;
    }
    public double GustEnhancementScale
    {
        get => _pipeline.GustEnhancementScale;
        set => _pipeline.GustEnhancementScale = value;
    }
    public double ThunderstormIntensityScale
    {
        get => _pipeline.ThunderstormIntensityScale;
        set => _pipeline.ThunderstormIntensityScale = value;
    }
    public double PrecipitationScale
    {
        get => _pipeline.PrecipitationScale;
        set => _pipeline.PrecipitationScale = value;
    }
    public double AerosolScale
    {
        get => _pipeline.AerosolScale;
        set => _pipeline.AerosolScale = value;
    }
    public double SmoothingDurationMinutes
    {
        get => _smoothingPipeline.TransitionDuration.TotalMinutes;
        set => _smoothingPipeline.TransitionDuration = TimeSpan.FromMinutes(value);
    }
    public double SimulationRate
    {
        get => _smoothingPipeline.SimulationRate;
        set => _smoothingPipeline.SimulationRate = value;
    }

    private readonly VatsimAtisFetcher _vatsimAtisFetcher;
    public VatsimAtisFetcher VatsimAtisFetcher => _vatsimAtisFetcher;

    private readonly Era5HistoricalFetcher _era5HistoricalFetcher;
    public Era5HistoricalFetcher Era5Fetcher => _era5HistoricalFetcher;

    public bool IsHistoricalMode { get; private set; }
    public DateTime? HistoricalTargetUtc { get; private set; }

    public bool IsSandboxMode { get; private set; }
    public SandboxWeatherScenario? CurrentSandboxScenario { get; private set; }

    public IOfflineWeatherService OfflineService => _offlineService;
    public bool IsOfflineMode => _offlineService.IsOfflineMode;
    public OfflineWeatherPackage? ActiveOfflinePackage => _offlineService.ActivePackage;

    public async Task<bool> SetOfflineModeAsync(bool enabled, string? packageId = null)
    {
        if (enabled)
        {
            IsHistoricalMode = false;
            IsSandboxMode = false;

            if (!string.IsNullOrWhiteSpace(packageId))
            {
                var ok = await _offlineService.ActivatePackageAsync(packageId);
                if (!ok) return false;
            }
            else if (_offlineService.ActivePackage == null)
            {
                var list = _offlineService.ListPackages();
                if (list.Count > 0)
                {
                    await _offlineService.ActivatePackageAsync(list[0].Id);
                }
                else
                {
                    var defaultPkg = _offlineService.CreateSyntheticBaselinePackage("egypt");
                    await _offlineService.SavePackageAsync(defaultPkg);
                    _offlineService.SetActivePackageDirect(defaultPkg);
                }
            }
        }
        else
        {
            _offlineService.DeactivateOfflineMode();
        }

        _smoothingPipeline.Reset();
        await UpdateWeatherAsync();
        return true;
    }

    public async Task SetHistoricalModeAsync(bool enabled, DateTime? targetUtc = null)
    {
        IsHistoricalMode = enabled;
        if (enabled)
        {
            IsSandboxMode = false; // Mutually exclusive with Sandbox
            if (_offlineService.IsOfflineMode) _offlineService.DeactivateOfflineMode();
            HistoricalTargetUtc = targetUtc ?? DateTime.UtcNow.Date.AddDays(-7).AddHours(12);
        }
        else
        {
            HistoricalTargetUtc = null;
        }

        _smoothingPipeline.Reset();
        await UpdateWeatherAsync();
    }

    public async Task SetHistoricalTargetUtcAsync(DateTime targetUtc)
    {
        HistoricalTargetUtc = targetUtc;
        if (IsHistoricalMode)
        {
            _smoothingPipeline.Reset();
            await UpdateWeatherAsync();
        }
    }

    public Task<WeatherState?> FetchHistoricalWeatherAsync(
        double latitude,
        double longitude,
        DateTime targetUtc,
        string? stationId = null,
        CancellationToken ct = default)
    {
        double stationElevM = 0;
        if (!string.IsNullOrEmpty(stationId))
        {
            var st = _stationFinder.FindStation(stationId);
            if (st != null) stationElevM = st.ElevationFeet * WeatherUnits.FeetToMeters;
        }
        return _era5HistoricalFetcher.FetchHistoricalWeatherAsync(latitude, longitude, targetUtc, stationId, stationElevM, ct);
    }

    public async Task SetSandboxModeAsync(bool enabled, SandboxWeatherScenario? scenario = null)
    {
        IsSandboxMode = enabled;
        if (enabled)
        {
            IsHistoricalMode = false; // Mutually exclusive with Historical
            if (_offlineService.IsOfflineMode) _offlineService.DeactivateOfflineMode();
            CurrentSandboxScenario = scenario ?? SandboxWeatherScenario.CreateCrosswindLanding();
        }
        else
        {
            CurrentSandboxScenario = null;
        }

        _smoothingPipeline.Reset();
        await UpdateWeatherAsync();
    }

    public async Task ApplySandboxScenarioAsync(SandboxWeatherScenario scenario)
    {
        CurrentSandboxScenario = scenario;
        IsSandboxMode = true;
        IsHistoricalMode = false;
        if (_offlineService.IsOfflineMode) _offlineService.DeactivateOfflineMode();
        _smoothingPipeline.Reset();
        await UpdateWeatherAsync();
    }

    public async Task ApplySandboxPresetAsync(string presetId)
    {
        var preset = presetId.ToLowerInvariant() switch
        {
            "cat3_fog" or "fog" => SandboxWeatherScenario.CreateCat3Fog(),
            "crosswind" => SandboxWeatherScenario.CreateCrosswindLanding(),
            "supercell" or "thunderstorm" => SandboxWeatherScenario.CreateSupercellThunderstorm(),
            "mountain_wave" or "cat" => SandboxWeatherScenario.CreateMountainWaveCat(),
            "severe_icing" or "icing" => SandboxWeatherScenario.CreateSevereIcing(),
            "clear_calm" or "clear" => SandboxWeatherScenario.CreateClearAndCalm(),
            _ => SandboxWeatherScenario.CreateCrosswindLanding()
        };

        await ApplySandboxScenarioAsync(preset);
    }

    public bool PreferVatsimMetar
    {
        get => _pipeline.PreferVatsimMetar;
        set => _pipeline.PreferVatsimMetar = value;
    }

    public bool PreferIvaoMetar
    {
        get => _pipeline.PreferIvaoMetar;
        set => _pipeline.PreferIvaoMetar = value;
    }

    public bool AutoMatchOnlineAtcWeather
    {
        get => _pipeline.AutoMatchOnlineAtcWeather;
        set => _pipeline.AutoMatchOnlineAtcWeather = value;
    }

    public bool PreferOnlineAtisQnh
    {
        get => _pipeline.PreferOnlineAtisQnh;
        set => _pipeline.PreferOnlineAtisQnh = value;
    }

    public Task<VatsimAtisInfo?> GetVatsimAtisAsync(string icao, CancellationToken ct = default)
    {
        return _vatsimAtisFetcher.GetAtisAsync(icao, ct);
    }

    public WeatherEngine(StationFinder? stationFinder = null, IOfflineWeatherService? offlineService = null)
    {
        SourceHealth = new SourceHealthTracker();
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        _httpClient.DefaultRequestHeaders.Add("User-Agent", $"SkyWeave/{SkyWeaveVersion.Current}");

        var cache = new WeatherCache();
        _stationFinder = stationFinder ?? new StationFinder();
        var hazardAggregator = new HazardAggregator();
        _vatsimAtisFetcher = new VatsimAtisFetcher(_httpClient, cache);
        _era5HistoricalFetcher = new Era5HistoricalFetcher(_httpClient, cache);

        var metarFetcher = new MetarFetcher(_httpClient, _stationFinder);
        var windsAloftFetcher = new WindsAloftFetcher(_httpClient);
        var tafFetcher = new TafFetcher(_httpClient, _stationFinder);
        _offlineService = offlineService ?? new OfflineWeatherService(_stationFinder, metarFetcher, windsAloftFetcher, tafFetcher);

        _pipeline = new WeatherPipeline(
            cache,
            metarFetcher,
            windsAloftFetcher,
            new SigmetFetcher(_httpClient),
            new LightningFetcher(_httpClient),
            new RadarFetcher(_httpClient),
            tafFetcher,
            new CloudLayerBuilder(),
            new WindLayerBuilder(),
            new IcingCalculator(),
            new TurbulenceCalculator(),
            new StormModeler(),
            new WakeTurbulenceEngine(),
            _stationFinder,
            hazardAggregator,
            _vatsimAtisFetcher,
            _offlineService,
            SourceHealth);

        _modeler = new AtmosphericModeler();
        _smoothingPipeline = new SmoothingPipeline();
        _wprGenerator = new WprGenerator();
        _anchorManager = new SkyAnchorManager(_stationFinder);
        _pluginManager = new PluginManager();
        _atmosphereModService = new AtmosphereModService();
        _manualFlightPlanService = new ManualFlightPlanService(_stationFinder, metarFetcher, windsAloftFetcher, cache);
        _nhcCycloneFetcher = new NhcCycloneFetcher(_httpClient, SourceHealth);
    }

    public WeatherEngine(
        WeatherPipeline pipeline,
        AtmosphericModeler? modeler = null,
        SmoothingPipeline? smoothingPipeline = null,
        WprGenerator? wprGenerator = null,
        StationFinder? stationFinder = null,
        Era5HistoricalFetcher? era5HistoricalFetcher = null,
        PluginManager? pluginManager = null,
        AtmosphereModService? atmosphereModService = null,
        IOfflineWeatherService? offlineService = null)
    {
        SourceHealth = pipeline.SourceHealth ?? new SourceHealthTracker();
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        _pipeline = pipeline;
        _vatsimAtisFetcher = pipeline.VatsimAtisFetcher ?? new VatsimAtisFetcher(_httpClient);
        _stationFinder = stationFinder ?? new StationFinder();
        _era5HistoricalFetcher = era5HistoricalFetcher ?? new Era5HistoricalFetcher(_httpClient, pipeline.Cache);
        _offlineService = offlineService ?? pipeline.OfflineService ?? new OfflineWeatherService(_stationFinder);
        _modeler = modeler ?? new AtmosphericModeler();
        _smoothingPipeline = smoothingPipeline ?? new SmoothingPipeline();
        _wprGenerator = wprGenerator ?? new WprGenerator();
        _anchorManager = new SkyAnchorManager(_stationFinder);
        _pluginManager = pluginManager ?? new PluginManager();
        _atmosphereModService = atmosphereModService ?? new AtmosphereModService();
        _manualFlightPlanService = new ManualFlightPlanService(_stationFinder, pipeline.MetarFetcher, pipeline.WindsAloftFetcher, pipeline.Cache);
        _nhcCycloneFetcher = new NhcCycloneFetcher(_httpClient, SourceHealth);
    }

    public async Task StartAsync(double latitude, double longitude, bool passive = false)
    {
        if (_isRunning) return;

        _lastLatitude = latitude;
        _lastLongitude = longitude;
        HasPositionFix = true;
        _passiveMode = passive || _operationMode != SkyWeaveOperationMode.LivePreset;
        _isRunning = true;
        _lastModelTime = DateTime.UtcNow;

        await UpdateWeatherAsync();

        _refreshCts = new CancellationTokenSource();
        _ = RunRefreshLoopAsync(_refreshCts.Token);
    }

    public async Task StartAsync(bool passive = false)
    {
        if (_isRunning) return;

        _passiveMode = passive || _operationMode != SkyWeaveOperationMode.LivePreset;
        _isRunning = true;
        _lastModelTime = DateTime.UtcNow;

        await UpdateWeatherAsync();

        _refreshCts = new CancellationTokenSource();
        _ = RunRefreshLoopAsync(_refreshCts.Token);
    }

    public void Stop()
    {
        _isRunning = false;
        _refreshCts?.Cancel();
        _refreshCts?.Dispose();
        _refreshCts = null;
    }

    private async Task RunRefreshLoopAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(RefreshInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                if (_isUpdating) continue;
                _isUpdating = true;
                try
                {
                    await UpdateWeatherAsync();
                }
                finally
                {
                    _isUpdating = false;
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    public void SetPassiveMode(bool enabled)
    {
        _passiveMode = enabled;
        var next = enabled ? SkyWeaveOperationMode.AtmosphereOnly : SkyWeaveOperationMode.LivePreset;
        var changed = _operationMode != next;
        _operationMode = next;
        if (changed)
        {
            OperationModeChanged?.Invoke(this, _operationMode);
        }
    }

    public void SetOperationMode(SkyWeaveOperationMode mode)
    {
        var changed = _operationMode != mode;
        _operationMode = mode;
        _passiveMode = mode != SkyWeaveOperationMode.LivePreset;
        _atmosphereModService.ConfigureForOperationMode(mode);
        if (changed)
        {
            OperationModeChanged?.Invoke(this, _operationMode);
        }
    }

    public async Task<IReadOnlyList<TropicalCyclone>> RefreshActiveCyclonesAsync(CancellationToken ct = default)
    {
        if (IsOfflineMode)
        {
            ActiveCyclones = Array.Empty<TropicalCyclone>();
            return ActiveCyclones;
        }

        if (DateTime.UtcNow - _lastCycloneFetchUtc < TimeSpan.FromMinutes(30) && _lastCycloneFetchUtc != DateTime.MinValue)
        {
            return ActiveCyclones;
        }

        try
        {
            var storms = await _nhcCycloneFetcher.FetchActiveCyclonesAsync(ct).ConfigureAwait(false);
            ActiveCyclones = storms;
            _lastCycloneFetchUtc = DateTime.UtcNow;
            return ActiveCyclones;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ErrorOccurred?.Invoke(this, $"NHC cyclone refresh warning: {ex.Message}");
            return ActiveCyclones;
        }
    }

    public static string? BuildDestinationLookaheadSummary(string? destinationIcao, double distanceNm, MetarData? destinationMetar)
    {
        if (string.IsNullOrWhiteSpace(destinationIcao) || distanceNm < 0 || distanceNm > 100.0)
            return null;

        var icao = destinationIcao.Trim().ToUpperInvariant();
        if (destinationMetar == null)
            return $"{icao} ({distanceNm:F0} NM ahead): Destination pre-loaded";

        var cat = string.IsNullOrWhiteSpace(destinationMetar.FlightCategory) ? "VFR" : destinationMetar.FlightCategory;
        var visKm = destinationMetar.VisibilityMeters >= 9999
            ? "10+km"
            : $"{Math.Max(0, destinationMetar.VisibilityMeters / 1000.0):F1}km";

        return string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"{icao} ({distanceNm:F0} NM): {cat} • {destinationMetar.WindDirectionDegrees:000}/{destinationMetar.WindSpeedKnots:00}kt • Vis {visKm} • Q{destinationMetar.AltimeterHpa:F0}");
    }

    public async Task UpdatePositionAsync(double latitude, double longitude, double altitudeFeet = 0)
    {
        _lastLatitude = latitude;
        _lastLongitude = longitude;
        _lastAltitudeFeet = altitudeFeet;
        HasPositionFix = true;

        CurrentAnchorState = _anchorManager.Evaluate(latitude, longitude, altitudeFeet);
        if (CurrentAnchorState.IsFrozen)
        {
            return;
        }

        await UpdateWeatherAsync();
    }

    public void SetPosition(double latitude, double longitude)
    {
        _lastLatitude = latitude;
        _lastLongitude = longitude;
        HasPositionFix = true;
    }

    public void ResetPositionFix()
    {
        HasPositionFix = false;
    }

    public string GenerateWpr()
    {
        var state = _smoothingPipeline.GetCurrentState();
        return _wprGenerator.GenerateWprXml(state);
    }

    public async Task<WeatherState?> FetchCurrentWeatherAsync()
    {
        try
        {
            var data = await _pipeline.FetchAllDataAsync(_lastLatitude, _lastLongitude, _lastAltitudeFeet, _lastModelTime, TrafficSnapshot);
            if (data.Metar == null) return null;

            return _pipeline.BuildWeatherState(data, _lastLatitude, _lastLongitude, _lastAltitudeFeet);
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"FetchCurrentWeatherAsync failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Fetches a standalone weather briefing for an arbitrary position without
    /// modifying the aircraft's active position, injection targets, smoothing pipeline, or firing events.
    /// </summary>
    public async Task<WeatherState?> FetchBriefingWeatherAsync(double latitude, double longitude, double altitudeFeet = 0, CancellationToken ct = default)
    {
        try
        {
            var data = await _pipeline.FetchAllDataAsync(latitude, longitude, altitudeFeet, DateTime.UtcNow, new List<AircraftTraffic>());
            if (data.Metar == null) return null;

            var state = _pipeline.BuildWeatherState(data, latitude, longitude, altitudeFeet);
            _modeler.ApplySpatialGridAndThermals(state, latitude, longitude);
            return state;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"FetchBriefingWeatherAsync failed: {ex.Message}");
            return null;
        }
    }

    private AirportData? _manualAnchorOverride;

    /// <summary>
    /// Resolves any ICAO code (from the local database or via live METAR station metadata),
    /// updates position if found, and returns the resolved airport.
    /// </summary>
    public async Task<(bool Found, AirportData? Airport, string? Error)> SelectStationByIcaoAsync(string icao)
    {
        if (string.IsNullOrWhiteSpace(icao))
            return (false, null, "ICAO code cannot be empty");

        var clean = icao.Trim().ToUpperInvariant();
        var airport = _stationFinder.FindStation(clean);
        if (airport != null)
        {
            _manualAnchorOverride = airport;
            await UpdatePositionAsync(airport.Latitude, airport.Longitude, airport.ElevationFeet);
            return (true, airport, null);
        }

        try
        {
            var metar = await _pipeline.MetarFetcher.FetchMetarAsync(clean);
            if (metar != null && metar.Latitude.HasValue && metar.Longitude.HasValue)
            {
                var synthetic = new AirportData
                {
                    IcaoId = clean,
                    Name = metar.StationName ?? clean,
                    Latitude = metar.Latitude.Value,
                    Longitude = metar.Longitude.Value,
                    ElevationFeet = (int)Math.Round((metar.ElevationMeters ?? 0.0) * WeatherUnits.MetersToFeet)
                };
                _manualAnchorOverride = synthetic;
                await UpdatePositionAsync(synthetic.Latitude, synthetic.Longitude, synthetic.ElevationFeet);
                return (true, synthetic, null);
            }

            return (false, null, $"Station '{clean}' not found in local database or live METAR feed");
        }
        catch (Exception ex)
        {
            return (false, null, $"Lookup failed for '{clean}': {ex.Message}");
        }
    }

    /// <summary>
    /// Fetches a standalone weather briefing for an airport station ICAO code without
    /// modifying the aircraft's active position or injection targets.
    /// </summary>
    public async Task<WeatherState?> FetchBriefingWeatherByStationAsync(string stationIcao, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(stationIcao)) return null;

        var clean = stationIcao.Trim().ToUpperInvariant();
        var airport = _stationFinder.FindStation(clean);

        if (airport != null)
        {
            return await FetchBriefingWeatherAsync(airport.Latitude, airport.Longitude, airport.ElevationFeet, ct);
        }

        var metar = await _pipeline.MetarFetcher.FetchMetarAsync(clean);
        if (metar?.Latitude != null && metar.Longitude != null)
        {
            var elevFeet = (metar.ElevationMeters ?? 0.0) * WeatherUnits.MetersToFeet;
            return await FetchBriefingWeatherAsync(metar.Latitude.Value, metar.Longitude.Value, elevFeet, ct);
        }

        return null;
    }

    private async Task UpdateWeatherAsync()
    {
        if (CurrentAnchorState.IsFrozen)
            return;

        await _updateLock.WaitAsync();
        try
        {
            if (CurrentAnchorState.IsFrozen)
                return;

            double fetchLat = _lastLatitude;
            double fetchLon = _lastLongitude;

            if (!string.IsNullOrEmpty(CurrentAnchorState.ActiveAnchorIcao))
            {
                var anchor = _stationFinder.FindStation(CurrentAnchorState.ActiveAnchorIcao)
                    ?? (string.Equals(_manualAnchorOverride?.IcaoId, CurrentAnchorState.ActiveAnchorIcao, StringComparison.OrdinalIgnoreCase)
                        ? _manualAnchorOverride
                        : null);
                if (anchor != null)
                {
                    fetchLat = anchor.Latitude;
                    fetchLon = anchor.Longitude;
                }
            }

            if (IsSandboxMode && CurrentSandboxScenario != null)
            {
                var station = !string.IsNullOrEmpty(CurrentAnchorState.ActiveAnchorIcao)
                    ? CurrentAnchorState.ActiveAnchorIcao
                    : _stationFinder.FindNearestStation(fetchLat, fetchLon);

                double stationElevM = 0;
                if (!string.IsNullOrEmpty(station))
                {
                    var st = _stationFinder.FindStation(station);
                    if (st != null) stationElevM = st.ElevationFeet * WeatherUnits.FeetToMeters;
                }

                var sandboxState = SandboxWeatherBuilder.BuildWeatherState(
                    CurrentSandboxScenario,
                    fetchLat,
                    fetchLon,
                    _lastAltitudeFeet,
                    stationElevM,
                    station ?? "SAND");

                if (CurrentSandboxScenario.InstantTransition)
                {
                    _smoothingPipeline.SnapToState(sandboxState);
                }
                else
                {
                    _smoothingPipeline.SetTarget(sandboxState);
                }

                var curState = _smoothingPipeline.GetCurrentState();

                if (_passiveMode)
                {
                    var passiveData = new PassiveWeatherData
                    {
                        State = curState,
                        LightningStrikes = new(),
                        StormCells = curState.StormCells,
                        RadarFrame = null
                    };
                    PassiveDataReceived?.Invoke(this, passiveData);
                }
                else
                {
                    WeatherUpdated?.Invoke(this, curState);
                    var wpr = _wprGenerator.GenerateWprXml(curState);
                    WprGenerated?.Invoke(this, wpr);
                }
                return;
            }

            if (IsHistoricalMode && HistoricalTargetUtc.HasValue)
            {
                var station = !string.IsNullOrEmpty(CurrentAnchorState.ActiveAnchorIcao)
                    ? CurrentAnchorState.ActiveAnchorIcao
                    : _stationFinder.FindNearestStation(fetchLat, fetchLon);

                double stationElevM = 0;
                if (!string.IsNullOrEmpty(station))
                {
                    var st = _stationFinder.FindStation(station);
                    if (st != null) stationElevM = st.ElevationFeet * WeatherUnits.FeetToMeters;
                }

                var histState = await _era5HistoricalFetcher.FetchHistoricalWeatherAsync(
                    fetchLat, fetchLon, HistoricalTargetUtc.Value, station, stationElevM);

                if (histState != null)
                {
                    _modeler.ApplySpatialGridAndThermals(histState, _lastLatitude, _lastLongitude);
                    _smoothingPipeline.SetTarget(histState);
                    var curState = _smoothingPipeline.GetCurrentState();

                    if (_passiveMode)
                    {
                        var passiveData = new PassiveWeatherData
                        {
                            State = curState,
                            LightningStrikes = new(),
                            StormCells = new(),
                            RadarFrame = null
                        };
                        PassiveDataReceived?.Invoke(this, passiveData);
                    }
                    else
                    {
                        WeatherUpdated?.Invoke(this, curState);
                        var wpr = _wprGenerator.GenerateWprXml(curState);
                        WprGenerated?.Invoke(this, wpr);
                    }
                    return;
                }
            }

            var data = await _pipeline.FetchAllDataAsync(fetchLat, fetchLon, _lastAltitudeFeet, _lastModelTime, TrafficSnapshot);
            if (data.Metar == null) return;

            // Fuse community plugin contributions safely
            var pluginContributions = await _pluginManager.FetchAllContributionsAsync(fetchLat, fetchLon, _lastAltitudeFeet);
            foreach (var contrib in pluginContributions)
            {
                if (contrib.CloudLayers != null && contrib.CloudLayers.Count > 0)
                    data.CloudLayers.AddRange(contrib.CloudLayers);
                if (contrib.WindLayers != null && contrib.WindLayers.Count > 0)
                    data.WindLayers.AddRange(contrib.WindLayers);
                if (contrib.IcingLayers != null && contrib.IcingLayers.Count > 0)
                    data.IcingLayers.AddRange(contrib.IcingLayers);
                if (contrib.TurbulenceLayers != null && contrib.TurbulenceLayers.Count > 0)
                    data.TurbulenceLayers.AddRange(contrib.TurbulenceLayers);
                if (contrib.Hazards != null && contrib.Hazards.Count > 0)
                    data.Sigmets.AddRange(contrib.Hazards);
                if (contrib.StormCells != null && contrib.StormCells.Count > 0)
                    data.StormCells.AddRange(contrib.StormCells);
            }

            CurrentRadarFrame = data.RadarFrame;
            RecentStrikes = data.Lightning;
            DetectedStormCells = data.StormCells;
            _lastModelTime = DateTime.UtcNow;

            var state = _pipeline.BuildWeatherState(data, _lastLatitude, _lastLongitude, _lastAltitudeFeet);

            _modeler.ApplySpatialGridAndThermals(state, _lastLatitude, _lastLongitude);

            if (ActiveCyclones.Count > 0)
            {
                state.ActiveCyclones = new List<TropicalCyclone>(ActiveCyclones);
            }

            if (!string.IsNullOrWhiteSpace(_anchorManager.FlightPlan?.Destination))
            {
                var destIcao = _anchorManager.FlightPlan.Destination.Trim().ToUpperInvariant();
                var destAirport = _stationFinder.FindStation(destIcao);
                if (destAirport != null)
                {
                    var destDistNm = StationFinder.CalculateDistance(_lastLatitude, _lastLongitude, destAirport.Latitude, destAirport.Longitude);
                    if (destDistNm <= 100.0)
                    {
                        var destMetar = string.Equals(state.StationId, destIcao, StringComparison.OrdinalIgnoreCase)
                            ? state.ToMetarData()
                            : null;
                        state.DestinationWeatherSummary = BuildDestinationLookaheadSummary(destIcao, destDistNm, destMetar);
                    }
                }
            }

            _smoothingPipeline.SetTarget(state);

            var currentState = _smoothingPipeline.GetCurrentState();

            if (_passiveMode)
            {
                var passiveData = new PassiveWeatherData
                {
                    State = currentState,
                    LightningStrikes = data.Lightning,
                    StormCells = data.StormCells,
                    RadarFrame = data.RadarFrame
                };
                PassiveDataReceived?.Invoke(this, passiveData);
            }
            else
            {
                WeatherUpdated?.Invoke(this, currentState);

                var wpr = _wprGenerator.GenerateWprXml(currentState);
                WprGenerated?.Invoke(this, wpr);
            }
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, ex.Message);
        }
        finally
        {
            _updateLock.Release();
        }
    }

    public void Dispose()
    {
        Stop();
        StopRouteRefreshLoop();
        _pluginManager?.Dispose();
        _httpClient?.Dispose();
        _updateLock.Dispose();
        _routeRefreshLock.Dispose();
    }
}

public class PassiveWeatherData
{
    public WeatherState State { get; set; } = new();
    public List<LightningStrike> LightningStrikes { get; set; } = new();
    public List<StormCell> StormCells { get; set; } = new();
    public RadarFrame? RadarFrame { get; set; }
}
