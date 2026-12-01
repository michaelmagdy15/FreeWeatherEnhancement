using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SkyWeave.Core.Builders;
using SkyWeave.Core.Fetchers;
using SkyWeave.Core.Models;
using SkyWeave.Core.Services;
using Xunit;

namespace SkyWeave.Core.Tests;

public class NimboTuneParityWave2Tests
{
    [Fact]
    public void OperationMode_SwitchesTunablesAndPassiveStateCorrectly()
    {
        var tempAtmoDir = Path.Combine(Path.GetTempPath(), "skyweave-wave2-mode-" + Guid.NewGuid().ToString("N"));
        try
        {
            var atmoSvc = new AtmosphereModService(tempAtmoDir);
            var pipeline = new WeatherPipeline(
                new WeatherCache(), null!, null!, null!, null!, null!, null!,
                new CloudLayerBuilder(), new WindLayerBuilder(), new IcingCalculator(),
                new TurbulenceCalculator(), new StormModeler(), new WakeTurbulenceEngine(),
                new StationFinder(), new HazardAggregator());
            using var engine = new WeatherEngine(pipeline, atmosphereModService: atmoSvc);

            var changedEvents = new List<SkyWeaveOperationMode>();
            engine.OperationModeChanged += (_, m) => changedEvents.Add(m);

            engine.SetOperationMode(SkyWeaveOperationMode.SkyWeaveDirect);
            Assert.Equal(SkyWeaveOperationMode.SkyWeaveDirect, engine.OperationMode);
            Assert.True(engine.PassiveMode);
            Assert.Equal(1.0, atmoSvc.CurrentTunables.C[20]);
            Assert.Equal(1.0, atmoSvc.CurrentTunables.T[15]);

            engine.SetOperationMode(SkyWeaveOperationMode.AtmosphereOnly);
            Assert.Equal(SkyWeaveOperationMode.AtmosphereOnly, engine.OperationMode);
            Assert.True(engine.PassiveMode);
            Assert.Equal(0.0, atmoSvc.CurrentTunables.C[20]);

            engine.SetOperationMode(SkyWeaveOperationMode.LivePreset);
            Assert.Equal(SkyWeaveOperationMode.LivePreset, engine.OperationMode);
            Assert.False(engine.PassiveMode);

            Assert.Equal(new[]
            {
                SkyWeaveOperationMode.SkyWeaveDirect,
                SkyWeaveOperationMode.AtmosphereOnly,
                SkyWeaveOperationMode.LivePreset
            }, changedEvents);
        }
        finally
        {
            if (Directory.Exists(tempAtmoDir)) Directory.Delete(tempAtmoDir, true);
        }
    }

    [Fact]
    public void MotionProfileConfiguration_StoresIndependentGaAndAirlinerSettings()
    {
        var config = new MotionProfileConfiguration();
        config.GaProfile = MotionCategorySettings.CreatePreset(MotionIntensityPreset.Strong, isGa: true);
        config.AirlinerProfile = MotionCategorySettings.CreatePreset(MotionIntensityPreset.Light, isGa: false);

        var ga = config.GetActive(AirframeProfile.GeneralAviation);
        var heavy = config.GetActive(AirframeProfile.Airliner);
        var autoLight = config.GetActive(AirframeProfile.Auto, aircraftWeightPounds: 2500);
        var autoHeavy = config.GetActive(AirframeProfile.Auto, aircraftWeightPounds: 150000);

        Assert.Equal(MotionIntensityPreset.Strong, ga.Preset);
        Assert.Equal(MotionIntensityPreset.Light, heavy.Preset);
        Assert.True(ga.OverallStrengthPercent > heavy.OverallStrengthPercent);
        Assert.Same(ga, autoLight);
        Assert.Same(heavy, autoHeavy);
    }

    [Fact]
    public void DaytimeThermalUpdraft_RespondsToSolarElevationCloudsAndAgl()
    {
        var clearWarmState = new WeatherState
        {
            TemperatureCelsius = 26.0,
            CloudLayers = new List<CloudLayer>
            {
                new() { BaseFeetAgl = 5500, CoveragePercent = 0.25 }
            }
        };

        var overcastWarmState = new WeatherState
        {
            TemperatureCelsius = 26.0,
            CloudLayers = new List<CloudLayer>
            {
                new() { BaseFeetAgl = 3200, CoveragePercent = 1.0 }
            }
        };

        var clearSunElev = AirframePhysicsCalculator.ComputeSolarElevationDegrees(30.0, 31.0, new DateTime(2026, 7, 15, 10, 0, 0, DateTimeKind.Utc));
        var nightSunElev = AirframePhysicsCalculator.ComputeSolarElevationDegrees(30.0, 31.0, new DateTime(2026, 7, 15, 22, 0, 0, DateTimeKind.Utc));

        Assert.True(clearSunElev > 30.0);
        Assert.True(nightSunElev < 0.0);

        var clearThermal = AirframePhysicsCalculator.CalculateDaytimeThermalUpdraft(clearWarmState, 2500, clearSunElev, 1.0);
        var overcastThermal = AirframePhysicsCalculator.CalculateDaytimeThermalUpdraft(overcastWarmState, 2500, clearSunElev, 1.0);
        var nightThermal = AirframePhysicsCalculator.CalculateDaytimeThermalUpdraft(clearWarmState, 2500, nightSunElev, 1.0);
        var highAltThermal = AirframePhysicsCalculator.CalculateDaytimeThermalUpdraft(clearWarmState, 9000, clearSunElev, 1.0);

        Assert.True(clearThermal > overcastThermal);
        Assert.Equal(0.0, nightThermal);
        Assert.Equal(0.0, highAltThermal);
    }

