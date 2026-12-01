using System;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SkyWeave.Core;
using SkyWeave.Core.Models;
using SkyWeave.Core.Services;

namespace SkyWeave.App.ViewModels;

public partial class AtmosphereStudioViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly AtmosphereModService _service;
    private bool _suppressSync;

    [ObservableProperty]
    private bool _isInstalled;

    [ObservableProperty]
    private string _statusBadge = "CHECKING";

    [ObservableProperty]
    private string _statusDetails = string.Empty;

    [ObservableProperty]
    private bool _isDownloading;

    [ObservableProperty]
    private string _deployButtonText = "Download Official Mod";

    [ObservableProperty]
    private bool _enabled = true;

    [ObservableProperty]
    private bool _weatherDrivenHaze = true; // T13

    [ObservableProperty]
    private bool _multiStationHaze = true; // T15

    [ObservableProperty]
    private bool _fullSpectrumSky = true; // T8

    [ObservableProperty]
    private double _boundaryLayerTopKm = 1.5; // T1

    [ObservableProperty]
    private double _boundaryLayerHaze = 4.0; // T3

    [ObservableProperty]
    private double _freeTropoHaze = 0.6; // T4

    [ObservableProperty]
    private double _brownCarbonDust = 0.05; // T6

    [ObservableProperty]
    private double _asymmetryG = 0.70; // T9

    [ObservableProperty]
    private double _angstromExponent = 1.30; // T10

    [ObservableProperty]
    private double _ozoneDuOverride; // T14 (0 = Auto)

    [ObservableProperty]
    private double _metarHazeStrength = 1.0; // T16

    [ObservableProperty]
    private bool _cloudLighting = true; // C0

    [ObservableProperty]
    private double _cloudThickness = 0.5; // C16

    [ObservableProperty]
    private bool _metarCloudAnchoring = true; // C20

    [ObservableProperty]
    private bool _distinctCloudTypes = true; // C23

    [ObservableProperty]
    private bool _smoothCloudBases = true; // C28

    [ObservableProperty]
    private bool _thunderstormTowers; // C32

    [ObservableProperty]
    private double _inCloudVisibility = 10.0; // C33

    [ObservableProperty]
    private double _inCloudStructure = 0.1; // C34

    [ObservableProperty]
    private double _sunFacingCloudSides; // C36

    [ObservableProperty]
    private double _variedCloudTops = 2.0; // C37

    // Live computed optical readout
    [ObservableProperty]
    private string _airMassLabel = "---";

    [ObservableProperty]
    private string _relativeHumidityText = "---";

    [ObservableProperty]
    private string _computedOzoneText = "---";

    [ObservableProperty]
    private string _cloudSliceCountText = "0 slices";

    [ObservableProperty]
    private string _liveSummary = "Awaiting station atmospheric state...";

    // Wave 2 Auto Seasonal & Solar Illumination State
    [ObservableProperty]
    private bool _autoSeasonalEnabled = true;

    [ObservableProperty]
    private string _activeSeasonLabel = "Spring";

    [ObservableProperty]
    private string _activeTimeOfDayLabel = "Daytime";

    [ObservableProperty]
    private string _solarElevationText = "---";

    public AtmosphereStudioViewModel(MainViewModel main, AtmosphereModService service)
    {
        _main = main;
        _service = service;
        RefreshStatus();
    }

    [RelayCommand]
    public void RefreshStatus()
    {
        _suppressSync = true;
        try
        {
            IsInstalled = _service.IsInstalled(out var shaderCount, out var hasBinary);
            StatusBadge = IsInstalled ? $"INSTALLED (v{SkyWeaveVersion.AtmosphereModVersion})" : "NOT INSTALLED";
            StatusDetails = IsInstalled
                ? $"Shaders: {shaderCount} | Addon64: {(hasBinary ? "Present" : "Missing")} — Official AtmosphereMod by tomwhoca"
                : "AtmosphereMod is downloaded directly from tomwhoca's official GitHub release (not bundled).";

            var t = _service.LoadTunables();
            Enabled = t.Enabled;
            BoundaryLayerTopKm = t.T[1];
            BoundaryLayerHaze = t.T[3];
            FreeTropoHaze = t.T[4];
            BrownCarbonDust = t.T[6];
            FullSpectrumSky = t.T[8] >= 0.5;
            AsymmetryG = t.T[9];
            AngstromExponent = t.T[10];
            WeatherDrivenHaze = t.T[13] >= 0.5;
            OzoneDuOverride = t.T[14];
            MultiStationHaze = t.T[15] >= 0.5;
            MetarHazeStrength = t.T[16];

            CloudLighting = t.C[0] >= 0.5;
            CloudThickness = t.C[16];
            MetarCloudAnchoring = t.C[20] >= 0.5;
            DistinctCloudTypes = t.C[23] >= 0.5;
            SmoothCloudBases = t.C[28] >= 0.5;
            ThunderstormTowers = t.C[32] >= 0.5;
            InCloudVisibility = t.C[33];
            InCloudStructure = t.C[34];
            SunFacingCloudSides = t.C[36];
            VariedCloudTops = t.C[37];
        }
        finally
        {
            _suppressSync = false;
        }
    }

    public void UpdateFromWeatherState(WeatherState? state)
    {
        var atmo = state?.Atmosphere;
        if (atmo == null) return;

        AirMassLabel = atmo.AirMassLabel;
        RelativeHumidityText = $"{atmo.RelativeHumidity01 * 100.0:F0}%";
        ComputedOzoneText = $"{atmo.OzoneDobsonUnits:F0} DU";
        CloudSliceCountText = $"{atmo.CloudAnchorSlices.Count} slices";
        LiveSummary = string.IsNullOrWhiteSpace(atmo.StatusSummary)
            ? $"BL {atmo.BoundaryLayerTopKmMsl:F1} km | Haze {atmo.BoundaryLayerHazeMultiplier:F1}x"
            : atmo.StatusSummary;

        if (state != null)
        {
            double solarElev = AirframePhysicsCalculator.ComputeSolarElevationDegrees(state.Latitude, state.Longitude, DateTime.UtcNow);
            var season = SeasonalAtmosphereCatalog.ClassifySeason(DateTime.UtcNow, state.Latitude);
            var tod = SeasonalAtmosphereCatalog.ClassifyTimeOfDay(solarElev, DateTime.UtcNow, state.Longitude);
            ActiveSeasonLabel = season.ToString();
            ActiveTimeOfDayLabel = tod.ToString();
            SolarElevationText = $"{solarElev:F1}°";
        }
    }

    partial void OnAutoSeasonalEnabledChanged(bool value)
    {
        _service.AutoSeasonalEnabled = value;
        _main.SaveSettings();
    }

    [RelayCommand]
    private void ApplySeasonalSlot(string? slotKey)
    {
        if (string.IsNullOrWhiteSpace(slotKey)) return;
        var parts = slotKey.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2) return;
        if (!Enum.TryParse<AtmosphereSeason>(parts[0], ignoreCase: true, out var season)) return;
        if (!Enum.TryParse<AtmosphereTimeOfDay>(parts[1], ignoreCase: true, out var tod)) return;

        _service.ApplySeasonalPreset(season, tod);
        ActiveSeasonLabel = season.ToString();
        ActiveTimeOfDayLabel = tod.ToString();
        RefreshStatus();
        _main.PushAtmosphereModSettingsToSim();
        _main.AppendLog($"[AtmosphereMod] Applied seasonal preset '{season} / {tod}'.");
    }

    private void SaveAndPush()
    {
        if (_suppressSync) return;
        var t = _service.LoadTunables();
        t.Enabled = Enabled;
        t.T[0] = Enabled ? 1.0 : 0.0;
        t.T[1] = BoundaryLayerTopKm;
        t.T[3] = BoundaryLayerHaze;
        t.T[4] = FreeTropoHaze;
        t.T[6] = BrownCarbonDust;
        t.T[8] = FullSpectrumSky ? 1.0 : 0.0;
        t.T[9] = AsymmetryG;
        t.T[10] = AngstromExponent;
        t.T[13] = WeatherDrivenHaze ? 1.0 : 0.0;
        t.T[14] = OzoneDuOverride;
        t.T[15] = MultiStationHaze ? 1.0 : 0.0;
        t.T[16] = MetarHazeStrength;

        t.C[0] = CloudLighting ? 1.0 : 0.0;
        t.C[16] = CloudThickness;
        t.C[20] = MetarCloudAnchoring ? 1.0 : 0.0;
        t.C[23] = DistinctCloudTypes ? 1.0 : 0.0;
        t.C[28] = SmoothCloudBases ? 1.0 : 0.0;
        t.C[32] = ThunderstormTowers ? 1.0 : 0.0;
        t.C[33] = InCloudVisibility;
        t.C[34] = InCloudStructure;
        t.C[36] = SunFacingCloudSides;
        t.C[37] = VariedCloudTops;

        _service.SaveTunables(t);
        _main.PushAtmosphereModSettingsToSim();
    }

    partial void OnEnabledChanged(bool value) => SaveAndPush();
    partial void OnWeatherDrivenHazeChanged(bool value) => SaveAndPush();
    partial void OnMultiStationHazeChanged(bool value) => SaveAndPush();
    partial void OnFullSpectrumSkyChanged(bool value) => SaveAndPush();
    partial void OnBoundaryLayerTopKmChanged(double value) => SaveAndPush();
    partial void OnBoundaryLayerHazeChanged(double value) => SaveAndPush();
    partial void OnFreeTropoHazeChanged(double value) => SaveAndPush();
    partial void OnBrownCarbonDustChanged(double value) => SaveAndPush();
    partial void OnAsymmetryGChanged(double value) => SaveAndPush();
    partial void OnAngstromExponentChanged(double value) => SaveAndPush();
    partial void OnOzoneDuOverrideChanged(double value) => SaveAndPush();
    partial void OnCloudLightingChanged(bool value) => SaveAndPush();
    partial void OnCloudThicknessChanged(double value) => SaveAndPush();
    partial void OnMetarCloudAnchoringChanged(bool value) => SaveAndPush();
    partial void OnDistinctCloudTypesChanged(bool value) => SaveAndPush();
    partial void OnSmoothCloudBasesChanged(bool value) => SaveAndPush();
    partial void OnThunderstormTowersChanged(bool value) => SaveAndPush();
    partial void OnInCloudVisibilityChanged(double value) => SaveAndPush();
    partial void OnInCloudStructureChanged(double value) => SaveAndPush();
    partial void OnMetarHazeStrengthChanged(double value) => SaveAndPush();
    partial void OnSunFacingCloudSidesChanged(double value) => SaveAndPush();
    partial void OnVariedCloudTopsChanged(double value) => SaveAndPush();

    [RelayCommand]
    private void ApplyPreset(string? presetId)
    {
        _suppressSync = true;
        try
        {
            var t = _service.LoadTunables();
            t.ResetToDefaults();

            switch (presetId?.ToLowerInvariant())
            {
                case "crisp":
                    t.Enabled = true;
                    t.T[3] = 1.8;
                    t.T[4] = 0.25;
                    t.T[6] = 0.02;
                    t.T[10] = 1.6;
                    t.C[16] = 0.55;
                    break;
                case "desert_haze":
                    t.Enabled = true;
                    t.T[1] = 2.4;
                    t.T[3] = 7.5;
                    t.T[4] = 1.4;
                    t.T[6] = 0.22;
                    t.T[10] = 0.75;
                    break;
                case "dramatic_cb":
                    t.Enabled = true;
                    t.C[16] = 0.7;
                    t.C[32] = 1.0;
                    t.C[33] = 12.0;
                    t.C[34] = 0.25;
                    break;
                case "stock_off":
                    t.Enabled = false;
                    t.T[0] = 0.0;
                    t.C[0] = 0.0;
                    break;
                default:
                    break;
            }

            _service.SaveTunables(t);
        }
        finally
        {
            _suppressSync = false;
        }

        RefreshStatus();
        _main.PushAtmosphereModSettingsToSim();
        _main.AppendLog($"[AtmosphereMod] Applied visual preset '{presetId ?? "realistic"}' and synced over CommBus.");
    }

    [RelayCommand(CanExecute = nameof(CanDeploy))]
    private async Task DeployAsync()
    {
        IsDownloading = true;
        DeployButtonText = "Downloading...";
        DeployCommand.NotifyCanExecuteChanged();
        try
        {
            var progress = new Progress<string>(msg => StatusDetails = msg);
            var result = await _service.DownloadAndInstallOfficialAsync(launchInstaller: true, progress: progress);
            _main.AppendLog($"[AtmosphereMod] {result.StatusMessage}");
            if (!result.Success)
            {
                StatusDetails = result.StatusMessage;
            }
        }
        finally
        {
            IsDownloading = false;
            DeployButtonText = "Download Official Mod";
            DeployCommand.NotifyCanExecuteChanged();
            RefreshStatus();
        }
    }

    private bool CanDeploy() => !IsDownloading;

    [RelayCommand]
    private void OpenOfficialReleases()
    {
        try
        {
            Process.Start(new ProcessStartInfo(AtmosphereModService.OfficialReleasesPageUrl) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _main.AppendLog($"[AtmosphereMod] Could not open official releases page: {ex.Message}");
        }
    }

    [RelayCommand]
    private void ResetDefaults()
    {
        var t = _service.LoadTunables();
        t.ResetToDefaults();
        _service.SaveTunables(t);
        RefreshStatus();
        _main.PushAtmosphereModSettingsToSim();
        _main.AppendLog($"[AtmosphereMod] Reset all 55 tunables to v{SkyWeave.Core.SkyWeaveVersion.AtmosphereModVersion} defaults.");
    }

    [RelayCommand]
    private void OpenDataFolder()
    {
        try
        {
            Directory.CreateDirectory(_service.DataFolder);
            Process.Start(new ProcessStartInfo("explorer.exe", _service.DataFolder) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _main.AppendLog($"[AtmosphereMod] Could not open folder: {ex.Message}");
        }
    }
}
