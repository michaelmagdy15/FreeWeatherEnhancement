namespace SkyWeave.Core.Models;

/// <summary>
/// Controls how SkyWeave coordinates weather injection, AtmosphereMod optical anchoring,
/// and 6-DOF airframe physics inside Microsoft Flight Simulator 2024.
/// </summary>
public enum SkyWeaveOperationMode
{
    /// <summary>
    /// Full SkyWeave weather injection using multi-model NWP (HRRR/ICON/GFS/ECMWF) + METAR,
    /// two-tier Hermite smoothing, AtmosphereMod 0.8.0 shaders, and 6-DOF motion.
    /// </summary>
    LivePreset = 0,

    /// <summary>
    /// Keeps native MSFS Live Weather enabled without overwriting presets, while running
    /// AtmosphereMod 0.8.0 8-station regional METAR cloud/haze anchoring, convective towers,
    /// 6-DOF motion physics, radar, and Web EFB.
    /// </summary>
    SkyWeaveDirect = 1,

    /// <summary>
    /// Keeps existing simulator weather (Live or 3rd-party) untouched and disables METAR cloud
    /// layer overrides so only SkyWeave AtmosphereMod optics, seasonal lighting, and motion run.
    /// </summary>
    AtmosphereOnly = 2
}

public static class SkyWeaveOperationModeInfo
{
    public static string GetDisplayName(SkyWeaveOperationMode mode) => mode switch
    {
        SkyWeaveOperationMode.SkyWeaveDirect => "SkyWeave Direct (MSFS Live + Regional Anchoring)",
        SkyWeaveOperationMode.AtmosphereOnly => "Atmosphere & Optics Only",
        _ => "SkyWeave Live Weather (Multi-Model Preset)"
    };

    public static string GetShortBadge(SkyWeaveOperationMode mode) => mode switch
    {
        SkyWeaveOperationMode.SkyWeaveDirect => "DIRECT",
        SkyWeaveOperationMode.AtmosphereOnly => "ATMO ONLY",
        _ => "LIVE PRESET"
    };

    public static string GetDescription(SkyWeaveOperationMode mode) => mode switch
    {
        SkyWeaveOperationMode.SkyWeaveDirect => "Keep MSFS Live Weather enabled while anchoring regional METAR clouds/haze (C20/T15), lightning/CB towers, 6-DOF motion physics, and Web EFB.",
        SkyWeaveOperationMode.AtmosphereOnly => "Preserve your simulator weather untouched and drive custom AtmosphereMod optical shaders, seasonal lighting presets, and optional 6-DOF motion.",
        _ => "Drive MSFS weather with SkyWeave multi-model HRRR/ICON-EU/GFS/ECMWF + METAR fusion, two-tier Hermite smoothing, and 100 NM destination pre-loading."
    };
}