    [Fact]
    public void AirframeCalculateStep_AppliesMotionSettingsAndInCloudClamp()
    {
        var calc = new AirframePhysicsCalculator();
        var state = new WeatherState
        {
            TemperatureCelsius = 24.0,
            WindSpeedKnots = 18.0,
            WindGustKnots = 32.0,
            TurbulenceIndex = 0.5,
            CloudLayers = new List<CloudLayer> { new() { BaseFeetAgl = 3500, CoveragePercent = 0.3 } }
        };

        var light = MotionCategorySettings.CreatePreset(MotionIntensityPreset.Light, isGa: true);
        var strong = MotionCategorySettings.CreatePreset(MotionIntensityPreset.Strong, isGa: true);

        var pLight = calc.CalculateStep(state, 40.0, -74.0, 3000, 180, 2600, false, null, 1.0, AirframeProfile.GeneralAviation, light, 2500, 50.0, 0.0, 0.8);
        calc.ResetFilterState();
        var pStrongCloud = calc.CalculateStep(state, 40.0, -74.0, 3000, 180, 2600, false, null, 1.0, AirframeProfile.GeneralAviation, strong, 2500, 50.0, 1.0, 0.8);

        Assert.True(Math.Abs(pStrongCloud.RollRateRadPerSec) >= Math.Abs(pLight.RollRateRadPerSec));
        Assert.InRange(pStrongCloud.RollRateRadPerSec, -0.22, 0.22);
        Assert.InRange(pStrongCloud.VerticalVelocityFps, -18.0, 18.0);
    }

    [Fact]
    public void RunwayWetness_DewAndFogReplenishesSurfaceToDamp()
    {
        var fogMetar = new MetarData { RawText = "EGLL 300620Z 04004KT 0400 FG BKN002 09/09 Q1022" };
        var dryMetar = new MetarData { RawText = "OMDB 301200Z 31012KT 9999 SKC 34/08 Q1010" };

        var fogReport = RunwayWetnessCalculator.CalculateSurfaceState(fogMetar, null, 0, 9, 9, 4);
        var dryReport = RunwayWetnessCalculator.CalculateSurfaceState(dryMetar, null, 0, 34, 8, 12);

        Assert.Equal(RunwaySurfaceCondition.Damp, fogReport.Condition);
        Assert.Equal(5, fogReport.FaaConditionCode);
        Assert.Contains("Dew/Fog", fogReport.Summary);
        Assert.Equal(RunwaySurfaceCondition.Dry, dryReport.Condition);
    }

