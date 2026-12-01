using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SkyWeave.Core.Models;
using SkyWeave.Core.Plugins;
using SkyWeave.Core.Services;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using Wpf.Ui.Appearance;

namespace SkyWeave.App.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly MainViewModel _main;

    [ObservableProperty]
    private bool _autoConnect;

    [ObservableProperty]
    private double _glassOpacityPercent = 85;

    [ObservableProperty]
    private double _glassOpacity = 0.85;

    [ObservableProperty]
    private bool _isDarkTheme = true;

    [ObservableProperty]
    private double _windowWidth = 1400;

    [ObservableProperty]
    private double _windowHeight = 900;

    [ObservableProperty]
    private bool _allowLanEfbAccess;

    // Pilot Preferences & Units
    [ObservableProperty]
    private string _pressureUnit = "inHg"; // "inHg" | "hPa"

    [ObservableProperty]
    private string _temperatureUnit = "C"; // "C" | "F"

    [ObservableProperty]
    private string _windSpeedUnit = "kt"; // "kt" | "m/s" | "km/h"

    [ObservableProperty]
    private bool _streamerMode;

    // Wave 2 Operation Mode, Boundary Fog & Per-Category Motion Profiles
    [ObservableProperty]
    private string _operationMode = "LivePreset"; // "LivePreset" | "SkyWeaveDirect" | "AtmosphereOnly"

    [ObservableProperty]
    private string _operationModeDescription = SkyWeaveOperationModeInfo.GetDescription(SkyWeaveOperationMode.LivePreset);

    [ObservableProperty]
    private bool _generateBoundaryFogLayer = true;

    [ObservableProperty]
    private string _selectedMotionCategory = "GA"; // "GA" | "Airliner"

    [ObservableProperty]
    private string _motionPresetName = "Realistic"; // "Light" | "Realistic" | "Strong" | "Custom"

    [ObservableProperty]
    private double _motionOverallPercent = 100.0;

    [ObservableProperty]
    private double _motionGustsPercent = 100.0;

    [ObservableProperty]
    private double _motionUpdraftsPercent = 100.0;

    [ObservableProperty]
    private double _motionTurbulencePercent = 100.0;

    [ObservableProperty]
    private double _motionRotationPercent = 100.0;

    public MotionProfileConfiguration MotionProfiles { get; private set; } = new();
    private bool _suppressMotionSync;

    // Sky Anchor Corridor Options
    [ObservableProperty]
    private bool _departureHoldEnabled = true;

    [ObservableProperty]
    private bool _arrivalHoldEnabled = true;

    [ObservableProperty]
    private bool _autoFreezeOnApproach = true;

    // SimBrief Configuration
    [ObservableProperty]
    private string _simBriefPilotId = string.Empty;

    [ObservableProperty]
    private bool _autoLoadSimBriefAtLaunch;

    // Online ATC Networks (VATSIM / IVAO / SayIntentions)
    [ObservableProperty]
    private bool _autoMatchOnlineAtcWeather = true;

    [ObservableProperty]
    private bool _preferOnlineAtisQnh = true;

    [ObservableProperty]
    private bool _preferIvaoMetar;

    [ObservableProperty]
    private bool _syncWithSayIntentions = true;

    [ObservableProperty]
    private string _navigraphUsername = string.Empty;

    // Aeronautical Charts (Airmate Free / Navigraph) & MSFS Planner
    [ObservableProperty]
    private string _chartProvider = "Airmate"; // "Airmate" | "Navigraph" | "ChartFox"

    [ObservableProperty]
    private string _airmateUsername = string.Empty;

    [ObservableProperty]
    private string _airmatePassword = string.Empty;

    [ObservableProperty]
    private string _airmateStatusMessage = "Airmate provides free worldwide official aeronautical AIP charts without subscription.";

    // In-Sim Community Bridge Management
    private readonly MsfsCommunityBridgeManager _bridgeManager = new();

    [ObservableProperty]
    private string _bridgeStatusText = "Checking...";

    [ObservableProperty]
    private string _bridgeStatusColor = "#94A3B8";

    [ObservableProperty]
    private string _communityPathText = string.Empty;

    [ObservableProperty]
    private bool _isBridgeInstalled;

    // AtmosphereMod 0.8.0 (Boundary-Layer Haze, Fortuin-Kelder Ozone, Cloud Lighting, Fly-Through Clouds & Cloud Anchoring)
    [ObservableProperty]
    private string _atmosphereModStatusText = $"AtmosphereMod {SkyWeave.Core.SkyWeaveVersion.AtmosphereModVersion} Active (METAR Haze + Ozone + Cloud Anchor)";

    [ObservableProperty]
    private string _atmosphereModStatusColor = "#10B981";

    [ObservableProperty]
    private string _atmosphereModLiveSummary = "Awaiting METAR observation...";

    [ObservableProperty]
    private bool _atmosphereModEnabled = true;

    [ObservableProperty]
    private bool _atmosphereWeatherDrivenHaze = true; // T13

    [ObservableProperty]
    private bool _atmosphereMultiStationHaze = true; // T15

    [ObservableProperty]
    private bool _atmosphereFullSpectrumSky = true; // T8

    [ObservableProperty]
    private bool _atmosphereCloudLighting = true; // C0

    [ObservableProperty]
    private double _atmosphereCloudThickness = 0.5; // C16 (v0.6.1 default: 0.5)

    [ObservableProperty]
    private bool _atmosphereMetarCloudAnchoring = true; // C20

    [ObservableProperty]
    private bool _atmosphereSmoothCloudBases = true; // C28

    [ObservableProperty]
    private bool _atmosphereThunderstormTowers; // C32

    [ObservableProperty]
    private double _atmosphereInCloudVisibility = 10.0; // C33 (v0.6.1 in-cloud visibility)

    [ObservableProperty]
    private double _atmosphereInCloudStructure = 0.1; // C34 (v0.6.1 in-cloud structure)

    [ObservableProperty]
    private string _efbLocalUrl = "http://127.0.0.1:54170";

    [ObservableProperty]
    private string _efbLanUrl = string.Empty;

    [ObservableProperty]
    private string _efbStatusText = "Starting...";

    [ObservableProperty]
    private bool _isEfbRunning;

    public ObservableCollection<SourceHealthEntry> SourceHealthEntries { get; } = new();

    private bool _suppressAtmosphereSync;

    public SettingsViewModel(MainViewModel main)
    {
        _main = main;
        RefreshBridgeStatus();
        RefreshAtmosphereModStatus();
    }

    public void RefreshSourceHealth(IReadOnlyList<SourceHealthEntry> snapshot)
    {
        SourceHealthEntries.Clear();
        foreach (var entry in snapshot)
        {
            SourceHealthEntries.Add(entry);
        }
    }

    [RelayCommand]
    private void CopyEfbUrl()
    {
        try
        {
            var url = AllowLanEfbAccess && !string.IsNullOrWhiteSpace(EfbLanUrl) ? EfbLanUrl : EfbLocalUrl;
            System.Windows.Clipboard.SetText(url);
            _main.AppendLog($"[EFB] Copied companion URL: {url}");
        }
        catch { }
    }

    [RelayCommand]
    private void OpenEfbInBrowser()
    {
        try
        {
            Process.Start(new ProcessStartInfo(EfbLocalUrl) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _main.AppendLog($"[EFB] Could not open browser: {ex.Message}");
        }
    }

    [RelayCommand]
    public void RefreshAtmosphereModStatus()
    {
        try
        {
            var svc = _main.WeatherEngine.AtmosphereMod;
            var tunables = svc.LoadTunables();
            bool installed = svc.IsInstalled(out int shaderCount, out bool hasAddon);

            _suppressAtmosphereSync = true;
            AtmosphereModEnabled = tunables.Enabled && tunables.T[0] > 0.5;
            AtmosphereWeatherDrivenHaze = tunables.T[13] > 0.5;
            AtmosphereMultiStationHaze = tunables.T[15] > 0.5;
            AtmosphereFullSpectrumSky = tunables.T[8] > 0.5;
            AtmosphereCloudLighting = tunables.C[0] > 0.5;
            AtmosphereCloudThickness = tunables.C[16];
            AtmosphereMetarCloudAnchoring = tunables.C[20] > 0.5;
            AtmosphereSmoothCloudBases = tunables.C[28] > 0.5;
            AtmosphereThunderstormTowers = tunables.C[32] > 0.5;
            AtmosphereInCloudVisibility = tunables.C[33];
            AtmosphereInCloudStructure = tunables.C[34];
            _suppressAtmosphereSync = false;

            var ver = SkyWeave.Core.SkyWeaveVersion.AtmosphereModVersion;
            if (shaderCount > 0)
            {
                AtmosphereModStatusText = $"Installed & Patched (v{ver} · {shaderCount} DXIL shaders)";
                AtmosphereModStatusColor = "#10B981";
            }
            else if (installed || hasAddon)
            {
                AtmosphereModStatusText = $"Official v{ver} Ready (CommBus + tunables.ini active)";
                AtmosphereModStatusColor = "#38BDF8";
            }
            else
            {
                AtmosphereModStatusText = $"Not Installed — Download official v{ver} from tomwhoca/AtmosphereMod";
                AtmosphereModStatusColor = "#F59E0B";
            }

            var liveAtmo = _main.WeatherEngine.CurrentState?.Atmosphere;
            if (liveAtmo != null && !string.IsNullOrWhiteSpace(liveAtmo.StatusSummary))
            {
                AtmosphereModLiveSummary = liveAtmo.StatusSummary;
            }
        }
        catch (Exception ex)
        {
            _suppressAtmosphereSync = false;
            AtmosphereModStatusText = $"Status check error: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task DeployAtmosphereModAsync()
    {
        var svc = _main.WeatherEngine.AtmosphereMod;
        var result = await svc.DownloadAndInstallOfficialAsync(launchInstaller: true);
        RefreshAtmosphereModStatus();
        _main.AppendLog($"[AtmosphereMod] {result.StatusMessage}");
    }

    [RelayCommand]
    public void ResetAtmosphereModDefaults()
    {
        var svc = _main.WeatherEngine.AtmosphereMod;
        var tunables = new SkyWeave.Core.Models.AtmosphereModTunables();
        svc.SaveTunables(tunables);
        RefreshAtmosphereModStatus();
        _main.PushAtmosphereModSettingsToSim();
        _main.AppendLog($"[AtmosphereMod] Reset all 55 tunables (T0..T16, C0..C37) to v{SkyWeave.Core.SkyWeaveVersion.AtmosphereModVersion} defaults.");
    }

    [RelayCommand]
    public void OpenAtmosphereModFolder()
    {
        try
        {
            var dir = _main.WeatherEngine.AtmosphereMod.DataFolder;
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo
            {
                FileName = dir,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _main.AppendLog($"[AtmosphereMod] Failed to open data folder: {ex.Message}");
        }
    }

    private void SyncAtmosphereTunables()
    {
        if (_suppressAtmosphereSync) return;
        var svc = _main.WeatherEngine.AtmosphereMod;
        var t = svc.CurrentTunables.Clone();
        t.Enabled = AtmosphereModEnabled;
        t.T[0] = AtmosphereModEnabled ? 1.0 : 0.0;
        t.T[13] = AtmosphereWeatherDrivenHaze ? 1.0 : 0.0;
        t.T[15] = AtmosphereMultiStationHaze ? 1.0 : 0.0;
        t.T[8] = AtmosphereFullSpectrumSky ? 1.0 : 0.0;
        t.C[0] = AtmosphereCloudLighting ? 1.0 : 0.0;
        t.C[16] = Math.Clamp(AtmosphereCloudThickness, 0.0, 4.0);
        t.C[20] = AtmosphereMetarCloudAnchoring ? 1.0 : 0.0;
        t.C[28] = AtmosphereSmoothCloudBases ? 1.0 : 0.0;
        t.C[32] = AtmosphereThunderstormTowers ? 1.0 : 0.0;
        t.C[33] = Math.Clamp(AtmosphereInCloudVisibility, 0.0, 150.0);
        t.C[34] = Math.Clamp(AtmosphereInCloudStructure, 0.0, 2.0);
        svc.SaveTunables(t);
        _main.PushAtmosphereModSettingsToSim();
    }

    partial void OnAtmosphereModEnabledChanged(bool value) => SyncAtmosphereTunables();
    partial void OnAtmosphereWeatherDrivenHazeChanged(bool value) => SyncAtmosphereTunables();
    partial void OnAtmosphereMultiStationHazeChanged(bool value) => SyncAtmosphereTunables();
    partial void OnAtmosphereFullSpectrumSkyChanged(bool value) => SyncAtmosphereTunables();
    partial void OnAtmosphereCloudLightingChanged(bool value) => SyncAtmosphereTunables();
    partial void OnAtmosphereCloudThicknessChanged(double value) => SyncAtmosphereTunables();
    partial void OnAtmosphereMetarCloudAnchoringChanged(bool value) => SyncAtmosphereTunables();
    partial void OnAtmosphereSmoothCloudBasesChanged(bool value) => SyncAtmosphereTunables();
    partial void OnAtmosphereThunderstormTowersChanged(bool value) => SyncAtmosphereTunables();
    partial void OnAtmosphereInCloudVisibilityChanged(double value) => SyncAtmosphereTunables();
    partial void OnAtmosphereInCloudStructureChanged(double value) => SyncAtmosphereTunables();

    [RelayCommand]
    public void RefreshBridgeStatus()
    {
        var installed = _bridgeManager.CheckBridgeStatus(out var commPath, out var version, out var upToDate);
        CommunityPathText = commPath ?? "MSFS 2024 Community folder not detected";
        IsBridgeInstalled = installed;

        if (!installed)
        {
            BridgeStatusText = "Not Installed in Community";
            BridgeStatusColor = "#EF4444";
        }
        else if (!upToDate)
        {
            // Auto-update the Community bridge immediately whenever a newer SkyWeave version is running
            if (_bridgeManager.DeployBridge(commPath, out _) &&
                _bridgeManager.CheckBridgeStatus(out commPath, out version, out upToDate) &&
                upToDate)
            {
                BridgeStatusText = $"Installed & Active (v{version})";
                BridgeStatusColor = "#10B981";
            }
            else
            {
                BridgeStatusText = $"Installed ({version}) — Update Available (v{SkyWeave.Core.SkyWeaveVersion.Current})";
                BridgeStatusColor = "#F59E0B";
            }
        }
        else
        {
            BridgeStatusText = $"Installed & Active (v{version})";
            BridgeStatusColor = "#10B981";
        }
    }

    [RelayCommand]
    public void DeployBridge()
    {
        var success = _bridgeManager.DeployBridge(null, out var message);
        RefreshBridgeStatus();
        _main.AppendLog($"[Bridge] {message}");
    }

    partial void OnGlassOpacityPercentChanged(double value) => GlassOpacity = Math.Clamp(value / 100.0, 0.4, 1.0);

    partial void OnIsDarkThemeChanged(bool value)
    {
        ApplicationThemeManager.Apply(value ? ApplicationTheme.Dark : ApplicationTheme.Light);
    }

    partial void OnAllowLanEfbAccessChanged(bool value)
    {
        _main.SaveSettings();
        _ = _main.RestartEfbAsync();
    }

    partial void OnPressureUnitChanged(string value)
    {
        _main.ReapplyDisplayUnits();
        _main.SaveSettings();
    }

    partial void OnTemperatureUnitChanged(string value)
    {
        _main.ReapplyDisplayUnits();
        _main.SaveSettings();
    }

    partial void OnWindSpeedUnitChanged(string value)
    {
        _main.ReapplyDisplayUnits();
        _main.SaveSettings();
    }
    partial void OnStreamerModeChanged(bool value) => _main.SaveSettings();

    partial void OnOperationModeChanged(string value)
    {
        if (Enum.TryParse<SkyWeaveOperationMode>(value, ignoreCase: true, out var parsed))
        {
            OperationModeDescription = SkyWeaveOperationModeInfo.GetDescription(parsed);
            _main.WeatherEngine.SetOperationMode(parsed);
            _main.PushAtmosphereModSettingsToSim();
            _main.SaveSettings();
        }
    }

    [RelayCommand]
    private void SetOperationMode(string? mode)
    {
        if (!string.IsNullOrWhiteSpace(mode))
            OperationMode = mode;
    }

    partial void OnGenerateBoundaryFogLayerChanged(bool value)
    {
        _main.WeatherEngine.GenerateBoundaryFogLayer = value;
        _main.SaveSettings();
    }

    public void LoadMotionProfiles(MotionProfileConfiguration? config)
    {
        MotionProfiles = config ?? new MotionProfileConfiguration();
        SyncMotionSlidersFromActiveCategory();
    }

    partial void OnSelectedMotionCategoryChanged(string value) => SyncMotionSlidersFromActiveCategory();

    private MotionCategorySettings GetEditableMotionCategory() =>
        string.Equals(SelectedMotionCategory, "Airliner", StringComparison.OrdinalIgnoreCase)
            ? MotionProfiles.AirlinerProfile
            : MotionProfiles.GaProfile;

    private void SyncMotionSlidersFromActiveCategory()
    {
        _suppressMotionSync = true;
        try
        {
            var cat = GetEditableMotionCategory();
            MotionPresetName = cat.Preset.ToString();
            MotionOverallPercent = cat.OverallStrengthPercent;
            MotionGustsPercent = cat.GustsPercent;
            MotionUpdraftsPercent = cat.UpdraftsThermalsPercent;
            MotionTurbulencePercent = cat.TurbulencePercent;
            MotionRotationPercent = cat.RotationScalePercent;
        }
        finally
        {
            _suppressMotionSync = false;
        }
    }

    [RelayCommand]
    private void ApplyMotionPreset(string? presetName)
    {
        if (!Enum.TryParse<MotionIntensityPreset>(presetName, ignoreCase: true, out var preset))
            return;

        bool isGa = !string.Equals(SelectedMotionCategory, "Airliner", StringComparison.OrdinalIgnoreCase);
        var created = MotionCategorySettings.CreatePreset(preset, isGa);
        if (isGa) MotionProfiles.GaProfile = created;
        else MotionProfiles.AirlinerProfile = created;

        SyncMotionSlidersFromActiveCategory();
        _main.SaveSettings();
    }

    private void UpdateCustomMotionFromSliders()
    {
        if (_suppressMotionSync) return;
        var cat = GetEditableMotionCategory();
        cat.OverallStrengthPercent = MotionOverallPercent;
        cat.GustsPercent = MotionGustsPercent;
        cat.UpdraftsThermalsPercent = MotionUpdraftsPercent;
        cat.TurbulencePercent = MotionTurbulencePercent;
        cat.RotationScalePercent = MotionRotationPercent;
        cat.Preset = MotionIntensityPreset.Custom;
        MotionPresetName = "Custom";
        _main.SaveSettings();
    }

    partial void OnMotionOverallPercentChanged(double value) => UpdateCustomMotionFromSliders();
    partial void OnMotionGustsPercentChanged(double value) => UpdateCustomMotionFromSliders();
    partial void OnMotionUpdraftsPercentChanged(double value) => UpdateCustomMotionFromSliders();
    partial void OnMotionTurbulencePercentChanged(double value) => UpdateCustomMotionFromSliders();
    partial void OnMotionRotationPercentChanged(double value) => UpdateCustomMotionFromSliders();

    partial void OnDepartureHoldEnabledChanged(bool value)
    {
        _main.ApplySkyAnchorSettings();
        _main.SaveSettings();
    }

    partial void OnArrivalHoldEnabledChanged(bool value)
    {
        _main.ApplySkyAnchorSettings();
        _main.SaveSettings();
    }

    partial void OnAutoFreezeOnApproachChanged(bool value)
    {
        _main.ApplySkyAnchorSettings();
        _main.SaveSettings();
    }

    partial void OnSimBriefPilotIdChanged(string value) => _main.SaveSettings();
    partial void OnAutoLoadSimBriefAtLaunchChanged(bool value) => _main.SaveSettings();

    partial void OnAutoMatchOnlineAtcWeatherChanged(bool value)
    {
        _main.ApplyOnlineAtcSettings();
        _main.SaveSettings();
    }

    partial void OnPreferOnlineAtisQnhChanged(bool value)
    {
        _main.ApplyOnlineAtcSettings();
        _main.SaveSettings();
    }

    partial void OnPreferIvaoMetarChanged(bool value)
    {
        _main.ApplyOnlineAtcSettings();
        _main.SaveSettings();
    }

    partial void OnSyncWithSayIntentionsChanged(bool value)
    {
        _main.ApplyOnlineAtcSettings();
        _main.SaveSettings();
    }

    partial void OnNavigraphUsernameChanged(string value) => _main.SaveSettings();

    partial void OnChartProviderChanged(string value)
    {
        _main.SaveSettings();
        _main.FlightPlan.ChartProvider = value;
    }

    partial void OnAirmateUsernameChanged(string value) => _main.SaveSettings();
    partial void OnAirmatePasswordChanged(string value) => _main.SaveSettings();

    [RelayCommand]
    public void RegisterAirmate()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = AirmateChartService.AirmatePortalUrl,
                UseShellExecute = true
            });
            AirmateStatusMessage = "Opened airmate.aero in browser to create your free account.";
        }
        catch (Exception ex)
        {
            AirmateStatusMessage = $"Failed to open browser: {ex.Message}";
        }
    }

    [RelayCommand]
    public void VerifyAirmate()
    {
        var (isValid, message) = AirmateChartService.ValidateAccountDetails(AirmateUsername, AirmatePassword);
        AirmateStatusMessage = message;
        if (isValid)
        {
            _main.SaveSettings();
            _main.AppendLog($"[Airmate] Saved free account credentials for '{AirmateUsername.Trim()}'. Free AIP charts active.");
        }
    }

    [RelayCommand]
    public void OpenMsfsPlanner()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = AirmateChartService.MsfsPlannerUrl,
                UseShellExecute = true
            });
            _main.AppendLog("[Planner] Opened MSFS 2024 Web Flight Planner in browser.");
        }
        catch (Exception ex)
        {
            _main.AppendLog($"[Planner] Failed to open MSFS Planner: {ex.Message}");
        }
    }

    // Extensible Community Plugins (FR-E2)
    public ObservableCollection<PluginItemViewModel> InstalledPlugins { get; } = new();

    public void RefreshPlugins()
    {
        InstalledPlugins.Clear();
        var plugins = _main.WeatherEngine.PluginManager.GetInstalledPlugins();
        foreach (var p in plugins)
        {
            InstalledPlugins.Add(new PluginItemViewModel(p, this));
        }
    }

    public void SetPluginEnabled(string pluginId, bool enabled)
    {
        _main.WeatherEngine.PluginManager.SetPluginEnabled(pluginId, enabled);
        _main.AppendLog($"[Plugins] Plugin '{pluginId}' is now {(enabled ? "ENABLED" : "DISABLED")}");
    }

    [RelayCommand]
    public void OpenPluginsFolder()
    {
        try
        {
            var dir = _main.WeatherEngine.PluginManager.AppDataPluginsDirectory;
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo
            {
                FileName = dir,
                UseShellExecute = true
            });
            _main.AppendLog($"[Plugins] Opened plugins directory: {dir}");
        }
        catch (Exception ex)
        {
            _main.AppendLog($"[Plugins] Failed to open plugins directory: {ex.Message}");
        }
    }

    [RelayCommand]
    public void RescanPlugins()
    {
        try
        {
            _main.WeatherEngine.PluginManager.DiscoverAll();
            RefreshPlugins();
            _main.AppendLog($"[Plugins] Rescan completed. {InstalledPlugins.Count} plugin(s) found.");
        }
        catch (Exception ex)
        {
            _main.AppendLog($"[Plugins] Rescan failed: {ex.Message}");
        }
    }
}

public partial class PluginItemViewModel : ViewModelBase
{
    private readonly SettingsViewModel _settings;
    public PluginInfo Info { get; }

    [ObservableProperty]
    private bool _isEnabled;

    public string PluginId => Info.PluginId;
    public string PluginName => Info.PluginName;
    public string Version => Info.Version;
    public string Author => Info.Author;
    public string Description => Info.Description;
    public string Status => Info.Status;

    public PluginItemViewModel(PluginInfo info, SettingsViewModel settings)
    {
        Info = info;
        _settings = settings;
        _isEnabled = info.IsEnabled;
    }

    partial void OnIsEnabledChanged(bool value)
    {
        _settings.SetPluginEnabled(PluginId, value);
    }
}
