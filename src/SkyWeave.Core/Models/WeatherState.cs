using SkyWeave.Core.Decoders;

namespace SkyWeave.Core.Models;

public class WeatherState
{
    public DateTime ObservationTime { get; set; }
    public string StationId { get; set; } = string.Empty;
    public string RawMetar { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public double TemperatureCelsius { get; set; }
    public double DewpointCelsius { get; set; }
    public double PressureHpa { get; set; }
    public double AltimeterHpa { get; set; }
    public double VisibilityMeters { get; set; }
    public string FlightCategory { get; set; } = string.Empty;

    public double WindDirectionDegrees { get; set; }
    public double WindSpeedKnots { get; set; }
    public double? WindGustKnots { get; set; }
    public double? GustDirectionDegrees { get; set; }

    public List<CloudLayer> CloudLayers { get; set; } = new();
    public List<WindLayer> WindsAloft { get; set; } = new();
    public List<WeatherHazard> Hazards { get; set; } = new();
    public List<StormCell> StormCells { get; set; } = new();

    public PrecipitationType Precipitation { get; set; }
    public double PrecipitationRate { get; set; }

    public double HumidityPercent { get; set; }
    public double FreezingLevelFeet { get; set; }
    public double CeilingFeet { get; set; }

    public double IcingIndex { get; set; }
    public double TurbulenceIndex { get; set; }
    public List<IcingLayer> IcingLayers { get; set; } = new();
    public List<TurbulenceLayer> TurbulenceLayers { get; set; } = new();

    public double ThunderstormIntensity { get; set; }
    public double AerosolDensity { get; set; }

    public double? ConvectiveAvailablePotentialEnergy { get; set; }
    public double? LiftedIndex { get; set; }
    public string SourceModelName { get; set; } = "Unknown";
    public double DataAgeMinutes { get; set; }
    public TafData? Taf { get; set; }
    public VatsimAtisInfo? Atis { get; set; }
    public bool IsHistorical { get; set; }
    public DateTime? HistoricalUtc { get; set; }
    public bool IsSandbox { get; set; }
    public string? SandboxScenarioName { get; set; }
    public double? StructuralIcePercent { get; set; }
    public List<string> InterpolatedStationIds { get; set; } = new();
    public string SpatialBlendSummary { get; set; } = string.Empty;
    public RunwayWindReport? RunwayReport { get; set; }
    public double RunwayWetnessRatio { get; set; }
    public double Past12HourRainfallMm { get; set; }
    public double EstimatedDryingTimeHours { get; set; }
    public string RunwaySurfaceSummary { get; set; } = string.Empty;

    /// <summary>
    /// AtmosphereMod optical state (Magnus RH, AirMass classification, T1..T10 boundary-layer haze,
    /// Fortuin &amp; Kelder 1998 ozone column T14, and 32-slice cloud anchor profile).
    /// </summary>
    public AtmosphereModState? Atmosphere { get; set; }

    /// <summary>
    /// Active NHC tropical cyclones relevant for global map overlays and hazard briefings.
    /// </summary>
    public List<TropicalCyclone> ActiveCyclones { get; set; } = new();

    /// <summary>
    /// Pre-fetched destination station briefing summary when approaching within 100 NM.
    /// </summary>
    public string? DestinationWeatherSummary { get; set; }
}

public enum PrecipitationType
{
    None,
    Rain,
    Snow,
    Drizzle,
    Fog,
    Mist,
    IcePellets,
    FreezingRain
}
