using System;
using System.Collections.Generic;
using System.Linq;
using SkyWeave.Core.Models;

namespace SkyWeave.Core.Services;

public class HazardAggregator
{
    private static readonly Dictionary<string, double> WxPrecipRates = new(StringComparer.OrdinalIgnoreCase)
    {
        ["+TSRA"] = 30, ["TSRA"] = 25, ["+RA"] = 20, ["RA"] = 5, ["-RA"] = 1,
        ["+SN"] = 15, ["SN"] = 3, ["-SN"] = 0.5, ["RASN"] = 4,
        ["GR"] = 8, ["+SHSN"] = 12, ["SHSN"] = 5
    };

    public double CalculatePrecipitationRate(MetarData metar)
    {
        double maxRate = 0.0;
        foreach (var condition in metar.WeatherConditions)
        {
            if (WxPrecipRates.TryGetValue(condition, out var rate))
            {
                if (rate > maxRate) maxRate = rate;
                continue;
            }

            var upper = condition.ToUpperInvariant();
            if (upper.Contains("VCTS") || upper.StartsWith("VC", StringComparison.Ordinal))
                continue;

            double tokenRate = 0.0;
            if (upper.Contains("GR") || upper.Contains("GS"))
                tokenRate = 8.0;
            else if (upper.Contains("TS") && (upper.Contains("RA") || upper.Contains("SH")))
                tokenRate = 30.0;

            if (tokenRate > maxRate) maxRate = tokenRate;
        }
        return maxRate;
    }

    public double CalculateFreezingLevel(List<WindLayer> windLayers)
    {
        if (windLayers.Count == 0)
            return 10000;

        var ordered = windLayers.OrderBy(w => w.AltitudeFeet).ToList();
        if (ordered[0].TemperatureCelsius <= 0)
            return 0;

        for (int i = 0; i < ordered.Count - 1; i++)
        {
            if (ordered[i].TemperatureCelsius >= 0 &&
                ordered[i + 1].TemperatureCelsius < 0)
            {
                var t = ordered[i].TemperatureCelsius /
                        (ordered[i].TemperatureCelsius - ordered[i + 1].TemperatureCelsius);
                return ordered[i].AltitudeFeet +
                       t * (ordered[i + 1].AltitudeFeet - ordered[i].AltitudeFeet);
            }
        }
        return 18000;
    }

    public double CalculateCeiling(MetarData metar)
    {
        var bknOvc = metar.Clouds
            .Where(c => c.Coverage == "BKN" || c.Coverage == "OVC" || c.Coverage == "VV")
            .OrderBy(c => c.BaseFeet)
            .FirstOrDefault();
        return bknOvc?.BaseFeet ?? 99999;
    }

    public double CalculateThunderstormIntensity(
        MetarData metar, List<WeatherHazard> sigmets,
        List<LightningStrike> lightning, List<StormCell> stormCells)
    {
        double intensity = 0;

        if (metar.WeatherConditions.Any(w => w.Contains("TS")))
            intensity = Math.Max(intensity, 0.4);

        if (sigmets.Any(h => h.Type == HazardType.ConvectiveSigmet))
            intensity = Math.Max(intensity, 0.7);

        if (lightning.Count > 0)
        {
            var strikeIntensity = Math.Min(0.8, lightning.Count / 20.0);
            intensity = Math.Max(intensity, strikeIntensity);
        }

        if (stormCells.Count > 0)
        {
            var cellIntensity = stormCells.Max(c => c.Intensity);
            intensity = Math.Max(intensity, cellIntensity);
        }

        return Math.Min(1.0, intensity);
    }

    public double CalculateIcingIndex(List<IcingLayer> icingLayers)
    {
        if (icingLayers.Count == 0) return 0;
        double maxSeverity = icingLayers.Max(l => l.Severity switch
        {
            IcingSeverity.Severe => 1.0,
            IcingSeverity.Moderate => 0.65,
            IcingSeverity.Light => 0.35,
            _ => 0.0
        });
        double thicknessBonus = Math.Min(0.25, icingLayers.Count * 0.05);
        return Math.Clamp(Math.Max(maxSeverity, icingLayers.Count / 5.0 * 0.6) + thicknessBonus * 0.4, 0.0, 1.0);
    }

    public double CalculateTurbulenceIndex(List<TurbulenceLayer> turbulenceLayers, List<LightningStrike> lightning, double altitudeFeet)
    {
        if (turbulenceLayers.Count == 0) return 0.02;

        var localLayers = turbulenceLayers.Where(l => altitudeFeet >= l.BaseFeet - 600 && altitudeFeet <= l.TopFeet + 600).ToList();
        if (localLayers.Count == 0) return 0.02; // Smooth air

        var maxIntensity = localLayers.Max(l => l.Intensity switch
        {
            TurbulenceIntensity.Extreme => 1.0,
            TurbulenceIntensity.Severe => 0.8,
            TurbulenceIntensity.Moderate => 0.45,
            TurbulenceIntensity.Light => 0.15,
            _ => 0.02
        });

        if (lightning.Count > 5)
            maxIntensity = Math.Max(maxIntensity, 0.6);

        return Math.Min(1.0, maxIntensity);
    }

    public double CalculateAerosolDensity(double visibilityMeters)
    {
        if (visibilityMeters > 10000) return 0.1;
        if (visibilityMeters > 5000) return 0.3;
        if (visibilityMeters > 2000) return 0.5;
        if (visibilityMeters > 1000) return 0.7;
        return 0.9;
    }
}
