using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using SkyWeave.Core.Models;
using Xunit;

namespace SkyWeave.Api.Tests;

public class Wave2EndpointTests : IAsyncLifetime
{
    private WebApplication? _app;
    private HttpClient? _client;
    private TestWeatherDataProvider? _provider;
    private const int TestPort = 54219;

    public async Task InitializeAsync()
    {
        _provider = new TestWeatherDataProvider();
        _app = WeatherApiServer.BuildWebApplication(
            args: null,
            customProvider: _provider,
            customEngine: null,
            listenUrl: $"http://127.0.0.1:{TestPort}",
            allowPositionOverride: true,
            allowLanAccess: false,
            port: TestPort);

        await _app.StartAsync();
        _client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{TestPort}") };
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_app != null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }

    [Fact]
    public async Task ModeEndpoints_GetAndSwitchAllThreeOperationModes()
    {
        var initial = await _client!.GetAsync("/api/mode");
        Assert.Equal(HttpStatusCode.OK, initial.StatusCode);

        var postDirect = await _client.PostAsJsonAsync("/api/mode", new { mode = "SkyWeaveDirect" });
        Assert.Equal(HttpStatusCode.OK, postDirect.StatusCode);
        var directJson = await postDirect.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("SkyWeaveDirect", directJson.GetProperty("mode").GetString());
        Assert.Equal("DIRECT", directJson.GetProperty("badge").GetString());
        Assert.Equal(SkyWeaveOperationMode.SkyWeaveDirect, _provider!.OperationMode);

        var postInvalid = await _client.PostAsJsonAsync("/api/mode", new { mode = "InvalidModeName" });
        Assert.Equal(HttpStatusCode.BadRequest, postInvalid.StatusCode);

        var snapRes = await _client.GetAsync("/api/snapshot");
        Assert.Equal(HttpStatusCode.OK, snapRes.StatusCode);
        var snapJson = await snapRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("SkyWeaveDirect", snapJson.GetProperty("operationMode").GetString());

        var postAtmo = await _client.PostAsJsonAsync("/api/mode", new { mode = "AtmosphereOnly" });
        Assert.Equal(HttpStatusCode.OK, postAtmo.StatusCode);
        var snapAtmo = await _client.GetFromJsonAsync<JsonElement>("/api/snapshot");
        Assert.Equal("AtmosphereOnly", snapAtmo.GetProperty("operationMode").GetString());
    }

    [Fact]
    public async Task SeasonalAtmosphereEndpoints_ListAndApplyPresets()
    {
        var getRes = await _client!.GetAsync("/api/atmosphere/seasonal");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);
        var getJson = await getRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(16, getJson.GetProperty("slots").GetArrayLength());

        var postRes = await _client.PostAsJsonAsync("/api/atmosphere/seasonal", new
        {
            autoEnabled = false,
            season = "Winter",
            timeOfDay = "Night"
        });
        Assert.Equal(HttpStatusCode.OK, postRes.StatusCode);
        var postJson = await postRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(postJson.GetProperty("autoSeasonalEnabled").GetBoolean());
        Assert.Equal("Winter", postJson.GetProperty("activeSeason").GetString());
        Assert.Equal("Night", postJson.GetProperty("activeTimeOfDay").GetString());
    }

    [Fact]
    public async Task CyclonesAndSatelliteEndpoints_ReturnMapOverlayData()
    {
        _provider!.MockCyclones.Add(new TropicalCyclone
        {
            Id = "AL01",
            Name = "ALPHA",
            Classification = "TS",
            Latitude = 22.5,
            Longitude = -65.0,
            IntensityKnots = 55,
            PressureMb = 994
        });

        var cycRes = await _client!.GetAsync("/api/cyclones");
        Assert.Equal(HttpStatusCode.OK, cycRes.StatusCode);
        var cycJson = await cycRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, cycJson.GetProperty("count").GetInt32());

        var satRes = await _client.GetAsync("/api/satellite/config?lat=51.5&lon=-0.1&provider=Auto");
        Assert.Equal(HttpStatusCode.OK, satRes.StatusCode);
        var satJson = await satRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("EumetsatMeteosatIr", satJson.GetProperty("resolvedProvider").GetString());
        Assert.True(satJson.GetProperty("isMapOverlayOnly").GetBoolean());
    }
}
