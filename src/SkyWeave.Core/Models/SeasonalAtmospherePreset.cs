using System;
using System.Collections.Generic;

namespace SkyWeave.Core.Models;

public enum AtmosphereSeason
{
    Spring = 0,
    Summer = 1,
    Autumn = 2,
    Winter = 3
}

public enum AtmosphereTimeOfDay
{
    Dawn = 0,
    Daytime = 1,
    Dusk = 2,
    Night = 3
}

/// <summary>
/// Curated 16-slot (4 Seasons x 4 Time-of-Day) optical override preset for AtmosphereMod 0.8.0,
/// supporting sunrise vs. sunset colour balance, seasonal aerosol/ozone shifts, automatic night
/// cloud luminance reduction, and user customizations.
/// </summary>
public class SeasonalAtmosphereSlot
{
    public AtmosphereSeason Season { get; set; }
    public AtmosphereTimeOfDay TimeOfDay { get; set; }
    public double BoundaryLayerTopKm { get; set; } = 1.5;
    public double BoundaryLayerHaze { get; set; } = 4.0;
    public double FreeTropoHaze { get; set; } = 0.6;
    public double BrownCarbonTint { get; set; } = 0.05;
    public double AsymmetryG { get; set; } = 0.70;
    public double AngstromExponent { get; set; } = 1.30;
    public double OzoneDuOverride { get; set; } = 0.0;
    public double MetarHazeStrength { get; set; } = 1.0;
    public double DeepCloudSunlight { get; set; } = 0.12;
    public double CloudThickness { get; set; } = 0.50;
    public double SunFacingCloudSides { get; set; } = 0.0;

    public string Key => GetKey(Season, TimeOfDay);
    public static string GetKey(AtmosphereSeason season, AtmosphereTimeOfDay tod) => $"{season}:{tod}";
}

public static class SeasonalAtmosphereCatalog
{
    /// <summary>
    /// Classifies astronomical season taking Northern vs Southern Hemisphere into account.
    /// </summary>
    public static AtmosphereSeason ClassifySeason(DateTime utcTime, double latitudeDegrees)
    {
        int month = utcTime.Month;
        bool south = latitudeDegrees < 0.0;

        AtmosphereSeason northSeason = month switch
        {
            3 or 4 or 5 => AtmosphereSeason.Spring,
            6 or 7 or 8 => AtmosphereSeason.Summer,
            9 or 10 or 11 => AtmosphereSeason.Autumn,
            _ => AtmosphereSeason.Winter
        };

        if (!south)
            return northSeason;

        return northSeason switch
        {
            AtmosphereSeason.Spring => AtmosphereSeason.Autumn,
            AtmosphereSeason.Summer => AtmosphereSeason.Winter,
            AtmosphereSeason.Autumn => AtmosphereSeason.Spring,
            _ => AtmosphereSeason.Summer
        };
    }

    /// <summary>
    /// Classifies solar phase (Dawn / Daytime / Dusk / Night) from solar elevation angle and local solar hour.
    /// </summary>
    public static AtmosphereTimeOfDay ClassifyTimeOfDay(double solarElevationDegrees, DateTime utcTime, double longitudeDegrees)
    {
        if (solarElevationDegrees < -6.0)
            return AtmosphereTimeOfDay.Night;

        if (solarElevationDegrees > 10.0)
            return AtmosphereTimeOfDay.Daytime;

        double localSolarHour = ((utcTime.TimeOfDay.TotalHours + longitudeDegrees / 15.0) % 24.0 + 24.0) % 24.0;
        return localSolarHour < 12.0 ? AtmosphereTimeOfDay.Dawn : AtmosphereTimeOfDay.Dusk;
    }

    public static Dictionary<string, SeasonalAtmosphereSlot> CreateDefaults()
    {
        var map = new Dictionary<string, SeasonalAtmosphereSlot>(StringComparer.OrdinalIgnoreCase);

        foreach (AtmosphereSeason season in Enum.GetValues<AtmosphereSeason>())
        {
            foreach (AtmosphereTimeOfDay tod in Enum.GetValues<AtmosphereTimeOfDay>())
            {
                var slot = BuildDefaultSlot(season, tod);
                map[slot.Key] = slot;
            }
        }

        return map;
    }

