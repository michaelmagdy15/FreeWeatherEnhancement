using SkyWeave.Core.Builders;
using SkyWeave.Core.Models;
using Xunit;

namespace SkyWeave.Core.Tests;

public class CloudLayerBuilderTests
{
    private readonly CloudLayerBuilder _builder = new();

    private static MetarData CreateMetar()
    {
        return new MetarData
        {
            StationId = "KJFK",
            Clouds = new List<MetarCloud>
            {
                new() { Coverage = "BKN", BaseFeet = 2000, Type = "BKN" }
            }
        };
    }

    private static WindsAloftData CreateWindsAloft(double cloudCoverPercent, double relativeHumidity)
    {
        return new WindsAloftData
        {
            PressureLevels = new List<PressureLevelData>
            {
                new()
                {
                    PressureHpa = 850,
                    AltitudeMeters = 3000,
                    AltitudeFeet = 3000 * 3.28084,
                    CloudCoverPercent = cloudCoverPercent,
                    RelativeHumidity = relativeHumidity
                }
            }
        };
    }

    [Fact]
    public void BuildCloudLayers_CloudCoverHigh_CreatesLayerFromCloudCover()
    {
        var layers = _builder.BuildCloudLayers(CreateMetar(), CreateWindsAloft(cloudCoverPercent: 90, relativeHumidity: 0));

        Assert.Contains(layers, l => l.Density >= 0.6 && l.BaseMeters >= 2000);
    }

    [Fact]
    public void BuildCloudLayers_NoCloudCoverButHumidityHigh_CreatesLayerFromHumidityFallback()
    {
        var layers = _builder.BuildCloudLayers(CreateMetar(), CreateWindsAloft(cloudCoverPercent: 0, relativeHumidity: 90));

        Assert.Contains(layers, l => l.Density >= 0.6 && l.BaseMeters >= 2000);
    }

    [Fact]
    public void BuildCloudLayers_LowCloudCoverAndLowHumidity_OnlyMetarLayer()
    {
        var layers = _builder.BuildCloudLayers(CreateMetar(), CreateWindsAloft(cloudCoverPercent: 10, relativeHumidity: 10));

        Assert.Single(layers);
    }

    [Fact]
    public void BuildCloudLayers_WithFogPhenomenon_SynthesizesSurfaceDeck()
    {
        var metar = new MetarData
        {
            StationId = "EGLL",
            RawText = "EGLL 120650Z 00000KT 0300 FG VV/// 04/04 Q1022",
            VisibilityMeters = 300,
            WeatherConditions = new List<string> { "FG" }
        };

        var layers = _builder.BuildCloudLayers(metar, null, stationElevationFeet: 83);

        Assert.NotEmpty(layers);
        var surfaceFog = layers.First();
        Assert.Equal(0, surfaceFog.BaseFeetAgl);
        Assert.Equal(400, surfaceFog.TopFeetAgl);
        Assert.True(surfaceFog.Density >= 0.9);
        Assert.True(surfaceFog.Scattering <= 0.05);
        Assert.Equal(CloudType.ST, surfaceFog.Type);
    }

    [Fact]
    public void BuildCloudLayers_WithLowVisibility_SynthesizesSurfaceDeck()
    {
        var metar = new MetarData
        {
            StationId = "KJFK",
            RawText = "KJFK 120650Z 00000KT 1/2SM BR 10/10 A2992",
            VisibilityMeters = 800
        };

        var layers = _builder.BuildCloudLayers(metar, null, stationElevationFeet: 13);

        Assert.Contains(layers, l => l.BaseFeetAgl == 0 && l.Density >= 0.9);
    }

    [Fact]
    public void PrioritizeCloudLayers_PreservesAircraftEnclosingLayer()
    {
        var layers = new List<CloudLayer>
        {
            new() { BaseMeters = 300, TopMeters = 600, Density = 0.5 },    // ~1000-2000 ft
            new() { BaseMeters = 3000, TopMeters = 4000, Density = 0.6 },  // ~10000-13000 ft
            new() { BaseMeters = 7600, TopMeters = 8500, Density = 0.7 },  // ~25000-28000 ft
            new() { BaseMeters = 10600, TopMeters = 11500, Density = 0.4 } // ~35000-38000 ft
        };

        // Aircraft at FL260 (26,000 ft)
        var prioritized = CloudLayerBuilder.PrioritizeCloudLayers(layers, aircraftAltitudeFeet: 26000, maxSlots: 3);

        Assert.Equal(3, prioritized.Count);
        // Lowest layer must be preserved
        Assert.Equal(300, prioritized[0].BaseMeters);
        // Aircraft enclosing layer must be preserved
        Assert.Contains(prioritized, l => l.BaseMeters == 7600);
    }