    [Fact]
    public void SeasonalAtmosphere_HemispheresNightDimmingAndPersistenceWork()
    {
        var july = new DateTime(2026, 7, 15, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal(AtmosphereSeason.Summer, SeasonalAtmosphereCatalog.ClassifySeason(july, 45.0));
        Assert.Equal(AtmosphereSeason.Winter, SeasonalAtmosphereCatalog.ClassifySeason(july, -35.0));

        Assert.Equal(AtmosphereTimeOfDay.Night, SeasonalAtmosphereCatalog.ClassifyTimeOfDay(-15.0, july, 0.0));
        Assert.Equal(AtmosphereTimeOfDay.Daytime, SeasonalAtmosphereCatalog.ClassifyTimeOfDay(35.0, july, 0.0));

        var tempDir = Path.Combine(Path.GetTempPath(), "skyweave-seasonal-" + Guid.NewGuid().ToString("N"));
        try
        {
            var svc = new AtmosphereModService(tempDir);
            var nightTunables = svc.ApplySeasonalPreset(AtmosphereSeason.Winter, AtmosphereTimeOfDay.Night);
            Assert.Equal(0.025, nightTunables.C[5], 3);

            var customSlot = SeasonalAtmosphereCatalog.BuildDefaultSlot(AtmosphereSeason.Autumn, AtmosphereTimeOfDay.Dusk);
            customSlot.BoundaryLayerHaze = 6.75;
            Assert.True(svc.SaveSeasonalPreset(customSlot));

            var reloaded = svc.LoadSeasonalPresets();
            Assert.Equal(16, reloaded.Count);
            var match = reloaded.First(s => s.Season == AtmosphereSeason.Autumn && s.TimeOfDay == AtmosphereTimeOfDay.Dusk);
            Assert.Equal(6.75, match.BoundaryLayerHaze, 2);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void CloudLayerBuilder_RespectsFogToggleAndRefinesPirepTopsPreservingBase()
    {
        var metar = new MetarData
        {
            StationId = "EGLL",
            TemperatureCelsius = 10,
            DewpointCelsius = 9.5,
            VisibilityMeters = 1200,
            RawText = "EGLL 300600Z 00000KT 1200 BR FEW003 BKN020 10/10 Q1018",
            Clouds = new List<MetarCloud>
            {
                new() { Coverage = "FEW", BaseFeet = 300 },
                new() { Coverage = "BKN", BaseFeet = 2000 }
            }
        };

        var builderWithFog = new CloudLayerBuilder { GenerateBoundaryFogLayer = true };
        var layersWithFog = builderWithFog.BuildCloudLayers(metar, null, stationElevationFeet: 83);
        Assert.Contains(layersWithFog, l => l.BaseFeetAgl <= 250);

        var builderNoFog = new CloudLayerBuilder { GenerateBoundaryFogLayer = false };
        var layersNoFog = builderNoFog.BuildCloudLayers(metar, null, stationElevationFeet: 83);
        Assert.DoesNotContain(layersNoFog, l => l.BaseFeetAgl < 250);

        var pirepTops = CloudLayerBuilder.ParsePirepCloudTopsFeetMsl("UA /OV JFK/TM 1420/FL080/TP B738/SK BKN020-TOP095");
        Assert.Equal(new[] { 9500.0 }, pirepTops);

        double originalBase = layersNoFog[^1].BaseMeters;
        CloudLayerBuilder.ApplyCloudTopRefinements(layersNoFog, pirepTops, satelliteCloudTopFeetMsl: null, stationElevationFeet: 83);
        Assert.Equal(originalBase, layersNoFog[^1].BaseMeters);
        Assert.True(layersNoFog[^1].TopMeters > originalBase);
    }

    [Fact]
    public void NhcCycloneParser_HandlesEmptyAndActiveStormPayloads()
    {
        Assert.Empty(NhcCycloneFetcher.ParseCurrentStormsJson("{\"activeStorms\":[]}"));

        var sampleJson = """
        {
          "activeStorms": [
            {
              "id": "AL092026",
              "name": "HELENE",
              "classification": "HU",
              "latitudeNumeric": 27.4,
              "longitudeNumeric": -84.2,
              "intensity": 105,
              "pressure": 958,
              "movementDir": 15,
              "movementSpeed": 18,
              "lastUpdate": "2026-09-26T21:00:00Z"
            }
          ]
        }
        """;

        var parsed = NhcCycloneFetcher.ParseCurrentStormsJson(sampleJson);
        Assert.Single(parsed);
        Assert.Equal("HELENE", parsed[0].Name);
        Assert.Equal("HU", parsed[0].Classification);
        Assert.Equal(105, parsed[0].IntensityKnots);
        Assert.Equal(958, parsed[0].PressureMb);
    }

    [Fact]
    public void SatelliteTileService_RoutesRegionsKeylesslyWithInvariantCulture()
    {
        Assert.Equal(SatelliteLayerProvider.EumetsatMeteosatIr, SatelliteTileService.ResolveProvider(SatelliteLayerProvider.Auto, 15.0));
        Assert.Equal(SatelliteLayerProvider.NasaGibsGoesEast, SatelliteTileService.ResolveProvider(SatelliteLayerProvider.Auto, -75.0));
        Assert.Equal(SatelliteLayerProvider.NasaGibsGoesWest, SatelliteTileService.ResolveProvider(SatelliteLayerProvider.Auto, -135.0));
        Assert.Equal(SatelliteLayerProvider.NasaGibsViirs, SatelliteTileService.ResolveProvider(SatelliteLayerProvider.Auto, 140.0));

        var viirsUrl = SatelliteTileService.BuildTileUrl(SatelliteLayerProvider.NasaGibsViirs, 5, 16, 11, new DateTime(2026, 12, 1));
        var eumetUrl = SatelliteTileService.BuildTileUrl(SatelliteLayerProvider.EumetsatMeteosatIr, 5, 16, 11, new DateTime(2026, 12, 1));

        Assert.Contains("gibs.earthdata.nasa.gov", viirsUrl);
        Assert.Contains("2026-12-01", viirsUrl);
        Assert.Contains("view.eumetsat.int/geoserver/wms", eumetUrl);
        Assert.DoesNotContain(",", viirsUrl); // URL query path intact
    }

    [Fact]
    public void DestinationLookahead_TriggersOnlyWithin100Nm()
    {
        var metar = new MetarData
        {
            StationId = "EGLL",
            FlightCategory = "IFR",
            WindDirectionDegrees = 270,
            WindSpeedKnots = 14,
            VisibilityMeters = 3200,
            AltimeterHpa = 1008
        };

        var withinRange = WeatherEngine.BuildDestinationLookaheadSummary("egll", 64.2, metar);
        var outOfRange = WeatherEngine.BuildDestinationLookaheadSummary("egll", 125.0, metar);

        Assert.NotNull(withinRange);
        Assert.Contains("EGLL (64 NM)", withinRange);
        Assert.Contains("IFR", withinRange);
        Assert.Null(outOfRange);
    }
}
