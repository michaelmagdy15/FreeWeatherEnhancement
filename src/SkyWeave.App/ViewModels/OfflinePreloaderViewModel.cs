using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SkyWeave.Core.Models;
using SkyWeave.Core.Services;

namespace SkyWeave.App.ViewModels;

public partial class OfflinePreloaderViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly WeatherEngine _engine;
    private readonly IOfflineWeatherService _offlineService;

    [ObservableProperty]
    private bool _isOfflineMode;

    [ObservableProperty]
    private string _activePackageName = "Live Online Mode (Offline Disabled)";

    [ObservableProperty]
    private string _packageName = "Egypt Regional Weather Pack";

    [ObservableProperty]
    private string _icaoPrefix = "HE";

    [ObservableProperty]
    private double _minLat = 22.0;

    [ObservableProperty]
    private double _maxLat = 32.0;

    [ObservableProperty]
    private double _minLon = 24.5;

    [ObservableProperty]
    private double _maxLon = 37.0;

    [ObservableProperty]
    private bool _isDownloading;

    [ObservableProperty]
    private string _statusMessage = "Download a country or ICAO-prefix weather pack to fly smoothly without internet.";

    public string StorageDirectory => _offlineService.StorageDirectory;

    public ObservableCollection<OfflinePackageSummary> Packages { get; } = new();

    public OfflinePreloaderViewModel(MainViewModel main, WeatherEngine engine, IOfflineWeatherService offlineService)
    {
        _main = main;
        _engine = engine;
        _offlineService = offlineService;
        RefreshPackages();
    }

    [RelayCommand]
    public void RefreshPackages()
    {
        IsOfflineMode = _offlineService.IsOfflineMode;
        ActivePackageName = _offlineService.IsOfflineMode && _offlineService.ActivePackage != null
            ? $"ACTIVE: {_offlineService.ActivePackage.Name} ({_offlineService.ActivePackage.StationCount} stations)"
            : "Live Online Mode (No Offline Pack Active)";

        Packages.Clear();
        foreach (var pkg in _offlineService.ListPackages())
        {
            Packages.Add(pkg);
        }
    }

    [RelayCommand]
    private async Task DownloadEgyptPresetAsync()
    {
        PackageName = "Egypt Aviation Weather Pack";
        IcaoPrefix = "HE";
        MinLat = 22.0; MaxLat = 32.0; MinLon = 24.5; MaxLon = 37.0;
        await CreateAndDownloadPackageAsync("egypt", activate: true);
    }

    [RelayCommand]
    private async Task ApplyRegionQuickPresetAsync(string? region)
    {
        switch (region?.ToUpperInvariant())
        {
            case "EG":
                PackageName = "United Kingdom Weather Pack";
                IcaoPrefix = "EG";
                MinLat = 49.5; MaxLat = 61.0; MinLon = -8.5; MaxLon = 2.0;
                break;
            case "ED":
                PackageName = "Germany Weather Pack";
                IcaoPrefix = "ED";
                MinLat = 47.0; MaxLat = 55.2; MinLon = 5.8; MaxLon = 15.2;
                break;
            case "KJFK":
                PackageName = "US Northeast Corridor Pack";
                IcaoPrefix = "K";
                MinLat = 38.5; MaxLat = 43.0; MinLon = -78.0; MaxLon = -70.0;
                break;
            default:
                PackageName = "Egypt Aviation Weather Pack";
                IcaoPrefix = "HE";
                MinLat = 22.0; MaxLat = 32.0; MinLon = 24.5; MaxLon = 37.0;
                break;
        }
        await CreateAndDownloadPackageAsync(null, activate: true);
    }

    [RelayCommand]
    private async Task CreateCustomPackageAsync()
    {
        await CreateAndDownloadPackageAsync(null, activate: true);
    }

    private async Task CreateAndDownloadPackageAsync(string? preset, bool activate)
    {
        if (IsDownloading) return;
        IsDownloading = true;
        StatusMessage = $"Downloading METAR, TAF & Winds Aloft for '{PackageName}' ({IcaoPrefix}*)...";
        _main.AppendLog($"Offline Preloader: Downloading region '{PackageName}' (prefix '{IcaoPrefix}')...");

        try
        {
            var req = new OfflinePackageCreateRequest
            {
                Preset = preset,
                Name = PackageName.Trim(),
                RegionCode = IcaoPrefix.Trim().ToUpperInvariant(),
                IcaoPrefix = IcaoPrefix.Trim().ToUpperInvariant(),
                MinLatitude = MinLat,
                MaxLatitude = MaxLat,
                MinLongitude = MinLon,
                MaxLongitude = MaxLon,
                ActivateImmediately = activate
            };

            var pkg = await _offlineService.CreatePackageAsync(req);
            if (activate)
            {
                await _engine.SetOfflineModeAsync(true, pkg.Id);
            }
            StatusMessage = $"Ready: {pkg.Name} — {pkg.StationCount} stations, {pkg.WindsGridCount} grid points cached locally.";
            _main.AppendLog($"Offline Preloader: Saved '{pkg.Name}' ({pkg.StationCount} METARs). Offline mode {(activate ? "ACTIVATED" : "saved")}.");
            RefreshPackages();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Download issue ({ex.Message}). Creating synthetic offline baseline...";
            try
            {
                var fallback = _offlineService.CreateSyntheticBaselinePackage(preset ?? "egypt");
                await _offlineService.SavePackageAsync(fallback);
                await _offlineService.ActivatePackageAsync(fallback.Id);
                StatusMessage = $"Synthetic baseline ready: {fallback.Name} ({fallback.StationCount} stations).";
                RefreshPackages();
            }
            catch (Exception inner)
            {
                StatusMessage = $"Failed: {inner.Message}";
            }
        }
        finally
        {
            IsDownloading = false;
        }
    }

    [RelayCommand]
    private async Task ActivatePackageAsync(string? packageId)
    {
        if (string.IsNullOrWhiteSpace(packageId)) return;
        var ok = await _engine.SetOfflineModeAsync(true, packageId);
        RefreshPackages();
        StatusMessage = ok
            ? $"Offline Mode ACTIVE ({ActivePackageName}). Zero live internet traffic required."
            : "Failed to activate package.";
        _main.AppendLog(StatusMessage);
    }

    [RelayCommand]
    private async Task DeactivateOfflineAsync()
    {
        await _engine.SetOfflineModeAsync(false);
        RefreshPackages();
        StatusMessage = "Returned to Live Online Weather Mode.";
        _main.AppendLog("Offline Preloader: Deactivated offline mode, resumed live feeds.");
    }

    [RelayCommand]
    private void DeletePackage(string? packageId)
    {
        if (string.IsNullOrWhiteSpace(packageId)) return;
        _offlineService.DeletePackage(packageId);
        RefreshPackages();
        StatusMessage = "Removed saved offline package.";
    }

    [RelayCommand]
    private void OpenStorageFolder()
    {
        try
        {
            Directory.CreateDirectory(StorageDirectory);
            Process.Start(new ProcessStartInfo("explorer.exe", StorageDirectory) { UseShellExecute = true });
        }
        catch { }
    }
}
