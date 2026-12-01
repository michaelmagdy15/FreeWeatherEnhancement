using SkyWeave.Core.Models;

namespace SkyWeave.Core.Services;

public sealed record AirframePerturbation(
    double PitchRateRadPerSec,
    double YawRateRadPerSec,
    double RollRateRadPerSec,
    double VerticalVelocityFps,
    bool IsWindshearWarning,
    bool IsWakeVortexActive,
    string ActiveEffectSummary)
{
    public static readonly AirframePerturbation Zero = new(0, 0, 0, 0, false, false, "Nominal");
}

public enum AirframeProfile
{
    Auto,
    GeneralAviation,
    Airliner
}

/// <summary>
/// Active Sky Next-grade 6-DOF airframe physics calculator.
/// Computes Burnham-Hallock twin-vortex wake roll moments, convective microburst vortex-ring
/// downdraft/windshear, and Dryden spectral continuous turbulence perturbations.
/// All outputs are strictly clamped to safe aerodynamic limits.
/// </summary>
public class AirframePhysicsCalculator
{
    private const double MaxRollRateRadPerSec = 0.22;   // ~12.6 deg/sec max perturbation
    private const double MaxPitchRateRadPerSec = 0.08;  // ~4.6 deg/sec max perturbation
    private const double MaxYawRateRadPerSec = 0.08;    // ~4.6 deg/sec max perturbation
    private const double MaxVerticalVelFps = 18.0;      // ~1,080 fpm max vertical perturbation

    private double _drydenRollState;
    private double _drydenPitchState;
    private double _drydenYawState;
    private double _drydenVerticalState;

    public AirframePerturbation CalculateStep(
        WeatherState? weather,
        double aircraftLatitude,
        double aircraftLongitude,
        double aircraftAltitudeFeet,
        double aircraftHeadingDegrees,
        double aircraftWeightPounds,
        bool isOnGround,
        IReadOnlyList<AircraftTraffic>? nearbyTraffic,
        double intensityScale = 1.0,
        AirframeProfile profile = AirframeProfile.Auto,
        double? randomSample = null)
    {
        return CalculateStep(
            weather,
            aircraftLatitude,
            aircraftLongitude,
            aircraftAltitudeFeet,
            aircraftHeadingDegrees,
            aircraftWeightPounds,
            isOnGround,
            nearbyTraffic,
            intensityScale,
            profile,
            motionSettings: null,
            aircraftAglFeet: Math.Max(0.0, aircraftAltitudeFeet),
            solarElevationDegrees: null,
            inCloudDensity01: 0.0,
            randomSample: randomSample);
    }

