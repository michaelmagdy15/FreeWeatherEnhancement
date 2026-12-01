using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SkyWeave.Core.Fetchers;
using SkyWeave.Core.Models;
using SkyWeave.Core.Services;

namespace SkyWeave.App.ViewModels;

public class SimBriefWaypointViewModel
{
    public string Identifier { get; set; } = string.Empty;
    public string Altitude { get; set; } = string.Empty;
    public string Wind { get; set; } = string.Empty;
    public string Temperature { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
}

public partial class FlightPlanViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly WeatherEngine _weatherEngine;
    private SimBriefPlan? _currentPlan;

    [ObservableProperty]
    private string _pilotId = string.Empty;

    [ObservableProperty]
    private string _manualOriginIcao = string.Empty;

    [ObservableProperty]
    private string _manualDestinationIcao = string.Empty;

    [ObservableProperty]
    private string _manualAlternateIcao = string.Empty;

    [ObservableProperty]
    private double _manualCruiseAltitudeFt = 32000;

    [ObservableProperty]
    private string _manualIntermediateWaypoints = string.Empty;

    [ObservableProperty]
    private bool _routeAutoRefreshEnabled = true;

    [ObservableProperty]
    private int _routeRefreshIntervalMinutes = 20;

    [ObservableProperty]
    private string _routeRefreshStatusText = "Route weather auto-sync ready (every 20 min)";

    [ObservableProperty]
    private string _originWeatherPill = "DEP: ---";

    [ObservableProperty]
    private string _destinationWeatherPill = "ARR: ---";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _hasPlan;

    [ObservableProperty]
    private string _statusMessage = "Enter SimBrief Pilot ID or Username to import latest OFP.";

    [ObservableProperty]
    private string _flightNumber = "---";

    [ObservableProperty]
    private string _origin = "----";

    [ObservableProperty]
    private string _destination = "----";

    [ObservableProperty]
    private string _alternate = "----";

    [ObservableProperty]
    private string _aircraftType = "----";

    [ObservableProperty]
    private string _cruiseAltitude = "---";

    [ObservableProperty]
    private string _ete = "---";

    [ObservableProperty]
    private string _routeString = "No active flight plan route";

    [ObservableProperty]
    private string _skyAnchorPhaseText = "EN-ROUTE";

    [ObservableProperty]
    private string _skyAnchorDistanceText = "---";

    [ObservableProperty]
    private bool _isSkyAnchorFrozen;

    [ObservableProperty]
    private string _exportStatusMessage = string.Empty;

    [ObservableProperty]
    private string _airacCycle = "---";

    [ObservableProperty]
    private string _navigraphAirac = "Navigraph AIRAC";

    [ObservableProperty]
    private string _chartProvider = "Airmate";

    [ObservableProperty]
    private string _chartsStatusMessage = string.Empty;

    public ObservableCollection<SimBriefWaypointViewModel> Waypoints { get; } = new();

    public SimBriefPlan? CurrentPlan => _currentPlan;

    private bool _suppressRouteSync;

    public FlightPlanViewModel(MainViewModel main, WeatherEngine weatherEngine)
    {
        _main = main;
        _weatherEngine = weatherEngine;
        _weatherEngine.RouteWeatherRefreshed += OnEngineRouteWeatherRefreshed;
    }

    partial void OnRouteAutoRefreshEnabledChanged(bool value)
    {
        if (_suppressRouteSync) return;
        _weatherEngine.SetRouteAutoRefreshEnabled(value);
        UpdateRouteRefreshLabels(_weatherEngine.LastRouteWeatherSummary);
        _main.SaveSettings();
    }

    partial void OnRouteRefreshIntervalMinutesChanged(int value)
    {
        if (_suppressRouteSync) return;
        var clamped = Math.Clamp(value, 5, 120);
        if (clamped != value)
        {
            _suppressRouteSync = true;
            RouteRefreshIntervalMinutes = clamped;
            _suppressRouteSync = false;
        }
        _weatherEngine.SetRouteRefreshIntervalMinutes(clamped);
        UpdateRouteRefreshLabels(_weatherEngine.LastRouteWeatherSummary);
        _main.SaveSettings();
    }

