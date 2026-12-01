using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using SkyWeave.Core;
using Xunit;

namespace SkyWeave.Api.Tests;

public class NewArchitectureEndpointTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;
    private TestWeatherDataProvider _testProvider = null!;

    public async Task InitializeAsync()
    {
        _testProvider = new TestWeatherDataProvider();
        _app = WeatherApiServer.BuildWebApplication(
            args: null,
            customProvider: _testProvider,
            customEngine: null,
            listenUrl: "http://127.0.0.1:0");

        await _app.StartAsync();

        var server = _app.Services.GetRequiredService<IServer>();
        var addressesFeature = server.Features.Get<IServerAddressesFeature>();
        var baseAddress = addressesFeature?.Addresses.First() ?? "http://127.0.0.1:54170";
        _client = new HttpClient { BaseAddress = new Uri(baseAddress) };
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.StopAsync();
        await _app.DisposeAsync();
    }

    [Fact]
    public async Task SourcesHealthEndpoint_Returns200JsonArray()
    {
        var res = await _client.GetAsync("/api/sources/health");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        using var doc = await res.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.NotNull(doc);
        Assert.Equal(JsonValueKind.Array, doc!.RootElement.ValueKind);
    }

    [Fact]
    public async Task EfbSnapshotAlias_MatchesEfbEndpoint()
    {
        var primary = await _client.GetAsync("/api/efb");
        var alias = await _client.GetAsync("/api/efb/snapshot");

        Assert.Equal(HttpStatusCode.OK, primary.StatusCode);
        Assert.Equal(HttpStatusCode.OK, alias.StatusCode);

        using var doc1 = await primary.Content.ReadFromJsonAsync<JsonDocument>();
        using var doc2 = await alias.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.Equal(
            doc1!.RootElement.GetProperty("stationId").GetString(),
            doc2!.RootElement.GetProperty("stationId").GetString());
    }

    [Fact]
    public async Task OverlayEndpoint_FetchesLiveEfbEndpoint()
    {
        var res = await _client.GetAsync("/overlay");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var html = await res.Content.ReadAsStringAsync();

        Assert.Contains("fetch('/api/efb')", html);
        Assert.DoesNotContain("/api/efb/snapshot", html);
    }

    [Fact]
    public async Task SnapshotEndpoint_WithCacheBustQuery_DoesNotMutateWithImgTag()
    {
        var prevTagProvider = WeatherApiServer.HotPatchTagProvider;
        var prevPatched = WeatherApiServer.BridgePanelPatched;
        try
        {
            WeatherApiServer.BridgePanelPatched = false;
            WeatherApiServer.HotPatchTagProvider = () => "<IMG src=\"x\" onerror=\"eval(1)\">";

            var res = await _client.GetAsync("/api/snapshot?_=123456");
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            var body = await res.Content.ReadAsStringAsync();

            Assert.DoesNotContain("<IMG", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("onerror=", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            WeatherApiServer.HotPatchTagProvider = prevTagProvider;
            WeatherApiServer.BridgePanelPatched = prevPatched;
        }
    }

    [Fact]
    public async Task HealthAndStatus_ReportSkyWeaveV1Version()
    {
        var healthRes = await _client.GetAsync("/health");
        var statusRes = await _client.GetAsync("/api/status");

        Assert.Equal(HttpStatusCode.OK, healthRes.StatusCode);
        Assert.Equal(HttpStatusCode.OK, statusRes.StatusCode);

        using var hDoc = await healthRes.Content.ReadFromJsonAsync<JsonDocument>();
        using var sDoc = await statusRes.Content.ReadFromJsonAsync<JsonDocument>();

        Assert.Equal(SkyWeaveVersion.Current, hDoc!.RootElement.GetProperty("version").GetString());
        Assert.Equal(SkyWeaveVersion.Current, sDoc!.RootElement.GetProperty("version").GetString());
    }

    [Fact]
    public async Task StartAsync_Restart_PreservesCustomWwwrootOverride()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"skyweave-wwwroot-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            File.WriteAllText(Path.Combine(tempDir, "index.html"), "<html><body>v1-custom-wwwroot</body></html>");

            await using var server = new WeatherApiServer(
                customProvider: new TestWeatherDataProvider(),
                listenUrl: "http://127.0.0.1:0",
                wwwrootDirOverride: tempDir);

            await server.StartAsync();
            await server.StopAsync();
            await server.StartAsync();

            Assert.True(server.HasStaticAssets);

            var addresses = server.App.Services.GetRequiredService<IServer>()
                .Features.Get<IServerAddressesFeature>()!.Addresses;
            using var client = new HttpClient { BaseAddress = new Uri(addresses.First()) };
            var rootHtml = await client.GetStringAsync("/");
            Assert.Contains("v1-custom-wwwroot", rootHtml);
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }
}