    public AirframePerturbation CalculateStep(
        WeatherState? weather,
        double aircraftLatitude,
        double aircraftLongitude,
        double aircraftAltitudeFeet,
        double aircraftHeadingDegrees,
        double aircraftWeightPounds,
        bool isOnGround,
        IReadOnlyList<AircraftTraffic>? nearbyTraffic,
        double intensityScale,
        AirframeProfile profile,
        MotionCategorySettings? motionSettings,
        double aircraftAglFeet = 2000.0,
        double? solarElevationDegrees = null,
        double inCloudDensity01 = 0.0,
        double? randomSample = null)
    {
        double overallFactor = motionSettings != null ? motionSettings.OverallFactor : 1.0;
        double effectiveIntensity = intensityScale * overallFactor;

        if (weather == null || isOnGround || effectiveIntensity <= 0.01)
        {
            ResetFilterState();
            return AirframePerturbation.Zero;
        }

        var clampedScale = Math.Clamp(effectiveIntensity, 0.0, 2.5);
        double gustScale = motionSettings != null ? motionSettings.GustFactor : 1.0;
        double updraftScale = motionSettings != null ? motionSettings.UpdraftFactor : 1.0;
        double turbScale = motionSettings != null ? motionSettings.TurbulenceFactor : 1.0;
        double rotationScale = motionSettings != null ? motionSettings.RotationFactor : 1.0;
        double cloudContactMult = 1.0 + (Math.Clamp(inCloudDensity01, 0.0, 1.0) * 0.35);

        var massDamping = ComputeMassDampingFactor(aircraftWeightPounds);
        var responseScale = massDamping * ComputeProfileFactor(profile, aircraftAltitudeFeet) * cloudContactMult;

        // 1. Burnham-Hallock Wake Vortex Roll & Sink
        var (wakeRoll, wakePitch, wakeVert, wakeSummary) = CalculateWakeVortexPerturbation(
            weather,
            aircraftLatitude,
            aircraftLongitude,
            aircraftAltitudeFeet,
            aircraftHeadingDegrees,
            nearbyTraffic,
            massDamping);

        // 2. Convective Microburst / Low-Level Windshear (below 4,500 ft near intense cells)
        var (mbPitch, mbVert, isWindshear, mbSummary) = CalculateMicroburstShear(
            weather,
            aircraftLatitude,
            aircraftLongitude,
            aircraftAltitudeFeet,
            aircraftHeadingDegrees,
            massDamping);

        // 3. Dryden Continuous Spectral Turbulence (CAT / Cloud Contact / Mountain Wave)
        var (catPitch, catYaw, catRoll, catVert) = CalculateDrydenTurbulence(
            weather,
            aircraftAltitudeFeet,
            responseScale * turbScale,
            randomSample);

        // 4. Gust surge modulation along vertical & roll axes when surface/low-level gusts exist
        double gustFactor = (weather.WindGustKnots.HasValue && weather.WindGustKnots.Value > weather.WindSpeedKnots + 3.0)
            ? Math.Clamp((weather.WindGustKnots.Value - weather.WindSpeedKnots) / 25.0, 0.0, 1.2) * gustScale
            : 0.0;
        double gustRoll = gustFactor > 0.0 ? _drydenRollState * 0.025 * massDamping * gustFactor : 0.0;
        double gustVert = gustFactor > 0.0 ? _drydenVerticalState * 1.4 * massDamping * gustFactor : 0.0;

        // 5. Daytime Solar-Angle + AGL + Low-Cloud Convective Thermals
        double thermalVert = solarElevationDegrees.HasValue
            ? CalculateDaytimeThermalUpdraft(weather, aircraftAglFeet, solarElevationDegrees.Value, updraftScale) * massDamping
            : 0.0;

        var totalPitch = Math.Clamp((wakePitch + mbPitch + catPitch) * rotationScale * clampedScale, -MaxPitchRateRadPerSec, MaxPitchRateRadPerSec);
        var totalYaw = Math.Clamp(catYaw * rotationScale * clampedScale, -MaxYawRateRadPerSec, MaxYawRateRadPerSec);
        var totalRoll = Math.Clamp((wakeRoll + catRoll + gustRoll) * rotationScale * clampedScale, -MaxRollRateRadPerSec, MaxRollRateRadPerSec);
        var totalVert = Math.Clamp(((wakeVert + mbVert + catVert + gustVert) * clampedScale) + (thermalVert * clampedScale), -MaxVerticalVelFps, MaxVerticalVelFps);

        var isWakeActive = Math.Abs(wakeRoll) > 0.02;
        var summary = isWindshear
            ? mbSummary
            : isWakeActive
                ? wakeSummary
                : thermalVert > 0.45 && Math.Abs(totalRoll) < 0.03
                    ? $"Solar Thermal Lift ({thermalVert * 60:+0} fpm, AGL {aircraftAglFeet:F0} ft)"
                    : Math.Abs(totalRoll) > 0.008 || Math.Abs(totalVert) > 0.5
                        ? $"Dryden Spectral CAT{(inCloudDensity01 > 0.15 ? " + Cloud" : "")} (Roll {totalRoll * 57.2958:+0.0;-0.0}°/s, Vz {totalVert * 60:+0;-0} fpm)"
                        : "Nominal";

        return new AirframePerturbation(
            PitchRateRadPerSec: totalPitch,
            YawRateRadPerSec: totalYaw,
            RollRateRadPerSec: totalRoll,
            VerticalVelocityFps: totalVert,
            IsWindshearWarning: isWindshear,
            IsWakeVortexActive: isWakeActive,
            ActiveEffectSummary: summary);
    }

