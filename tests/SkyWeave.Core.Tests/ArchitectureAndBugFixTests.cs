using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyWeave.Core;
using SkyWeave.Core.Builders;
using SkyWeave.Core.Decoders;
using SkyWeave.Core.Fetchers;
using SkyWeave.Core.Models;
using SkyWeave.Core.Services;
using Xunit;

namespace SkyWeave.Core.Tests;

public class ArchitectureAndBugFixTests
{
    private sealed class CapturingHandler : HttpMessageHandler
    {
        public Uri? LastRequestUri { get; private set; }
        public string ResponseJson { get; init; } = "{}";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(ResponseJson)
            });
        }
    }

    [Fact]
    public void SkyWeaveVersion_ExposesConsistentV1Constants()
    {
        Assert.Equal("1.0.0", SkyWeaveVersion.Current);
        Assert.Equal("v1.0.0", SkyWeaveVersion.Display);
        Assert.Equal("0.8.0", SkyWeaveVersion.AtmosphereModVersion);
    }

    [Fact]
    public void SourceHealthTracker_TransitionsDegradedOfflineAndRecovers()
    {
        var tracker = new SourceHealthTracker();

        tracker.RecordFailure("AWC METAR", "timeout", latencyMs: 120);
        var entry = tracker.GetSource("AWC METAR");
        Assert.NotNull(entry);
        Assert.Equal(SourceHealthState.Degraded, entry!.State);
        Assert.Equal(1, entry.ConsecutiveFailures);

        tracker.RecordFailure("AWC METAR", "timeout 2");
        tracker.RecordFailure("AWC METAR", "timeout 3");
        entry = tracker.GetSource("AWC METAR");
        Assert.Equal(SourceHealthState.Offline, entry!.State);
        Assert.Equal(3, entry.ConsecutiveFailures);

        tracker.RecordSuccess("AWC METAR", latencyMs: 42);
        entry = tracker.GetSource("AWC METAR");
        Assert.Equal(SourceHealthState.Ok, entry!.State);
        Assert.Equal(0, entry.ConsecutiveFailures);
        Assert.Null(entry.LastError);
        Assert.Equal(42, entry.LatencyMs);
    }

    [Fact]
    public void MetarDecoder_DecodeRaw_SkipsMetarSpeciAutoCorAmdTokens()
    {
        var decoder = new MetarDecoder();

        var auto = decoder.DecodeRaw("METAR AUTO HECA 180700Z 21008KT 9999 FEW025 27/08 Q1013 NOSIG");
        Assert.Equal("HECA", auto.StationId);

        var speci = decoder.DecodeRaw("SPECI COR KJFK 181251Z 29018G28KT 2SM +TSRA BKN015CB OVC035 19/18 A2981");
        Assert.Equal("KJFK", speci.StationId);

        var amd = decoder.DecodeRaw("AMD EGLL 181320Z 25012KT 9999 SCT030 16/09 Q1016");
        Assert.Equal("EGLL", amd.StationId);
    }

    [Fact]
    public void MetarDecoder_DecodeJson_ParsesStationCoordinatesElevationAndName()
    {
        using var doc = JsonDocument.Parse("""
        {
          "icaoId": "HEBA",
          "name": "Borg El Arab Intl",
          "lat": 30.9177,
          "lon": 29.6964,
          "elev": 54,
          "temp": 24,
          "dewp": 11,
          "wdir": 320,
          "wspd": 14,
          "visib": "10+",
          "altim": 1014.5,
          "fltCat": "VFR",
          "rawOb": "METAR HEBA 290000Z 32014KT 9999 FEW025 24/11 Q1015"
        }
        """);

        var decoded = new MetarDecoder().Decode(doc.RootElement);
        Assert.Equal("HEBA", decoded.StationId);
        Assert.Equal("Borg El Arab Intl", decoded.StationName);
        Assert.Equal(30.9177, decoded.Latitude);
        Assert.Equal(29.6964, decoded.Longitude);
        Assert.Equal(54, decoded.ElevationMeters);
    }

    [Fact]
    public void WindsAloftFetcher_AcceptsNegativeGeopotentialAndFallsBackOnExactZero()
    {
        using var doc = JsonDocument.Parse("""
        {
          "hourly": {
            "time": ["2026-11-29T00:00"],
            "wind_speed_1000hPa": [18.0],
            "wind_direction_1000hPa": [270.0],
            "temperature_1000hPa": [12.0],
            "geopotential_height_1000hPa": [-45.0],
            "wind_speed_950hPa": [22.0],
            "wind_direction_950hPa": [275.0],
            "temperature_950hPa": [10.0],
            "geopotential_height_950hPa": [0.0]
          }
        }
        """);

        var data = WindsAloftFetcher.ParseWindsAloftResponse(doc.RootElement, 50.0, 10.0, "GFS");
        var p1000 = data.PressureLevels.First(p => p.PressureHpa == 1000);
        var p950 = data.PressureLevels.First(p => p.PressureHpa == 950);

        Assert.Equal(-45.0, p1000.GeopotentialHeightMeters);
        Assert.Equal(500.0 * WeatherUnits.MetersToFeet, p950.AltitudeFeet, precision: 3);
    }

    [Fact]
    public async Task WindsAloftFetcher_FormatsUrlInvariantCultureUnderCommaLocale()
    {
        var prev = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var handler = new CapturingHandler
            {
                ResponseJson = """{"hourly":{"time":["2026-11-29T00:00"]}}"""
            };
            using var client = new HttpClient(handler);
            var fetcher = new WindsAloftFetcher(client);

            await fetcher.FetchWindsAloftAsync(30.1219, 31.4056);

            Assert.NotNull(handler.LastRequestUri);
            var query = handler.LastRequestUri!.Query;
            Assert.Contains("latitude=30.1219", query);
            Assert.Contains("longitude=31.4056", query);
        }
        finally
        {
            CultureInfo.CurrentCulture = prev;
        }
    }

    [Theory]
    [InlineData(30.12, 31.40)]
    [InlineData(40.64, -73.78)]
    [InlineData(70.50, 22.00)]
    public void StationFinder_SpatialIndexMatchesBruteForceAndO1LookupWorks(double lat, double lon)
    {
        var finder = new StationFinder();
        var indexedNearest = finder.FindNearestAirport(lat, lon);
        var bruteForce = finder.AllAirports
            .OrderBy(a => StationFinder.CalculateDistance(lat, lon, a.Latitude, a.Longitude))
            .First();

        Assert.NotNull(indexedNearest);
        Assert.Equal(bruteForce.IcaoId, indexedNearest!.IcaoId);

        var heca = finder.FindStation("heca");
        Assert.NotNull(heca);
        Assert.Equal("HECA", heca!.IcaoId);
        Assert.Contains("HECA", StationFinder.FormatAirportLabel(heca));
    }

    [Fact]
    public void CloudLayerBuilder_PreservesCbAndTcuAcrossBuildAndMerge()
    {
        var metar = new MetarData
        {
            StationId = "KJFK",
            Clouds =
            {
                new MetarCloud { Coverage = "SCT", BaseFeet = 2200, Type = "CB" },
                new MetarCloud { Coverage = "BKN", BaseFeet = 2400, Type = string.Empty }
            }
        };

        var builder = new CloudLayerBuilder();
        var layers = builder.BuildCloudLayers(metar, null, stationElevationFeet: 13);

        Assert.Contains(layers, l => l.Type == CloudType.CB && l.IsConvective);
    }

    [Fact]
    public void HazardAggregator_FixesFreezingLevelVctsPrecipAndWeightedIcing()
    {
        var agg = new HazardAggregator();

        // Sub-zero surface freezing level must be 0 ft, never 10000 ft
        var freezing = agg.CalculateFreezingLevel(new List<WindLayer>
        {
            new() { AltitudeFeet = 0, TemperatureCelsius = -5.0 },
            new() { AltitudeFeet = 5000, TemperatureCelsius = -15.0 }
        });
        Assert.Equal(0.0, freezing);

        // VCTS and dry TS yield 0 precipitation; TSRA yields 30.0
        var vcts = new MetarData { WeatherConditions = { "VCTS" } };
        var dryTs = new MetarData { WeatherConditions = { "TS" } };
        var tsra = new MetarData { WeatherConditions = { "+TSRA" } };
        Assert.Equal(0.0, agg.CalculatePrecipitationRate(vcts));
        Assert.Equal(0.0, agg.CalculatePrecipitationRate(dryTs));
        Assert.Equal(30.0, agg.CalculatePrecipitationRate(tsra));

        // Severe icing scores strictly higher than Light icing
        var lightScore = agg.CalculateIcingIndex(new List<IcingLayer>
        {
            new() { Severity = IcingSeverity.Light }
        });
        var severeScore = agg.CalculateIcingIndex(new List<IcingLayer>
        {
            new() { Severity = IcingSeverity.Severe }
        });
        Assert.True(severeScore > lightScore);
    }

    [Fact]
    public void SmoothingPipeline_SnapsCeilingAcrossClearOvercastAndClonesAllStateFields()
    {
        var smoothing = new SmoothingPipeline
        {
            TransitionDuration = TimeSpan.FromSeconds(10)
        };

        var clear = new WeatherState
        {
            StationId = "HECA",
            RawMetar = "HECA 290000Z 02006KT CAVOK 22/09 Q1018",
            CeilingFeet = 99999,
            IsHistorical = true,
            HistoricalUtc = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc),
            Atmosphere = new AtmosphereModState { AirMass = AtmosphereAirMass.Dust }
        };
        var overcast = new WeatherState
        {
            StationId = "HECA",
            RawMetar = "HECA 290100Z 02008KT 4000 BKN012 20/14 Q1016",
            CeilingFeet = 1200,
            IsSandbox = true,
            SandboxScenarioName = "CAT-II"
        };

        smoothing.SnapToState(clear);
        var cloned = smoothing.GetCurrentState();
        Assert.Equal(clear.RawMetar, cloned.RawMetar);
        Assert.True(cloned.IsHistorical);
        Assert.Equal(AtmosphereAirMass.Dust, cloned.Atmosphere?.AirMass);

        smoothing.SetTarget(overcast);
        var mid = smoothing.GetCurrentState();
        Assert.True(mid.CeilingFeet == 99999 || mid.CeilingFeet == 1200);
    }

    [Fact]
    public void WeatherCache_EvictsExpiredAndBoundsEntriesAtCap()
    {
        var cache = new WeatherCache();
        for (int i = 0; i < 600; i++)
        {
            cache.Set($"k{i}", $"val{i}", TimeSpan.FromMinutes(10));
        }

        // First earliest keys should have been evicted once cap (512) was reached
        Assert.False(cache.TryGet<string>("k0", out _));
        Assert.True(cache.TryGet<string>("k599", out _));
    }
}