    public static SeasonalAtmosphereSlot BuildDefaultSlot(AtmosphereSeason season, AtmosphereTimeOfDay tod)
    {
        // Seasonal aerosol & ozone baseline
        (double blTop, double blHaze, double ftHaze, double brown, double angstrom, double ozone, double thickness) = season switch
        {
            AtmosphereSeason.Spring => (1.5, 3.6, 0.55, 0.04, 1.35, 340.0, 0.55),
            AtmosphereSeason.Summer => (2.1, 4.8, 0.75, 0.06, 1.15, 300.0, 0.65),
            AtmosphereSeason.Autumn => (1.3, 4.4, 0.65, 0.09, 1.05, 290.0, 0.55),
            _ => (1.0, 3.0, 0.40, 0.03, 1.50, 360.0, 0.45) // Winter: crisp polar/continental air
        };

        // Time-of-day atmospheric color & night cloud luminance tuning
        return tod switch
        {
            AtmosphereTimeOfDay.Dawn => new SeasonalAtmosphereSlot
            {
                Season = season,
                TimeOfDay = tod,
                BoundaryLayerTopKm = blTop * 0.85,
                BoundaryLayerHaze = Math.Round(blHaze * 1.15, 2),
                FreeTropoHaze = ftHaze,
                BrownCarbonTint = Math.Round(brown * 0.8, 3),
                AsymmetryG = 0.72,
                AngstromExponent = Math.Round(angstrom + 0.15, 2), // Slightly cooler crisp morning blue scatter
                OzoneDuOverride = ozone + 25.0,
                MetarHazeStrength = 1.0,
                DeepCloudSunlight = 0.10,
                CloudThickness = thickness,
                SunFacingCloudSides = 0.25
            },
            AtmosphereTimeOfDay.Dusk => new SeasonalAtmosphereSlot
            {
                Season = season,
                TimeOfDay = tod,
                BoundaryLayerTopKm = blTop * 1.10,
                BoundaryLayerHaze = Math.Round(blHaze * 1.25, 2),
                FreeTropoHaze = Math.Round(ftHaze * 1.15, 2),
                BrownCarbonTint = Math.Round(brown + 0.04, 3), // Warm late-day low-sun scattering
                AsymmetryG = 0.75,
                AngstromExponent = Math.Round(Math.Max(0.4, angstrom - 0.12), 2),
                OzoneDuOverride = ozone,
                MetarHazeStrength = 1.05,
                DeepCloudSunlight = 0.11,
                CloudThickness = thickness,
                SunFacingCloudSides = 0.35
            },
            AtmosphereTimeOfDay.Night => new SeasonalAtmosphereSlot
            {
                Season = season,
                TimeOfDay = tod,
                BoundaryLayerTopKm = blTop * 0.80,
                BoundaryLayerHaze = Math.Round(blHaze * 0.90, 2),
                FreeTropoHaze = Math.Round(ftHaze * 0.75, 2),
                BrownCarbonTint = 0.02,
                AsymmetryG = 0.65,
                AngstromExponent = angstrom,
                OzoneDuOverride = 0.0,
                MetarHazeStrength = 0.95,
                DeepCloudSunlight = 0.025, // Let the night be night: suppress unnatural nocturnal cloud glow
                CloudThickness = Math.Round(Math.Max(0.35, thickness * 0.85), 2),
                SunFacingCloudSides = 0.0
            },
            _ => new SeasonalAtmosphereSlot
            {
                Season = season,
                TimeOfDay = AtmosphereTimeOfDay.Daytime,
                BoundaryLayerTopKm = blTop,
                BoundaryLayerHaze = blHaze,
                FreeTropoHaze = ftHaze,
                BrownCarbonTint = brown,
                AsymmetryG = 0.70,
                AngstromExponent = angstrom,
                OzoneDuOverride = 0.0,
                MetarHazeStrength = 1.0,
                DeepCloudSunlight = 0.12,
                CloudThickness = thickness,
                SunFacingCloudSides = 0.15
            }
        };
    }

    /// <summary>
    /// Applies a seasonal preset onto AtmosphereModTunables without clobbering user master toggles.
    /// </summary>
    public static void ApplyToTunables(AtmosphereModTunables tunables, SeasonalAtmosphereSlot slot)
    {
        ArgumentNullException.ThrowIfNull(tunables);
        ArgumentNullException.ThrowIfNull(slot);

        tunables.T[1] = slot.BoundaryLayerTopKm;
        tunables.T[3] = slot.BoundaryLayerHaze;
        tunables.T[4] = slot.FreeTropoHaze;
        tunables.T[6] = slot.BrownCarbonTint;
        tunables.T[8] = 1.0;
        tunables.T[9] = slot.AsymmetryG;
        tunables.T[10] = slot.AngstromExponent;
        tunables.T[14] = slot.OzoneDuOverride;
        tunables.T[16] = slot.MetarHazeStrength;

        tunables.C[5] = slot.DeepCloudSunlight;
        tunables.C[16] = slot.CloudThickness;
        if (AtmosphereModTunables.CCount > 36)
        {
            tunables.C[36] = slot.SunFacingCloudSides;
        }
    }
}