    /// <summary>
    /// Computes astronomical solar elevation angle (degrees above horizon) for the given coordinates and UTC timestamp.
    /// </summary>
    public static double ComputeSolarElevationDegrees(double latitudeDeg, double longitudeDeg, DateTime utcTime)
    {
        double latRad = Math.Clamp(latitudeDeg, -89.9, 89.9) * Math.PI / 180.0;
        double declRad = (-23.44 * Math.Cos(2.0 * Math.PI * (utcTime.DayOfYear + 10.0) / 365.0)) * Math.PI / 180.0;
        double localSolarHour = ((utcTime.TimeOfDay.TotalHours + (longitudeDeg / 15.0)) % 24.0 + 24.0) % 24.0;
        double hourAngleRad = (localSolarHour - 12.0) * 15.0 * Math.PI / 180.0;

        double sinElev = Math.Sin(latRad) * Math.Sin(declRad) +
                         Math.Cos(latRad) * Math.Cos(declRad) * Math.Cos(hourAngleRad);
        return Math.Asin(Math.Clamp(sinElev, -1.0, 1.0)) * 180.0 / Math.PI;
    }

    /// <summary>
    /// Calculates convective daytime thermal updraft (ft/s) driven by solar elevation, surface heating,
    /// aircraft AGL bell curve (50..7,500 ft), and low-cloud shading attenuation.
    /// </summary>
    public static double CalculateDaytimeThermalUpdraft(
        WeatherState? weather,
        double aircraftAglFeet,
        double solarElevationDegrees,
        double updraftScale = 1.0)
    {
        if (weather == null ||
            solarElevationDegrees <= 4.0 ||
            aircraftAglFeet < 50.0 ||
            aircraftAglFeet > 7500.0 ||
            weather.TemperatureCelsius < 8.0 ||
            updraftScale <= 0.01)
        {
            return 0.0;
        }

        double lowCloudFactor = 1.0;
        if (weather.CloudLayers != null)
        {
            foreach (var layer in weather.CloudLayers)
            {
                if (layer.BaseFeetAgl > 6500.0) continue;
                if (layer.CoveragePercent >= 0.85)
                {
                    lowCloudFactor = Math.Min(lowCloudFactor, 0.25);
                }
                else if (layer.CoveragePercent >= 0.55)
                {
                    lowCloudFactor = Math.Min(lowCloudFactor, 0.55);
                }
            }
        }

        double aglNorm = Math.Clamp((aircraftAglFeet - 50.0) / 7450.0, 0.0, 1.0);
        double aglBell = Math.Sin(aglNorm * Math.PI);
        double sunFactor = Math.Sin(Math.Clamp(solarElevationDegrees, 0.0, 90.0) * Math.PI / 180.0);
        double tempFactor = Math.Clamp((weather.TemperatureCelsius - 6.0) / 22.0, 0.2, 1.35);

        double fps = 5.4 * aglBell * sunFactor * tempFactor * lowCloudFactor * Math.Clamp(updraftScale, 0.0, 2.5);
        return Math.Clamp(fps, 0.0, 6.5);
    }