    [Fact]
    public void BuildCloudLayers_MultipleMetarAndUpperAirDecks_PreservesAllDistinctLayers()
    {
        var metar = new MetarData
        {
            StationId = "HECA",
            RawText = "HECA 291200Z 14006KT 9999 FEW020 SCT035 BKN055 23/09 Q1013",
            Clouds = new List<MetarCloud>
            {
                new() { Coverage = "FEW", BaseFeet = 2000, Type = "FEW" },
                new() { Coverage = "SCT", BaseFeet = 3500, Type = "SCT" },
                new() { Coverage = "BKN", BaseFeet = 5500, Type = "BKN" }
            }
        };

        var windsAloft = new WindsAloftData
        {
            PressureLevels = new List<PressureLevelData>
            {
                new() { PressureHpa = 700, AltitudeMeters = 3100, AltitudeFeet = 3100 / WeatherUnits.FeetToMeters, CloudCoverPercent = 40, RelativeHumidity = 65 },
                new() { PressureHpa = 500, AltitudeMeters = 5600, AltitudeFeet = 5600 / WeatherUnits.FeetToMeters, CloudCoverPercent = 65, RelativeHumidity = 75 },
                new() { PressureHpa = 300, AltitudeMeters = 9200, AltitudeFeet = 9200 / WeatherUnits.FeetToMeters, CloudCoverPercent = 20, RelativeHumidity = 55 }
            }
        };

        var layers = _builder.BuildCloudLayers(metar, windsAloft, stationElevationFeet: 382);

        // 3 METAR layers + 3 upper-air layers = 6 distinct layers (none collapsed into a single deck)
        Assert.Equal(6, layers.Count);
        Assert.True(layers.Zip(layers.Skip(1), (a, b) => a.BaseMeters < b.BaseMeters).All(x => x));
    }

    [Fact]
    public void SmoothingPipeline_FadeIn_PreservesLowCoverageFewCloudLayers()
    {
        var pipeline = new SkyWeave.Core.Services.SmoothingPipeline();
        var toLayers = new List<CloudLayer>
        {
            new() { BaseMeters = 650, TopMeters = 950, Density = 0.2, CoveragePercent = 0.15, Type = CloudType.FEW },
            new() { BaseMeters = 1200, TopMeters = 1800, Density = 0.4, CoveragePercent = 0.35, Type = CloudType.SCT },
            new() { BaseMeters = 3100, TopMeters = 3900, Density = 0.7, CoveragePercent = 0.70, Type = CloudType.BKN }
        };

        var smoothed = pipeline.InterpolateCloudLayers(new List<CloudLayer>(), toLayers, 0.25);

        Assert.Equal(3, smoothed.Count);
    }

    [Fact]
    public void BuildCloudLayers_HighHumidityNearSurfacePressureLevel_DoesNotCreateRunwayFogBelowMetarCloudBase()
    {
        var metar = new MetarData
        {
            StationId = "KSFO",
            RawText = "METAR KSFO 011356Z 35013KT 10SM FEW008 BKN030 BKN090 13/12 A2962 RMK AO2 SLP030 T01330117",
            VisibilityMeters = 16093,
            Clouds = new List<MetarCloud>
            {
                new() { Coverage = "FEW", BaseFeet = 800, Type = "FEW" },
                new() { Coverage = "BKN", BaseFeet = 3000, Type = "BKN" },
                new() { Coverage = "BKN", BaseFeet = 9000, Type = "BKN" }
            }
        };

        var windsAloft = new WindsAloftData
        {
            PressureLevels = new List<PressureLevelData>
            {
                new() { PressureHpa = 1000, AltitudeMeters = 26, AltitudeFeet = 26 / WeatherUnits.FeetToMeters, CloudCoverPercent = 80, RelativeHumidity = 92 },
                new() { PressureHpa = 500, AltitudeMeters = 5500, AltitudeFeet = 5500 / WeatherUnits.FeetToMeters, CloudCoverPercent = 50, RelativeHumidity = 65 }
            }
        };

        var layers = _builder.BuildCloudLayers(metar, windsAloft, stationElevationFeet: 13);

        Assert.True(layers.All(l => l.BaseFeetAgl >= 750));
        Assert.Equal(800, layers.First().BaseFeetAgl);
        Assert.Equal(CloudType.FEW, layers.First().Type);
        Assert.Contains(layers, l => l.BaseMeters >= 4500);
    }

    [Fact]
    public void BuildCloudLayers_NoMetarCloudsAndGoodVisibility_BlocksGroundHuggingModelCloud()
    {
        var metar = new MetarData
        {
            StationId = "KSFO",
            RawText = "METAR KSFO 011356Z 35013KT 10SM 13/12 A2962",
            VisibilityMeters = 16093
        };

        var windsAloft = new WindsAloftData
        {
            PressureLevels = new List<PressureLevelData>
            {
                new() { PressureHpa = 1000, AltitudeMeters = 26, AltitudeFeet = 26 / WeatherUnits.FeetToMeters, CloudCoverPercent = 5, RelativeHumidity = 95 }
            }
        };

        var layers = _builder.BuildCloudLayers(metar, windsAloft, stationElevationFeet: 13);

        Assert.True(layers.All(l => l.BaseMeters >= 13 * WeatherUnits.FeetToMeters + 150.0));
        Assert.Empty(layers);
    }
}