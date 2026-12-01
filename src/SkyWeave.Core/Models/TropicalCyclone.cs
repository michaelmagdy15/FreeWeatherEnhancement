using System;

namespace SkyWeave.Core.Models;

/// <summary>
/// Active tropical cyclone summary parsed from the keyless National Hurricane Center (NHC)
/// CurrentStorms.json feed for radar/EFB overlays and convective hazard context.
/// </summary>
public class TropicalCyclone
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Classification { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int IntensityKnots { get; set; }
    public int PressureMb { get; set; }
    public int MovementDirDegrees { get; set; }
    public int MovementSpeedKnots { get; set; }
    public DateTime LastUpdateUtc { get; set; }
}