    public (double RollRadPerSec, double PitchRadPerSec, double VerticalFps, string Summary) CalculateWakeVortexPerturbation(
        WeatherState weather,
        double lat,
        double lon,
        double altFeet,
        double headingDeg,
        IReadOnlyList<AircraftTraffic>? trafficList,
        double massDamping)
    {
        if (trafficList == null || trafficList.Count == 0)
            return (0, 0, 0, string.Empty);

        double bestRoll = 0;
        double bestPitch = 0;
        double bestVert = 0;
        string bestSummary = string.Empty;

        foreach (var lead in trafficList)
        {
            if (lead.OnGround || lead.SpeedKnots < 45)
                continue;

            var distNm = StationFinder.CalculateDistance(lat, lon, lead.Latitude, lead.Longitude);
            if (distNm <= 0.05 || distNm > 6.5)
                continue;

            // Check if user is roughly behind the lead aircraft's track
            var bearingFromLeadToUser = CalculateBearingDegrees(lead.Latitude, lead.Longitude, lat, lon);
            var reciprocalTrack = (lead.HeadingDegrees + 180.0) % 360.0;
            var angleFromWakeAxis = Math.Abs(NormalizeAngleSigned(bearingFromLeadToUser - reciprocalTrack));
            if (angleFromWakeAxis > 35.0)
                continue;

            // Vortex age in seconds based on distance behind lead aircraft
            var leadGroundSpeedNmPerSec = Math.Max(60.0, lead.SpeedKnots) / 3600.0;
            var vortexAgeSec = distNm / leadGroundSpeedNmPerSec;
            if (vortexAgeSec > 180.0)
                continue;

            // Vortex sinks at ~400 fpm (6.67 ft/s) down to ~900 ft below lead aircraft
            var vortexSinkFeet = Math.Min(950.0, vortexAgeSec * 6.5);
            var expectedVortexAltFeet = lead.AltitudeFeet - vortexSinkFeet;
            var altDiffFeet = Math.Abs(altFeet - expectedVortexAltFeet);
            if (altDiffFeet > 550.0)
                continue;

            // Burnham-Hallock circulation strength factor by weight class
            var circulationStrength = lead.WeightClass switch
            {
                AircraftWeightClass.Super => 1.00,
                AircraftWeightClass.Heavy => 0.78,
                AircraftWeightClass.Medium => 0.45,
                _ => 0.18
            };

            var decayFactor = Math.Exp(-vortexAgeSec / 95.0);
            var verticalProximity = 1.0 - (altDiffFeet / 550.0);
            var lateralOffsetRad = NormalizeAngleSigned(bearingFromLeadToUser - reciprocalTrack) * Math.PI / 180.0;
            var crossTrackMeters = Math.Sin(lateralOffsetRad) * (distNm * 1852.0);

            // Burnham-Hallock twin-core tangential velocity profile (core radius rc = 12 m)
            const double coreRadiusMeters = 12.0;
            var normalizedOffset = crossTrackMeters / coreRadiusMeters;
            var tangentialFactor = (2.0 * normalizedOffset) / (1.0 + normalizedOffset * normalizedOffset);
            if (Math.Abs(tangentialFactor) < 0.25)
            {
                // Directly inside core: strong roll impulse
                tangentialFactor = normalizedOffset >= 0 ? 0.65 : -0.65;
            }

            var rollMoment = circulationStrength * decayFactor * verticalProximity * tangentialFactor * 0.34 * massDamping;
            var downdraftFps = -circulationStrength * decayFactor * verticalProximity * 14.0 * massDamping;
            var pitchMoment = -Math.Abs(rollMoment) * 0.15;

            if (Math.Abs(rollMoment) > Math.Abs(bestRoll))
            {
                bestRoll = rollMoment;
                bestPitch = pitchMoment;
                bestVert = downdraftFps;
                bestSummary = $"Wake Vortex ({lead.Callsign} {lead.WeightClass}, {distNm:F1} NM ahead, Roll {rollMoment * 57.2958:+0.0;-0.0}°/s)";
            }
        }

        return (bestRoll, bestPitch, bestVert, bestSummary);
    }

    public (double PitchRadPerSec, double VerticalFps, bool IsWindshear, string Summary) CalculateMicroburstShear(
        WeatherState weather,
        double lat,
        double lon,
        double altFeet,
        double headingDeg,
        double massDamping)
    {
        if (altFeet > 4500 || weather.StormCells.Count == 0 && weather.ThunderstormIntensity < 0.45)
            return (0, 0, false, string.Empty);

        foreach (var cell in weather.StormCells)
        {
            if (cell.Intensity < 0.55)
                continue;

            var distNm = StationFinder.CalculateDistance(lat, lon, cell.Latitude, cell.Longitude);
            var coreRadiusNm = Math.Clamp(cell.RadiusNm * 0.45, 0.8, 3.0);
            if (distNm > coreRadiusNm * 1.6)
                continue;

            var ratio = distNm / coreRadiusNm;
            var bearingToCell = CalculateBearingDegrees(lat, lon, cell.Latitude, cell.Longitude);
            var relativeBearing = Math.Abs(NormalizeAngleSigned(bearingToCell - headingDeg));
            var isApproaching = relativeBearing < 90.0;

            if (ratio <= 0.85)
            {
                // Phase 2: Inside Microburst Core — severe downdraft (-18 to -38 fps = -1,080 to -2,280 fpm)
                var coreStrength = (1.0 - (ratio / 0.85)) * cell.Intensity;
                var downdraftFps = -Math.Clamp(16.0 + coreStrength * 24.0, 12.0, 38.0) * massDamping;
                var pitchDown = -0.07 * coreStrength * massDamping;
                return (pitchDown, downdraftFps, true, $"WINDSHEAR ALERT: Microburst Core ({downdraftFps * 60:F0} fpm downdraft)");
            }

            if (isApproaching)
            {
                // Phase 1: Outflow Entry — headwind surge & nose-up ballooning tendency
                var outflowStrength = (1.6 - ratio) / 0.75 * cell.Intensity;
                var updraftFps = 6.5 * outflowStrength * massDamping;
                var pitchUp = 0.05 * outflowStrength * massDamping;
                return (pitchUp, updraftFps, true, "WINDSHEAR CAUTION: Microburst Outflow Headwind Surge");
            }
            else
            {
                // Phase 3: Outflow Exit — rapid tailwind shear & sink
                var exitStrength = (1.6 - ratio) / 0.75 * cell.Intensity;
                var sinkFps = -15.0 * exitStrength * massDamping;
                var pitchDown = -0.06 * exitStrength * massDamping;
                return (pitchDown, sinkFps, true, "WINDSHEAR WARNING: Microburst Tailwind Shear & Sink");
            }
        }

        return (0, 0, false, string.Empty);
    }

