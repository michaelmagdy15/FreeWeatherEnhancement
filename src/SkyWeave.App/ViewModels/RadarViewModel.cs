using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using SkyWeave.App.Models;
using SkyWeave.Core.Models;
using SkyWeave.Core.Services;

namespace SkyWeave.App.ViewModels;

public partial class RadarViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly SynopticMapGenerator _synopticGenerator = new();

    [ObservableProperty]
    private string _radarTimestamp = "---";

    [ObservableProperty]
    private bool _radarHasData;

    [ObservableProperty]
    private double _radarFade = 1.0;

    [ObservableProperty]
    private double _selectedRangeNm = 100;

    [ObservableProperty]
    private bool _showRadar = true;

    [ObservableProperty]
    private bool _showMap = true;

    [ObservableProperty]
    private bool _showTraffic = true;

    [ObservableProperty]
    private bool _showVatsim = true;

    [ObservableProperty]
    private bool _showIvao = true;

    [ObservableProperty]
    private bool _showIsobars = true;

    [ObservableProperty]
    private bool _showWindBarbs = true;

    [ObservableProperty]
    private bool _showStations = true;

    [ObservableProperty]
    private bool _showSatellite;

    [ObservableProperty]
    private string _satelliteProvider = "Auto";

    [ObservableProperty]
    private int _activeCycloneCount;

    [ObservableProperty]
    private string _activeCycloneSummary = "No active NHC tropical cyclones";

    public ObservableCollection<RadarTileViewModel> SatelliteTiles { get; } = new();

    public string RangeText => $"Range: {SelectedRangeNm:F0} nm · center at aircraft";

    public ObservableCollection<RadarTileViewModel> MapTiles { get; } = new();
    public ObservableCollection<RadarTileViewModel> RadarTiles { get; } = new();
    public ObservableCollection<OnlineFlightViewModel> OnlineTraffic { get; } = new();
    public ObservableCollection<IsobarLine> Isobars { get; } = new();
    public ObservableCollection<PressureCenter> PressureCenters { get; } = new();
    public ObservableCollection<WindBarb> WindBarbs { get; } = new();

    [ObservableProperty]
    private double _ring25Diameter = 120;

    [ObservableProperty]
    private double _ring25Left = 324;

    [ObservableProperty]
    private double _ring50Diameter = 240;

    [ObservableProperty]
    private double _ring50Left = 264;

    [ObservableProperty]
    private double _ring100Diameter = 480;

    [ObservableProperty]
    private double _ring100Left = 144;

    [ObservableProperty]
    private double _ring250Diameter = 720;

    [ObservableProperty]
    private double _ring250Left = 24;

    // Collins WXR-2100 Airborne Weather Radar & Vertical Weather Profile
    private readonly AirborneWeatherRadarService _wxrService = new();
    private WeatherState? _lastWxrState;
    private double _lastAcLat;
    private double _lastAcLon;
    private double _lastAcAltFt = 10000;
    private double _lastAcHdgDeg;

    [ObservableProperty]
    private double _wxrTiltDegrees;

    [ObservableProperty]
    private double _wxrGainDb;

    [ObservableProperty]
    private AirborneRadarMode _wxrMode = AirborneRadarMode.WxPlusTurb;

    [ObservableProperty]
    private string _wxrTiltAdvisory = "Beam nominal at 0.0° tilt";

    [ObservableProperty]
    private string _wxrMaxReturnLabel = "CLEAR";

    public ObservableCollection<WxrReturnCell> WxrReturnCells { get; } = new();
    public ObservableCollection<VerticalHazardBand> WxrVerticalBands { get; } = new();

    public RadarViewModel(MainViewModel main)
    {
        _main = main;
        UpdateRings();
    }

    partial void OnSelectedRangeNmChanged(double value)
    {
        OnPropertyChanged(nameof(RangeText));
        UpdateRings();
        if (_lastWxrState != null)
        {
            UpdateAirborneRadar(_lastWxrState, _lastAcLat, _lastAcLon, _lastAcAltFt, _lastAcHdgDeg);
        }
        _main.RequestRadarReload();
    }

    partial void OnShowSatelliteChanged(bool value) => _main.RequestRadarReload();
    partial void OnSatelliteProviderChanged(string value) => _main.RequestRadarReload();

    partial void OnWxrTiltDegreesChanged(double value)
    {
        UpdateAirborneRadar(_lastWxrState, _lastAcLat, _lastAcLon, _lastAcAltFt, _lastAcHdgDeg);
    }

    partial void OnWxrGainDbChanged(double value)
    {
        UpdateAirborneRadar(_lastWxrState, _lastAcLat, _lastAcLon, _lastAcAltFt, _lastAcHdgDeg);
    }

    partial void OnWxrModeChanged(AirborneRadarMode value)
    {
        UpdateAirborneRadar(_lastWxrState, _lastAcLat, _lastAcLon, _lastAcAltFt, _lastAcHdgDeg);
    }

    private void UpdateRings()
    {
        const double canvasSize = 768.0;
        var half = canvasSize / 2.0;
        var maxRange = Math.Max(25.0, SelectedRangeNm);
        double pxPerNm = (half - 24.0) / maxRange;

        void SetRing(double nm, out double diam, out double left)
        {
            diam = Math.Clamp(nm * 2.0 * pxPerNm, 16.0, canvasSize * 2.5);
            left = half - diam / 2.0;
        }

        SetRing(Math.Max(5, SelectedRangeNm * 0.25), out var d25, out var l25);
        SetRing(Math.Max(10, SelectedRangeNm * 0.50), out var d50, out var l50);
        SetRing(Math.Max(20, SelectedRangeNm * 0.75), out var d100, out var l100);
        SetRing(SelectedRangeNm, out var d250, out var l250);

        Ring25Diameter = d25; Ring25Left = l25;
        Ring50Diameter = d50; Ring50Left = l50;
        Ring100Diameter = d100; Ring100Left = l100;
        Ring250Diameter = d250; Ring250Left = l250;
    }

    [RelayCommand]
    private async Task SelectAirportAsync(string? icao)
    {
        if (!string.IsNullOrWhiteSpace(icao))
            await _main.SelectAirportAsync(icao);
    }

    [RelayCommand]
    private void SetWxrMode(string? modeName)
    {
        WxrMode = modeName?.ToUpperInvariant() switch
        {
            "WX" => AirborneRadarMode.Wx,
            "TURB" => AirborneRadarMode.TurbOnly,
            _ => AirborneRadarMode.WxPlusTurb
        };
    }

    public void UpdateAirborneRadar(WeatherState? state, double acLat, double acLon, double acAltFt, double acHdgDeg)
    {
        _lastWxrState = state;
        _lastAcLat = acLat;
        _lastAcLon = acLon;
        _lastAcAltFt = acAltFt;
        _lastAcHdgDeg = acHdgDeg;

        var scan = _wxrService.ComputeRadarScan(
            state,
            acLat,
            acLon,
            acAltFt,
            acHdgDeg,
            WxrTiltDegrees,
            SelectedRangeNm,
            WxrGainDb,
            WxrMode);

        WxrTiltAdvisory = scan.TiltAdvisory;
        WxrMaxReturnLabel = scan.MaxReturnColorCode switch
        {
            4 => "TURB ALERT",
            3 => "HEAVY (RED)",
            2 => "MODERATE (YEL)",
            1 => "LIGHT (GRN)",
            _ => "CLEAR"
        };

        WxrReturnCells.Clear();
        const double scopeCenterX = 160.0;
        const double scopeOriginY = 210.0;
        const double scopeRadius = 185.0;
        var maxRange = Math.Max(25.0, SelectedRangeNm);

        foreach (var bin in scan.SweepBins)
        {
            if (bin.ColorCode <= 0) continue;
            var r = Math.Clamp(bin.RangeNm / maxRange, 0.0, 1.0) * scopeRadius;
            var rad = bin.AzimuthOffsetDegrees * Math.PI / 180.0;
            var x = scopeCenterX + r * Math.Sin(rad) - 4.0;
            var y = scopeOriginY - r * Math.Cos(rad) - 4.0;
            var color = bin.ColorCode switch
            {
                4 => "#D946EF",
                3 => "#EF4444",
                2 => "#F59E0B",
                _ => "#22C55E"
            };
            WxrReturnCells.Add(new WxrReturnCell(x, y, color, $"{bin.ReflectivityDbz:F0} dBZ"));
        }

        WxrVerticalBands.Clear();
        foreach (var col in scan.VerticalProfile.Take(4))
        {
            foreach (var band in col.Bands)
                WxrVerticalBands.Add(band);
        }
    }

    [RelayCommand]
    private void SetRange(object? param)
    {
        if (param is double d)
        {
            SelectedRangeNm = d;
        }
        else if (param is string s && double.TryParse(s, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
        {
            SelectedRangeNm = parsed;
        }
    }

    [RelayCommand]
    private void ToggleLayer(string layerName)
    {
        switch (layerName?.ToUpperInvariant())
        {
            case "MAP":
                ShowMap = !ShowMap;
                break;
            case "RADAR":
                ShowRadar = !ShowRadar;
                break;
            case "TRAFFIC":
                ShowTraffic = !ShowTraffic;
                break;
            case "VATSIM":
                ShowVatsim = !ShowVatsim;
                break;
            case "IVAO":
                ShowIvao = !ShowIvao;
                break;
            case "ISOBARS":
                ShowIsobars = !ShowIsobars;
                break;
            case "WINDS":
                ShowWindBarbs = !ShowWindBarbs;
                break;
            case "STATIONS":
                ShowStations = !ShowStations;
                break;
        }
    }

    public void UpdateSynoptic(WeatherState state, IReadOnlyList<AirportData>? nearbyStations)
    {
        var data = _synopticGenerator.Generate(
            state.Latitude,
            state.Longitude,
            state.AltimeterHpa,
            state.WindDirectionDegrees,
            state.WindSpeedKnots,
            nearbyStations,
            SelectedRangeNm,
            768.0,
            768.0);

        Isobars.Clear();
        foreach (var iso in data.Isobars)
        {
            Isobars.Add(iso);
        }

        PressureCenters.Clear();
        foreach (var c in data.Centers)
        {
            PressureCenters.Add(c);
        }

        WindBarbs.Clear();
        foreach (var barb in data.Barbs)
        {
            WindBarbs.Add(barb);
        }
    }
}

public sealed record WxrReturnCell(double X, double Y, string FillHex, string Tooltip);
