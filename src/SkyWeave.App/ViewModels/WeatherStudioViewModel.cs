using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SkyWeave.Core.Fetchers;
using SkyWeave.Core.Models;
using SkyWeave.Core.Services;

namespace SkyWeave.App.ViewModels;

public partial class WeatherStudioViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly WeatherEngine _engine;
    private readonly ExtremeWeatherHunterService _hunter = new();

    [ObservableProperty]
    private string _activeMode = "LIVE";

    [ObservableProperty]
    private DateTime _historicalDate = DateTime.UtcNow.Date.AddDays(-7);

    [ObservableProperty]
    private int _historicalHourUtc = 12;

    [ObservableProperty]
    private string _studioStatus = "Live multi-model weather injection active.";

    [ObservableProperty]
    private bool _isScanningHunter;

    // Custom Sandbox sliders
    [ObservableProperty]
    private string _customName = "Custom Storm Scenario";

    [ObservableProperty]
    private double _customTempC = 14.0;

    [ObservableProperty]
    private double _customQnhHpa = 1004.0;

    [ObservableProperty]
    private double _customWindDir = 250.0;

    [ObservableProperty]
    private double _customWindSpeedKt = 22.0;

    [ObservableProperty]
    private double _customWindGustKt = 34.0;

    [ObservableProperty]
    private double _customVisibilityM = 4800.0;

    [ObservableProperty]
    private double _customCeilingFt = 1800.0;

    [ObservableProperty]
    private double _customPrecipitation = 0.6;

    [ObservableProperty]
    private double _customThunderstorm = 0.5;

    [ObservableProperty]
    private bool _customInstantTransition = true;

    public ObservableCollection<FamousHistoricalStormPreset> FamousStorms { get; } = new();
    public ObservableCollection<ExtremeWeatherChallenge> ExtremeChallenges { get; } = new();

    public WeatherStudioViewModel(MainViewModel main, WeatherEngine engine)
    {
        _main = main;
        _engine = engine;

        foreach (var storm in _hunter.GetFamousHistoricalStorms())
        {
            FamousStorms.Add(storm);
        }
    }

    public void SyncModeFromEngine()
    {
        if (_engine.IsSandboxMode) ActiveMode = "SANDBOX";
        else if (_engine.IsHistoricalMode) ActiveMode = "HISTORICAL";
        else if (_engine.IsOfflineMode) ActiveMode = "OFFLINE";
        else ActiveMode = "LIVE";
    }

    [RelayCommand]
    private async Task ReturnToLiveAsync()
    {
        await _engine.SetHistoricalModeAsync(false);
        await _engine.SetSandboxModeAsync(false);
        ActiveMode = "LIVE";
        StudioStatus = "Returned to Live real-world multi-model weather.";
        _main.AppendLog("Studio: Switched back to LIVE real-world weather.");
    }

    [RelayCommand]
    private async Task ApplyHistoricalAsync()
    {
        var utc = DateTime.SpecifyKind(HistoricalDate.Date.AddHours(Math.Clamp(HistoricalHourUtc, 0, 23)), DateTimeKind.Utc);
        await _engine.SetHistoricalModeAsync(true, utc);
        ActiveMode = "HISTORICAL";
        StudioStatus = $"ERA5 Historical active: {utc:yyyy-MM-dd HH:mm}Z";
        _main.AppendLog($"Studio: Historical ERA5 active for {utc:yyyy-MM-dd HH:mm}Z");
    }

    [RelayCommand]
    private async Task ApplyFamousStormAsync(FamousHistoricalStormPreset? preset)
    {
        if (preset == null) return;
        HistoricalDate = preset.EventUtc.Date;
        HistoricalHourUtc = preset.EventUtc.Hour;
        await _engine.UpdatePositionAsync(preset.Latitude, preset.Longitude);
        await _engine.SetHistoricalModeAsync(true, preset.EventUtc);
        ActiveMode = "HISTORICAL";
        StudioStatus = $"Loaded historical event: {preset.Title} ({preset.IcaoId})";
        _main.AppendLog($"Studio: Teleported & loaded ERA5 storm '{preset.Title}' ({preset.IcaoId} @ {preset.EventUtc:yyyy-MM-dd HH:mm}Z).");
    }

    [RelayCommand]
    private async Task ScanExtremeWeatherAsync()
    {
        if (IsScanningHunter) return;
        IsScanningHunter = true;
        StudioStatus = "Scanning global aviation hubs for extreme weather...";
        try
        {
            var results = await _hunter.ScanLiveChallengesAsync(_engine.Pipeline.MetarFetcher, _engine.Pipeline.Cache);
            ExtremeChallenges.Clear();
            foreach (var item in results.Take(12))
            {
                ExtremeChallenges.Add(item);
            }
            StudioStatus = $"Hunter scan complete: {ExtremeChallenges.Count} active challenges ranked.";
            _main.AppendLog($"Hunter: Found {ExtremeChallenges.Count} extreme weather airports.");
        }
        catch (Exception ex)
        {
            StudioStatus = $"Hunter scan error: {ex.Message}";
        }
        finally
        {
            IsScanningHunter = false;
        }
    }

    [RelayCommand]
    private async Task FlyChallengeAsync(ExtremeWeatherChallenge? challenge)
    {
        if (challenge == null) return;
        await _engine.SetHistoricalModeAsync(false);
        await _engine.SetSandboxModeAsync(false);
        await _main.SelectAirportAsync(challenge.IcaoId);
        ActiveMode = "LIVE";
        StudioStatus = $"Jumped to {challenge.IcaoId}: {challenge.ChallengeTitle}";
    }

    [RelayCommand]
    private async Task ApplySandboxPresetAsync(string? presetId)
    {
        if (string.IsNullOrWhiteSpace(presetId)) return;
        await _engine.ApplySandboxPresetAsync(presetId);
        ActiveMode = "SANDBOX";
        StudioStatus = $"Sandbox preset active: {presetId}";
        _main.AppendLog($"Studio: Sandbox preset '{presetId}' injected.");
    }

    [RelayCommand]
    private async Task ApplyCustomSandboxAsync()
    {
        var scenario = new SandboxWeatherScenario
        {
            Name = string.IsNullOrWhiteSpace(CustomName) ? "Custom Scenario" : CustomName.Trim(),
            TemperatureCelsius = CustomTempC,
            DewpointCelsius = Math.Min(CustomTempC - 1.0, CustomTempC - 2.0),
            PressureHpa = CustomQnhHpa,
            SurfaceWindDirection = CustomWindDir,
            SurfaceWindSpeedKnots = CustomWindSpeedKt,
            SurfaceWindGustKnots = CustomWindGustKt > CustomWindSpeedKt ? CustomWindGustKt : null,
            VisibilityMeters = CustomVisibilityM,
            Precipitation = CustomPrecipitation > 0.1 ? PrecipitationType.Rain : PrecipitationType.None,
            PrecipitationRateMmHr = CustomPrecipitation * 25.0,
            Thunderstorm = CustomThunderstorm > 0.3,
            CloudDecks =
            {
                new SandboxCloudDeck
                {
                    BaseFeetAgl = CustomCeilingFt,
                    TopFeetAgl = CustomCeilingFt + 4500,
                    CoveragePercent = CustomCeilingFt < 20000 ? 75 : 25,
                    Type = CustomThunderstorm > 0.3 ? CloudType.CB : CloudType.BKN
                }
            },
            InstantTransition = CustomInstantTransition
        };

        await _engine.ApplySandboxScenarioAsync(scenario);
        ActiveMode = "SANDBOX";
        StudioStatus = $"Custom sandbox '{scenario.Name}' active.";
        _main.AppendLog($"Studio: Custom Sandbox '{scenario.Name}' injected.");
    }
}
