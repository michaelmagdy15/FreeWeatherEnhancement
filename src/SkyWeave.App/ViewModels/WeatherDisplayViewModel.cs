using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using SkyWeave.Core.Models;
using System.Linq;
using System;
using SkyWeave.App.Models;

namespace SkyWeave.App.ViewModels;

public partial class WeatherDisplayViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _stationId = "---";

    [ObservableProperty]
    private string _temperature = "--°C";

    [ObservableProperty]
    private string _dewpoint = "--°C";

    [ObservableProperty]
    private string _wind = "---";

    [ObservableProperty]
    private string _visibility = "---";

    [ObservableProperty]
    private string _altimeter = "---";

    [ObservableProperty]
    private string _flightCategory = "---";

    [ObservableProperty]
    private string _freezingLevel = "---";

    [ObservableProperty]
    private string _ceiling = "---";

    [ObservableProperty]
    private string _icingIndex = "---";

    [ObservableProperty]
    private string _turbulenceIndex = "---";

    [ObservableProperty]
    private string _thunderstormIntensity = "---";

    [ObservableProperty]
    private string _precipitation = "---";

    [ObservableProperty]
    private string _humidity = "---";

    [ObservableProperty]
    private string _aerosolDensity = "---";

    [ObservableProperty]
    private string _lightningCount = "---";

    [ObservableProperty]
    private string _closestStrike = "---";

    [ObservableProperty]
    private string _stormCellCount = "---";

    [ObservableProperty]
    private string _rawMetar = "---";

    [ObservableProperty]
    private string _sourceModel = "---";

    [ObservableProperty]
    private string _dataAge = "---";

    [ObservableProperty]
    private string _capeValue = "---";

    [ObservableProperty]
    private string _liftedIndexValue = "---";

    [ObservableProperty]
    private bool _hasAtis;

    [ObservableProperty]
    private string _atisLetter = "";

    [ObservableProperty]
    private string _atisBadgeText = "";

    [ObservableProperty]
    private string _atisSummaryText = "---";

    [ObservableProperty]
    private string _atisRawText = "";

    [ObservableProperty]
    private string _structuralIceDisplay = "0.0% (CLEAR)";

    [ObservableProperty]
    private string _spatialBlendDisplay = "Awaiting Station Lock";

    [ObservableProperty]
    private string _flightWatchTranscript = "122.00 MHz FLIGHT WATCH STANDING BY";

    [ObservableProperty]
    private bool _hasRunwayReport;

    [ObservableProperty]
    private string _recommendedRunway = "---";

    [ObservableProperty]
    private string _runwayBadgeText = "";

    [ObservableProperty]
    private string _runwaySummaryText = "---";

    [ObservableProperty]
    private string _runwayAdvisoryText = "";

    private WeatherState? _lastState;
    private string _tempUnit = "C";
    private string _pressureUnit = "hPa";
    private string _windUnit = "kt";

    [ObservableProperty]
    private double _icingScore;

    [ObservableProperty]
    private double _turbulenceScore;

    [ObservableProperty]
    private double _stormScore;

    [ObservableProperty]
    private double _windDirectionRaw;

    [ObservableProperty]
    private string _windGustDisplay = string.Empty;

    [ObservableProperty]
    private string _visibilityKmDisplay = "---";

    [ObservableProperty]
    private string _stationNameDisplay = string.Empty;

    [ObservableProperty]
    private string _runwayCrosswindDisplay = "";

    [ObservableProperty]
    private string _runwayHeadwindDisplay = "";

    public ObservableCollection<CloudLayerViewModel> CloudLayers { get; } = new();
    public ObservableCollection<WindLayerViewModel> WindLayers { get; } = new();
    public ObservableCollection<LightningViewModel> LightningStrikes { get; } = new();
    public ObservableCollection<StormCellViewModel> StormCells { get; } = new();
    public ObservableCollection<IcingLayerViewModel> IcingLayers { get; } = new();
    public ObservableCollection<TurbulenceLayerViewModel> TurbulenceLayers { get; } = new();
    public ObservableCollection<HazardViewModel> Hazards { get; } = new();
    public ObservableCollection<RunwayAnalysisViewModel> Runways { get; } = new();

    public void ReapplyUnits(string temperatureUnit, string pressureUnit, string windSpeedUnit)
    {
        _tempUnit = string.IsNullOrWhiteSpace(temperatureUnit) ? "C" : temperatureUnit;
        _pressureUnit = string.IsNullOrWhiteSpace(pressureUnit) ? "hPa" : pressureUnit;
        _windUnit = string.IsNullOrWhiteSpace(windSpeedUnit) ? "kt" : windSpeedUnit;
        if (_lastState != null)
        {
            ApplyFormattedMetrics(_lastState);
        }
    }

    private void ApplyFormattedMetrics(WeatherState state)
    {
        if (string.Equals(_tempUnit, "F", StringComparison.OrdinalIgnoreCase))
        {
            Temperature = $"{state.TemperatureCelsius * 9.0 / 5.0 + 32.0:F1}°F";
            Dewpoint = $"{state.DewpointCelsius * 9.0 / 5.0 + 32.0:F1}°F";
        }
        else
        {
            Temperature = $"{state.TemperatureCelsius:F1}°C";
            Dewpoint = $"{state.DewpointCelsius:F1}°C";
        }

        double speedConv = _windUnit.ToLowerInvariant() switch
        {
            "m/s" => 0.514444,
            "km/h" => 1.852,
            _ => 1.0
        };
        var windVal = state.WindSpeedKnots * speedConv;
        var gustText = state.WindGustKnots.HasValue
            ? $" G{state.WindGustKnots.Value * speedConv:F0}"
            : string.Empty;
        WindDirectionRaw = state.WindDirectionDegrees;
        WindGustDisplay = gustText.Trim();
        Wind = $"{state.WindDirectionDegrees:000}° / {windVal:F0}{gustText} {_windUnit}";

        Altimeter = string.Equals(_pressureUnit, "inHg", StringComparison.OrdinalIgnoreCase)
            ? $"{state.AltimeterHpa * 0.029529983:F2} inHg"
            : $"{state.AltimeterHpa:F1} hPa";
    }

    public void UpdateRadarDetails(IReadOnlyList<LightningStrike>? strikes, IReadOnlyList<StormCell>? cells)
    {
        LightningStrikes.Clear();
        if (strikes != null)
        {
            foreach (var strike in strikes)
            {
                LightningStrikes.Add(new LightningViewModel
                {
                    Latitude = $"{strike.Latitude:F2}°",
                    Longitude = $"{strike.Longitude:F2}°",
                    Distance = $"{strike.DistanceNm:F1} NM",
                    Time = $"{strike.Timestamp:HH:mm:ss}Z"
                });
            }
        }

        StormCells.Clear();
        if (cells != null)
        {
            foreach (var cell in cells)
            {
                StormCells.Add(new StormCellViewModel
                {
                    Latitude = $"{cell.Latitude:F2}°",
                    Longitude = $"{cell.Longitude:F2}°",
                    Intensity = $"{cell.Intensity:P0}",
                    Type = cell.Type.ToString(),
                    Strikes = $"{cell.NearbyStrikes.Count} / FL{cell.AltitudeFeet / 100.0:000}"
                });
            }
        }
    }

    public void Update(WeatherState state, int lightningCount, string closestStrike, int stormCellCount)
    {
        _lastState = state;
        StationId = state.StationId;
        ApplyFormattedMetrics(state);
        Visibility = state.VisibilityMeters >= 9999 ? "10+ SM" : $"{state.VisibilityMeters / 1609.344:F1} SM";
        VisibilityKmDisplay = state.VisibilityMeters >= 9999 ? "10+ km" : $"{state.VisibilityMeters / 1000.0:F1} km";
        FlightCategory = string.IsNullOrWhiteSpace(state.FlightCategory) ? "VFR" : state.FlightCategory;
        FreezingLevel = $"{state.FreezingLevelFeet:F0} ft";
        Ceiling = state.CeilingFeet >= 50000 ? "Unlimited (CLR)" : $"{state.CeilingFeet:F0} ft";
        IcingScore = Math.Clamp(state.IcingIndex, 0.0, 1.0);
        TurbulenceScore = Math.Clamp(state.TurbulenceIndex, 0.0, 1.0);
        StormScore = Math.Clamp(state.ThunderstormIntensity, 0.0, 1.0);
        IcingIndex = $"{IcingScore:P0}";
        TurbulenceIndex = $"{TurbulenceScore:P0}";
        ThunderstormIntensity = $"{StormScore:P0}";
        Precipitation = state.PrecipitationRate > 0 ? $"{state.PrecipitationRate:F1} mm/hr" : "None";
        Humidity = $"{state.HumidityPercent:F0}%";
        AerosolDensity = $"{state.AerosolDensity:P0}";
        RawMetar = !string.IsNullOrWhiteSpace(state.RawMetar)
            ? state.RawMetar
            : $"{state.StationId} {state.ObservationTime:ddHHmm}Z {state.WindDirectionDegrees:000}{state.WindSpeedKnots:00}KT";
        SourceModel = state.SourceModelName;
        DataAge = $"{(int)Math.Max(0, state.DataAgeMinutes)} min";
        CapeValue = state.ConvectiveAvailablePotentialEnergy is double c ? $"{c:F0} J/kg" : "---";
        LiftedIndexValue = state.LiftedIndex is double li ? $"{li:F1}" : "---";
        StructuralIceDisplay = state.StructuralIcePercent is double icePct
            ? (icePct >= 1.0 ? $"{icePct:F1}% (ICE ACCUMULATION)" : $"{icePct:F1}% (CLEAR)")
            : "0.0% (CLEAR)";
        SpatialBlendDisplay = !string.IsNullOrWhiteSpace(state.SpatialBlendSummary)
            ? state.SpatialBlendSummary
            : $"Station-locked {state.StationId}";

        LightningCount = lightningCount.ToString();
        ClosestStrike = closestStrike;
        StormCellCount = stormCellCount.ToString();

        if (state.Atis != null && (!string.IsNullOrEmpty(state.Atis.AtisLetter) || state.Atis.AltimeterHpa.HasValue || !string.IsNullOrEmpty(state.Atis.RunwayInUse)))
        {
            HasAtis = true;
            AtisLetter = state.Atis.AtisLetter;
            AtisBadgeText = !string.IsNullOrEmpty(state.Atis.AtisLetter) ? $"ATIS {state.Atis.AtisLetter}" : "ATIS";
            var parts = new List<string>();
            if (state.Atis.AltimeterHpa.HasValue)
                parts.Add($"QNH {state.Atis.AltimeterHpa.Value:F0}");
            if (!string.IsNullOrEmpty(state.Atis.RunwayInUse))
                parts.Add($"RWY {state.Atis.RunwayInUse}");
            if (state.Atis.WindDirection.HasValue && state.Atis.WindSpeedKt.HasValue)
                parts.Add($"WIND {state.Atis.WindDirection.Value:F0}°/{state.Atis.WindSpeedKt.Value:F0}kt");
            AtisSummaryText = parts.Count > 0 ? string.Join(" • ", parts) : "Active";
            AtisRawText = state.Atis.RawText;
        }
        else
        {
            HasAtis = false;
            AtisLetter = "";
            AtisBadgeText = "";
            AtisSummaryText = "---";
            AtisRawText = "";
        }

        CloudLayers.Clear();
        foreach (var layer in state.CloudLayers)
        {
            CloudLayers.Add(new CloudLayerViewModel
            {
                Base = $"{layer.BaseFeetAgl:F0} ft AGL",
                Top = $"{layer.TopFeetAgl:F0} ft AGL",
                Coverage = layer.CoveragePercent.ToString("P0"),
                Scattering = layer.Scattering.ToString("F2"),
                Type = layer.Type.ToString(),
                Density = layer.Density.ToString("P0")
            });
        }

        WindLayers.Clear();
        foreach (var layer in state.WindsAloft)
        {
            WindLayers.Add(new WindLayerViewModel
            {
                Altitude = $"{layer.AltitudeFeet:F0} ft",
                Direction = $"{layer.DirectionDegrees:F0}°",
                Speed = $"{layer.SpeedKnots:F0} kt",
                Wind = $"{layer.DirectionDegrees:F0}° / {layer.SpeedKnots:F0} kt",
                Temperature = $"{layer.TemperatureCelsius:F1}°C",
                Turbulence = layer.TurbulenceIntensity?.ToString("F2") ?? "0.00"
            });
        }

        IcingLayers.Clear();
        foreach (var layer in state.IcingLayers)
        {
            IcingLayers.Add(new IcingLayerViewModel
            {
                Base = $"{layer.BaseFeet:F0} ft",
                Top = $"{layer.TopFeet:F0} ft",
                Severity = layer.Severity.ToString(),
                Type = layer.IcingType.ToString()
            });
        }

        TurbulenceLayers.Clear();
        foreach (var layer in state.TurbulenceLayers)
        {
            TurbulenceLayers.Add(new TurbulenceLayerViewModel
            {
                Base = $"{layer.BaseFeet:F0} ft",
                Top = $"{layer.TopFeet:F0} ft",
                Severity = layer.Intensity.ToString(),
                Type = layer.Type.ToString()
            });
        }

        Hazards.Clear();
        foreach (var hazard in state.Hazards)
        {
            Hazards.Add(new HazardViewModel
            {
                Id = hazard.Id,
                Type = hazard.Type.ToString(),
                Severity = hazard.Severity.ToString("F1"),
                ValidTo = $"{hazard.ValidFrom:HHmm}Z - {hazard.ValidTo:HHmm}Z",
                Description = hazard.Description ?? "No description"
            });
        }

        if (state.RunwayReport != null && state.RunwayReport.Runways.Count > 0)
        {
            HasRunwayReport = true;
            RecommendedRunway = state.RunwayReport.RecommendedRunway ?? "---";
            var best = state.RunwayReport.BestRunway;
            if (best != null)
            {
                RunwayBadgeText = $"RWY {best.Runway}";
                var hwText = best.HeadwindKnots >= 0 ? $"+{best.HeadwindKnots:F0}kt HW" : $"{best.HeadwindKnots:F0}kt TW";
                var xwText = $"{best.CrosswindKnots:F0}kt XW ({best.CrosswindSide})";
                var surface = state.RunwayReport.SurfaceCondition;
                RunwaySummaryText = surface != null && !string.IsNullOrWhiteSpace(surface.ConditionLabel)
                    ? $"{hwText} • {xwText} • {surface.ConditionLabel}"
                    : $"{hwText} • {xwText}";
                RunwayHeadwindDisplay = hwText;
                RunwayCrosswindDisplay = xwText;
            }
            else
            {
                RunwayBadgeText = "RWY --";
                RunwaySummaryText = "---";
                RunwayHeadwindDisplay = "";
                RunwayCrosswindDisplay = "";
            }
            RunwayAdvisoryText = state.RunwayReport.AdvisoryMessage;

            Runways.Clear();
            foreach (var rwy in state.RunwayReport.Runways)
            {
                var hw = rwy.HeadwindKnots >= 0 ? $"+{rwy.HeadwindKnots:F0} kt HW" : $"{rwy.HeadwindKnots:F0} kt TW";
                var xw = $"{rwy.CrosswindKnots:F0} kt XW ({rwy.CrosswindSide})";
                Runways.Add(new RunwayAnalysisViewModel
                {
                    Runway = rwy.Runway,
                    Heading = $"{rwy.HeadingDegrees:F0}°",
                    Headwind = hw,
                    Crosswind = xw,
                    CrosswindSide = rwy.CrosswindSide,
                    Suitability = rwy.SuitabilityText,
                    Summary = rwy.Summary,
                    IsRecommended = rwy.Suitability == RunwaySuitability.Recommended
                });
            }
        }
        else
        {
            HasRunwayReport = false;
            RecommendedRunway = "---";
            RunwayBadgeText = "";
            RunwaySummaryText = "---";
            RunwayAdvisoryText = "";
            RunwayHeadwindDisplay = "";
            RunwayCrosswindDisplay = "";
            Runways.Clear();
        }
    }
}

public class RunwayAnalysisViewModel
{
    public string Runway { get; set; } = string.Empty;
    public string Heading { get; set; } = string.Empty;
    public string Headwind { get; set; } = string.Empty;
    public string Crosswind { get; set; } = string.Empty;
    public string CrosswindSide { get; set; } = string.Empty;
    public string Suitability { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public bool IsRecommended { get; set; }
}