    private (double PitchRadPerSec, double YawRadPerSec, double RollRadPerSec, double VerticalFps) CalculateDrydenTurbulence(
        WeatherState weather,
        double altFeet,
        double responseScale,
        double? deterministicSample)
    {
        var activeLayer = weather.TurbulenceLayers
            .Where(l => altFeet >= l.BaseFeet - 500 && altFeet <= l.TopFeet + 500)
            .OrderByDescending(l => (int)l.Intensity)
            .FirstOrDefault();

        var baseIndex = weather.TurbulenceIndex;
        if (activeLayer != null)
        {
            var layerBoost = activeLayer.Intensity switch
            {
                TurbulenceIntensity.Extreme => 1.0,
                TurbulenceIntensity.Severe => 0.8,
                TurbulenceIntensity.Moderate => 0.5,
                TurbulenceIntensity.Light => 0.25,
                _ => 0.0
            };
            baseIndex = Math.Max(baseIndex, layerBoost);
        }

        if (baseIndex <= 0.05)
        {
            _drydenRollState *= 0.7;
            _drydenPitchState *= 0.7;
            _drydenYawState *= 0.7;
            _drydenVerticalState *= 0.7;
            return (0, 0, 0, 0);
        }

        // First-order Gauss-Markov / Dryden spectral filter (alpha = 0.80 correlation for smooth organic bumps)
        const double alpha = 0.80;
        var beta = Math.Sqrt(1.0 - alpha * alpha);

        double n1, n2, n3, n4;
        if (deterministicSample.HasValue)
        {
            n1 = deterministicSample.Value;
            n2 = deterministicSample.Value * 0.7;
            n3 = -deterministicSample.Value * 0.5;
            n4 = deterministicSample.Value * 0.85;
        }
        else
        {
            n1 = (Random.Shared.NextDouble() * 2.0) - 1.0;
            n2 = (Random.Shared.NextDouble() * 2.0) - 1.0;
            n3 = (Random.Shared.NextDouble() * 2.0) - 1.0;
            n4 = (Random.Shared.NextDouble() * 2.0) - 1.0;
        }

        _drydenRollState = alpha * _drydenRollState + beta * n1;
        _drydenPitchState = alpha * _drydenPitchState + beta * n2;
        _drydenYawState = alpha * _drydenYawState + beta * n3;
        _drydenVerticalState = alpha * _drydenVerticalState + beta * n4;

        var scale = baseIndex * responseScale;
        return (
            PitchRadPerSec: _drydenPitchState * 0.018 * scale,
            YawRadPerSec: _drydenYawState * 0.015 * scale,
            RollRadPerSec: _drydenRollState * 0.045 * scale,
            VerticalFps: _drydenVerticalState * 2.2 * scale);
    }

    public static double ComputeMassDampingFactor(double weightPounds)
    {
        if (weightPounds <= 0) return 0.75;
        // Light GA (~2,500 lbs) -> 1.15x response; Narrowbody (~150,000 lbs) -> 0.65x; Heavy (~500,000 lbs) -> 0.42x
        if (weightPounds < 12_500) return 1.15;
        if (weightPounds < 50_000) return 0.90;
        if (weightPounds < 220_000) return 0.65;
        return 0.42;
    }