    private void OnEngineRouteWeatherRefreshed(object? sender, RouteWeatherRefreshSummary summary)
    {
        if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
        {
            Application.Current.Dispatcher.Invoke(() => OnEngineRouteWeatherRefreshed(sender, summary));
            return;
        }

        if (_currentPlan != null &&
            string.Equals(_currentPlan.Origin, summary.Origin, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(_currentPlan.Destination, summary.Destination, StringComparison.OrdinalIgnoreCase))
        {
            SyncWaypointsFromPlan(_currentPlan);
        }

        UpdateRouteRefreshLabels(summary);
        _main.AppendLog(
            $"[RouteWx] {summary.Origin} -> {summary.Destination} updated (#{summary.RefreshCount}, {summary.WaypointsUpdated} wpts, {summary.CloudLayersFound} cloud layers, avg HW {summary.AverageHeadwindKt:+0;-0;0} kt)");
    }

    private void UpdateRouteRefreshLabels(RouteWeatherRefreshSummary? summary)
    {
        var mins = Math.Clamp(RouteRefreshIntervalMinutes, 5, 120);
        if (summary != null)
        {
            OriginWeatherPill = summary.OriginSummary;
            DestinationWeatherPill = summary.DestinationSummary;
            var nextText = summary.NextRefreshUtc.HasValue && RouteAutoRefreshEnabled
                ? $"Next sync {summary.NextRefreshUtc.Value:HH:mm}Z (every {mins}m)"
                : "Auto-sync paused";
            RouteRefreshStatusText = $"Synced {summary.RefreshedUtc:HH:mm}Z · {summary.CloudLayersFound} cloud layers · {nextText}";
        }
        else
        {
            RouteRefreshStatusText = RouteAutoRefreshEnabled
                ? $"Route weather auto-sync ready (every {mins} min)"
                : "Route auto-sync disabled";
        }
    }

    private void SyncWaypointsFromPlan(SimBriefPlan plan)
    {
        Waypoints.Clear();
        foreach (var wp in plan.Waypoints)
        {
            var fl = wp.AltitudeFt > 0 ? $"FL{wp.AltitudeFt / 100:000}" : CruiseAltitude;
            Waypoints.Add(new SimBriefWaypointViewModel
            {
                Identifier = wp.Identifier,
                Altitude = fl,
                Wind = $"{wp.WindDirection:000}° / {wp.WindSpeedKt:0} kt",
                Temperature = $"{wp.TemperatureC:+0;-0;0}°C",
                Stage = wp.Stage.ToString()
            });
        }
    }

    public void LoadFromPlan(SimBriefPlan plan)
    {
        if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
        {
            Application.Current.Dispatcher.Invoke(() => LoadFromPlan(plan));
            return;
        }

        _currentPlan = plan;
        HasPlan = true;
        FlightNumber = string.IsNullOrWhiteSpace(plan.FlightNumber) ? "SIM001" : plan.FlightNumber;
        Origin = plan.Origin;
        Destination = plan.Destination;
        Alternate = string.IsNullOrWhiteSpace(plan.Alternate) ? "NONE" : plan.Alternate;
        AircraftType = string.IsNullOrWhiteSpace(plan.AircraftType) ? "B738" : plan.AircraftType;
        CruiseAltitude = $"FL{plan.CruiseAltitudeFt / 100.0:000} ({plan.CruiseAltitudeFt:F0} ft)";
        
        var hours = (int)(plan.EstimatedTimeEnrouteMinutes / 60);
        var mins = (int)(plan.EstimatedTimeEnrouteMinutes % 60);
        Ete = $"{hours:D2}h {mins:D2}m";
        
        RouteString = string.IsNullOrWhiteSpace(plan.RouteString) ? $"{plan.Origin} DCT {plan.Destination}" : plan.RouteString;
        AiracCycle = string.IsNullOrWhiteSpace(plan.AiracCycle) ? "---" : plan.AiracCycle;
        NavigraphAirac = string.IsNullOrWhiteSpace(plan.NavigraphAirac) ? "Navigraph AIRAC" : plan.NavigraphAirac;

        SyncWaypointsFromPlan(plan);

        // Prime the Sky Anchor corridor & start periodic route refresh loop without double-restarting if already set
        if (!ReferenceEquals(_weatherEngine.AnchorManager.FlightPlan, plan))
        {
            _weatherEngine.SetFlightPlan(plan);
        }
        StatusMessage = $"Route active: {plan.Origin} -> {plan.Destination} ({plan.Waypoints.Count} waypoints)";
        UpdateAnchorTelemetry();
    }

    [RelayCommand]
    public async Task SetManualPlanAsync()
    {
        var originClean = ManualOriginIcao?.Trim().ToUpperInvariant() ?? string.Empty;
        var destClean = ManualDestinationIcao?.Trim().ToUpperInvariant() ?? string.Empty;
        if (originClean.Length < 3 || destClean.Length < 3)
        {
            StatusMessage = "Enter valid From (Origin) and To (Destination) ICAO codes (e.g. HECA and HEGN).";
            return;
        }

        try
        {
            IsLoading = true;
            var mins = Math.Clamp(RouteRefreshIntervalMinutes, 5, 120);
            _weatherEngine.SetRouteAutoRefreshEnabled(RouteAutoRefreshEnabled);
            _weatherEngine.SetRouteRefreshIntervalMinutes(mins);
            StatusMessage = $"Building manual route {originClean} -> {destClean} & fetching route weather...";

            var req = new ManualFlightPlanRequest(
                originClean,
                destClean,
                ManualCruiseAltitudeFt,
                ManualAlternateIcao,
                "MANUAL",
                ManualIntermediateWaypoints);

            var (ok, plan, summary, error) = await _weatherEngine.SetManualFlightPlanAsync(req);
            if (!ok || plan == null)
            {
                StatusMessage = error ?? $"Could not build manual route {originClean} -> {destClean}.";
                return;
            }

            LoadFromPlan(plan);
            UpdateRouteRefreshLabels(summary);
            _main.SaveSettings();
            _main.AppendLog($"[FlightPlan] Manual route set: {plan.Origin} -> {plan.Destination} @ FL{plan.CruiseAltitudeFt / 100.0:000} (auto-update every {mins}m).");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Manual route error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    public async Task RefreshRouteWeatherNowAsync()
    {
        if (_currentPlan == null)
        {
            StatusMessage = "Set a manual From -> To route or fetch a SimBrief OFP first.";
            return;
        }

        try
        {
            IsLoading = true;
            StatusMessage = $"Updating live weather along {_currentPlan.Origin} -> {_currentPlan.Destination}...";
            var summary = await _weatherEngine.RefreshActiveRouteWeatherAsync();
            if (summary != null)
            {
                StatusMessage = $"Route weather updated for {_currentPlan.Origin} -> {_currentPlan.Destination} ({summary.WaypointsUpdated} waypoints).";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Route weather refresh failed: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    public void ClearPlan()
    {
        _weatherEngine.ClearFlightPlan();
        _currentPlan = null;
        HasPlan = false;
        FlightNumber = "---";
        Origin = "----";
        Destination = "----";
        Alternate = "----";
        AircraftType = "----";
        CruiseAltitude = "---";
        Ete = "---";
        AiracCycle = "---";
        RouteString = "No active flight plan route";
        OriginWeatherPill = "DEP: ---";
        DestinationWeatherPill = "ARR: ---";
        Waypoints.Clear();
        UpdateAnchorTelemetry();
        UpdateRouteRefreshLabels(null);
        StatusMessage = "Flight plan cleared.";
    }

    public void UpdateAnchorTelemetry()
    {
        var anchor = _weatherEngine.CurrentAnchorState;
        SkyAnchorPhaseText = anchor.Phase switch
        {
            SkyAnchorPhase.DepartureHold => $"DEP HOLD: {anchor.ActiveAnchorIcao ?? Origin}",
            SkyAnchorPhase.ArrivalHold => $"ARR HOLD: {anchor.ActiveAnchorIcao ?? Destination}",
            SkyAnchorPhase.FinalFreeze => "FINAL FREEZE (SHORT FINAL)",
            SkyAnchorPhase.ManualFreeze => "MANUAL HOLD FROZEN",
            _ => "CORRIDOR: EN-ROUTE"
        };

        IsSkyAnchorFrozen = anchor.IsFrozen;

        if (anchor.DistanceToDestinationNm.HasValue && anchor.DistanceToDestinationNm.Value < 300.0)
        {
            SkyAnchorDistanceText = $"{anchor.DistanceToDestinationNm.Value:F1} NM to {Destination}";
        }
        else if (anchor.DistanceToOriginNm.HasValue)
        {
            SkyAnchorDistanceText = $"{anchor.DistanceToOriginNm.Value:F1} NM from {Origin}";
        }
        else
        {
            SkyAnchorDistanceText = "En-route tracking";
        }
    }

    [RelayCommand]
    public async Task FetchPlanAsync()
    {
        if (string.IsNullOrWhiteSpace(PilotId))
        {
            StatusMessage = "Please enter a valid SimBrief Pilot ID or username.";
            return;
        }

        try
        {
            IsLoading = true;
            StatusMessage = $"Fetching OFP from SimBrief for {PilotId.Trim()}...";

            using var fetcher = new SimBriefFetcher();
            var plan = await fetcher.FetchPlanAsync(PilotId.Trim());

            if (plan != null && !string.IsNullOrWhiteSpace(plan.Origin) && !string.IsNullOrWhiteSpace(plan.Destination))
            {
                LoadFromPlan(plan);
                StatusMessage = $"OFP successfully loaded for {plan.FlightNumber} ({plan.Origin} ➔ {plan.Destination})";
                _main.SaveSettings();
            }
            else
            {
                StatusMessage = "No recent operational flight plan found on SimBrief. Generate a flight plan on SimBrief first.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"SimBrief fetch error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    public void ExportPmdg()
    {
        if (_currentPlan == null)
        {
            ExportStatusMessage = "No active flight plan to export.";
            return;
        }

        try
        {
            var exportDir = GetDefaultExportDirectory();
            var savedPath = FmcWindExporter.WritePmdgWindFile(_currentPlan, exportDir);
            ExportStatusMessage = $"PMDG .wx saved: {Path.GetFileName(savedPath)}";
            
            // Also attempt to copy to clipboard for convenience
            var content = FmcWindExporter.GeneratePmdgWindFile(_currentPlan);
            try { Clipboard.SetText(content); } catch { /* ignore */ }
        }
        catch (Exception ex)
        {
            ExportStatusMessage = $"PMDG export failed: {ex.Message}";
        }
    }

    [RelayCommand]
    public void ExportFenix()
    {
        if (_currentPlan == null)
        {
            ExportStatusMessage = "No active flight plan to export.";
            return;
        }

        try
        {
            var exportDir = GetDefaultExportDirectory();
            var json = FmcWindExporter.GenerateFenixJson(_currentPlan);
            var filePath = Path.Combine(exportDir, $"{_currentPlan.Origin}{_currentPlan.Destination}01_fenix.json");
            File.WriteAllText(filePath, json);
            ExportStatusMessage = $"Fenix JSON saved: {Path.GetFileName(filePath)}";
            try { Clipboard.SetText(json); } catch { /* ignore */ }
        }
        catch (Exception ex)
        {
            ExportStatusMessage = $"Fenix export failed: {ex.Message}";
        }
    }

    [RelayCommand]
    public void ExportCsv()
    {
        if (_currentPlan == null)
        {
            ExportStatusMessage = "No active flight plan to export.";
            return;
        }

        try
        {
            var exportDir = GetDefaultExportDirectory();
            var csv = FmcWindExporter.GenerateCsv(_currentPlan);
            var filePath = Path.Combine(exportDir, $"{_currentPlan.Origin}{_currentPlan.Destination}_winds.csv");
            File.WriteAllText(filePath, csv);
            ExportStatusMessage = $"Winds CSV saved: {Path.GetFileName(filePath)}";
            try { Clipboard.SetText(csv); } catch { /* ignore */ }
        }
        catch (Exception ex)
        {
            ExportStatusMessage = $"CSV export failed: {ex.Message}";
        }
    }

    [RelayCommand]
    public void CopyRoute()
    {
        if (string.IsNullOrWhiteSpace(RouteString) || RouteString == "No active flight plan route")
        {
            ExportStatusMessage = "No active route to copy.";
            return;
        }

        try
        {
            Clipboard.SetText(RouteString);
            ExportStatusMessage = "Route string copied to clipboard!";
        }
        catch (Exception ex)
        {
            ExportStatusMessage = $"Failed to copy route: {ex.Message}";
        }
    }

    [RelayCommand]
    public void OpenOriginCharts()
    {
        OpenChartsForAirport(Origin);
    }

    [RelayCommand]
    public void OpenDestinationCharts()
    {
        OpenChartsForAirport(Destination);
    }

    [RelayCommand]
    public void OpenAlternateCharts()
    {
        if (!string.IsNullOrWhiteSpace(Alternate) && Alternate != "NONE" && Alternate != "----")
        {
            OpenChartsForAirport(Alternate);
        }
        else
        {
            ChartsStatusMessage = "No alternate airport specified in active flight plan.";
        }
    }

    [RelayCommand]
    public void OpenAirmateDirect(string? icao)
    {
        var target = !string.IsNullOrWhiteSpace(icao) ? icao : (!string.IsNullOrWhiteSpace(Destination) && Destination != "----" ? Destination : Origin);
        var url = AirmateChartService.GetAirmateAirportUrl(target);
        LaunchUrl(url, $"Opened Airmate free AIP charts for {target}");
    }

    [RelayCommand]
    public void OpenChartFoxDirect(string? icao)
    {
        var target = !string.IsNullOrWhiteSpace(icao) ? icao : (!string.IsNullOrWhiteSpace(Destination) && Destination != "----" ? Destination : Origin);
        var url = AirmateChartService.GetChartFoxAirportUrl(target);
        LaunchUrl(url, $"Opened ChartFox free charts for {target}");
    }

    [RelayCommand]
    public void OpenMsfsPlanner()
    {
        LaunchUrl(AirmateChartService.MsfsPlannerUrl, "Opened MSFS 2024 Web Flight Planner in browser.");
    }

    public void OpenChartsForAirport(string? icao)
    {
        if (string.IsNullOrWhiteSpace(icao) || icao == "----")
        {
            ChartsStatusMessage = "No airport specified. Load an OFP or enter an ICAO.";
            return;
        }

        var url = AirmateChartService.GetPrimaryChartUrl(icao, ChartProvider);
        var providerLabel = ChartProvider == "Navigraph" ? "Navigraph" : "Airmate (Free AIP)";
        LaunchUrl(url, $"Opened {providerLabel} charts for {icao.ToUpperInvariant()}");
    }

    private void LaunchUrl(string url, string successMessage)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
            ChartsStatusMessage = successMessage;
            ExportStatusMessage = successMessage;
            _main.AppendLog($"[Charts] {successMessage} ({url})");
        }
        catch (Exception ex)
        {
            ChartsStatusMessage = $"Failed to open charts: {ex.Message}";
            ExportStatusMessage = ChartsStatusMessage;
            _main.AppendLog($"[Charts] Error: {ex.Message}");
        }
    }

    [RelayCommand]
    public void OpenNavigraphCharts()
    {
        try
        {
            var targetIcao = !string.IsNullOrWhiteSpace(Destination) && Destination != "----" ? Destination : Origin;
            var url = !string.IsNullOrWhiteSpace(targetIcao) && targetIcao != "----"
                ? $"{AirmateChartService.NavigraphBaseUrl}{targetIcao.ToUpperInvariant()}"
                : "https://charts.navigraph.com/";

            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
            ExportStatusMessage = $"Navigraph Charts opened ({targetIcao}).";
        }
        catch (Exception ex)
        {
            ExportStatusMessage = $"Failed to open Navigraph Charts: {ex.Message}";
        }
    }

    [RelayCommand]
    public void OpenDispatchBriefing()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "http://127.0.0.1:54170/briefing",
                UseShellExecute = true
            });
            ExportStatusMessage = "Dispatch Weather Briefing opened in browser.";
        }
        catch (Exception ex)
        {
            ExportStatusMessage = $"Failed to open briefing: {ex.Message}";
        }
    }

    private static string GetDefaultExportDirectory()
    {
        var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var dir = Path.Combine(docs, "SkyWeave", "WX");
        Directory.CreateDirectory(dir);
        return dir;
    }
}
