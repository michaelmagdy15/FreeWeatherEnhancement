using System;
using SkyWeave.Core.Services;

namespace SkyWeave.Core.Models;

public enum MotionIntensityPreset
{
    Light = 0,
    Realistic = 1,
    Strong = 2,
    Custom = 3
}

/// <summary>
/// Per-aircraft-category 6-DOF airframe motion controls with preset scaling
/// (Light / Realistic / Strong / Custom) and individual axis percentages.
/// </summary>
public class MotionCategorySettings
{
    public MotionIntensityPreset Preset { get; set; } = MotionIntensityPreset.Realistic;
    public double OverallStrengthPercent { get; set; } = 100.0;
    public double GustsPercent { get; set; } = 100.0;
    public double UpdraftsThermalsPercent { get; set; } = 100.0;
    public double TurbulencePercent { get; set; } = 100.0;
    public double RotationScalePercent { get; set; } = 100.0;

    public static MotionCategorySettings CreatePreset(MotionIntensityPreset preset, bool isGa = false)
    {
        return preset switch
        {
            MotionIntensityPreset.Light => new MotionCategorySettings
            {
                Preset = MotionIntensityPreset.Light,
                OverallStrengthPercent = 55.0,
                GustsPercent = 65.0,
                UpdraftsThermalsPercent = isGa ? 65.0 : 50.0,
                TurbulencePercent = 55.0,
                RotationScalePercent = 65.0
            },
            MotionIntensityPreset.Strong => new MotionCategorySettings
            {
                Preset = MotionIntensityPreset.Strong,
                OverallStrengthPercent = 145.0,
                GustsPercent = 140.0,
                UpdraftsThermalsPercent = isGa ? 150.0 : 125.0,
                TurbulencePercent = 145.0,
                RotationScalePercent = 135.0
            },
            _ => new MotionCategorySettings
            {
                Preset = preset == MotionIntensityPreset.Custom ? MotionIntensityPreset.Custom : MotionIntensityPreset.Realistic,
                OverallStrengthPercent = 100.0,
                GustsPercent = 100.0,
                UpdraftsThermalsPercent = 100.0,
                TurbulencePercent = 100.0,
                RotationScalePercent = 100.0
            }
        };
    }

    public MotionCategorySettings Clone() => new()
    {
        Preset = Preset,
        OverallStrengthPercent = OverallStrengthPercent,
        GustsPercent = GustsPercent,
        UpdraftsThermalsPercent = UpdraftsThermalsPercent,
        TurbulencePercent = TurbulencePercent,
        RotationScalePercent = RotationScalePercent
    };

    public double OverallFactor => Math.Clamp(OverallStrengthPercent / 100.0, 0.0, 2.5);
    public double GustFactor => Math.Clamp(GustsPercent / 100.0, 0.0, 2.5);
    public double UpdraftFactor => Math.Clamp(UpdraftsThermalsPercent / 100.0, 0.0, 2.5);
    public double TurbulenceFactor => Math.Clamp(TurbulencePercent / 100.0, 0.0, 2.5);
    public double RotationFactor => Math.Clamp(RotationScalePercent / 100.0, 0.0, 2.5);
}

/// <summary>
/// Holds independent remembered 6-DOF motion configurations for General Aviation and Airliners.
/// </summary>
public class MotionProfileConfiguration
{
    public MotionCategorySettings GaProfile { get; set; } = MotionCategorySettings.CreatePreset(MotionIntensityPreset.Realistic, isGa: true);
    public MotionCategorySettings AirlinerProfile { get; set; } = MotionCategorySettings.CreatePreset(MotionIntensityPreset.Realistic, isGa: false);

    public MotionCategorySettings GetActive(AirframeProfile profile, double aircraftWeightPounds = 45000.0)
    {
        return profile switch
        {
            AirframeProfile.GeneralAviation => GaProfile,
            AirframeProfile.Airliner => AirlinerProfile,
            _ => aircraftWeightPounds < 14000.0 ? GaProfile : AirlinerProfile
        };
    }
}