    /// <summary>
    /// GA airframes feel low-level thermal/mechanical chop most; airliners feel cruise-altitude CAT
    /// most and are comparatively insulated from boundary-layer turbulence.
    /// </summary>
    public static double ComputeProfileFactor(AirframeProfile profile, double altitudeFeet)
    {
        return profile switch
        {
            AirframeProfile.GeneralAviation => altitudeFeet < 8000 ? 1.15 : altitudeFeet > 18000 ? 0.70 : 1.0,
            AirframeProfile.Airliner => altitudeFeet < 8000 ? 0.80 : altitudeFeet > 18000 ? 1.10 : 1.0,
            _ => 1.0
        };
    }

    public void ResetFilterState()
    {
        _drydenRollState = 0;
        _drydenPitchState = 0;
        _drydenYawState = 0;
        _drydenVerticalState = 0;
    }

    /// <summary>
    /// Validates the flight-envelope gate (off-ground, TAS >= 40 kt, AGL >= 50 ft and >= 200 ft for CAT)
    /// and adds the perturbation delta onto the current SimConnect body rates so velocity writes never
    /// overwrite the aircraft's live climb or turn rate.
    /// </summary>
    public static bool TryBuildAdditiveVelocityCommand(
        AirframePerturbation perturbation,
        double aglFeet,
        double trueAirspeedKnots,
        bool isOnGround,
        double currentPitchRateRadPerSec,
        double currentYawRateRadPerSec,
        double currentRollRateRadPerSec,
        double currentVelocityBodyYFps,
        out double targetPitchRateRadPerSec,
        out double targetYawRateRadPerSec,
        out double targetRollRateRadPerSec,
        out double targetVelocityBodyYFps)
    {
        targetPitchRateRadPerSec = 0;
        targetYawRateRadPerSec = 0;
        targetRollRateRadPerSec = 0;
        targetVelocityBodyYFps = 0;

        if (isOnGround || !double.IsFinite(trueAirspeedKnots) || trueAirspeedKnots < 40.0 ||
            !double.IsFinite(aglFeet) || aglFeet < 50.0)
        {
            return false;
        }

        if (!perturbation.IsWindshearWarning && !perturbation.IsWakeVortexActive && aglFeet < 200.0)
        {
            return false;
        }

        if (Math.Abs(perturbation.RollRateRadPerSec) <= 0.004 &&
            Math.Abs(perturbation.PitchRateRadPerSec) <= 0.003 &&
            Math.Abs(perturbation.YawRateRadPerSec) <= 0.003 &&
            Math.Abs(perturbation.VerticalVelocityFps) <= 0.25)
        {
            return false;
        }

        var safePitch = double.IsFinite(currentPitchRateRadPerSec) ? currentPitchRateRadPerSec : 0.0;
        var safeYaw = double.IsFinite(currentYawRateRadPerSec) ? currentYawRateRadPerSec : 0.0;
        var safeRoll = double.IsFinite(currentRollRateRadPerSec) ? currentRollRateRadPerSec : 0.0;
        var safeVert = double.IsFinite(currentVelocityBodyYFps) ? currentVelocityBodyYFps : 0.0;

        targetPitchRateRadPerSec = safePitch + perturbation.PitchRateRadPerSec;
        targetYawRateRadPerSec = safeYaw + perturbation.YawRateRadPerSec;
        targetRollRateRadPerSec = safeRoll + perturbation.RollRateRadPerSec;
        targetVelocityBodyYFps = safeVert + perturbation.VerticalVelocityFps;
        return true;
    }

    private static double CalculateBearingDegrees(double lat1, double lon1, double lat2, double lon2)
    {
        var phi1 = lat1 * Math.PI / 180.0;
        var phi2 = lat2 * Math.PI / 180.0;
        var dLambda = (lon2 - lon1) * Math.PI / 180.0;

        var y = Math.Sin(dLambda) * Math.Cos(phi2);
        var x = Math.Cos(phi1) * Math.Sin(phi2) - Math.Sin(phi1) * Math.Cos(phi2) * Math.Cos(dLambda);
        var brng = Math.Atan2(y, x) * 180.0 / Math.PI;
        return (brng + 360.0) % 360.0;
    }

    private static double NormalizeAngleSigned(double angle)
    {
        while (angle > 180.0) angle -= 360.0;
        while (angle < -180.0) angle += 360.0;
        return angle;
    }
}
