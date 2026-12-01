using System;
using System.Linq;
using System.Threading.Tasks;
using SkyWeave.Api;
using SkyWeave.Core.Models;
using SkyWeave.Core.Services;

namespace SkyWeave.App.Services;

/// <summary>
/// Manages the local/LAN WeatherApiServer (Web EFB + OBS Overlay + In-Sim companion API)
/// with automatic port fallback across [54170..54172].
/// </summary>
public sealed class EfbHostService : IAsyncDisposable
{
    private static readonly int[] CandidatePorts = [54170, 54171, 54172];

    private readonly WeatherEngine _engine;
    private readonly EngineWeatherDataProvider _provider;
    private readonly SessionLogService _log;
    private WeatherApiServer? _server;

    public bool IsRunning => _server?.IsRunning == true;
    public int ActivePort { get; private set; } = WeatherApiServer.DefaultPort;
    public string LocalUrl => $"http://127.0.0.1:{ActivePort}";
    public string LanUrl { get; private set; } = string.Empty;
    public string StatusText { get; private set; } = "Stopped";

    public event Action? StatusChanged;
    public event EventHandler<AtmosphereModTunables>? AtmosphereSettingsUpdated;

    public EfbHostService(WeatherEngine engine, EngineWeatherDataProvider provider, SessionLogService log)
    {
        _engine = engine;
        _provider = provider;
        _log = log;
        WeatherApiServer.AtmosphereSettingsUpdated += OnApiAtmosphereSettingsUpdated;
    }

    private void OnApiAtmosphereSettingsUpdated(object? sender, AtmosphereModTunables tunables)
    {
        AtmosphereSettingsUpdated?.Invoke(sender, tunables);
    }

    public async Task StartAsync(bool allowLanAccess)
    {
        await StopAsync();

        foreach (var port in CandidatePorts)
        {
            WeatherApiServer? candidate = null;
            try
            {
                candidate = new WeatherApiServer(
                    customProvider: _provider,
                    customEngine: _engine,
                    allowPositionOverride: true,
                    allowLanAccess: allowLanAccess,
                    port: port);

                await candidate.StartAsync();

                _server = candidate;
                ActivePort = port;
                LanUrl = allowLanAccess
                    ? (EfbConnectionHelper.GetLanUrls(port).FirstOrDefault() ?? LocalUrl)
                    : LocalUrl;
                StatusText = allowLanAccess
                    ? $"Online (LAN) : {port}"
                    : $"Online (Local) : {port}";
                _log.Log($"EFB Companion API active on {LocalUrl}{(allowLanAccess ? $" (LAN: {LanUrl})" : "")}", "EFB", "OK");
                StatusChanged?.Invoke();
                return;
            }
            catch (Exception ex)
            {
                if (candidate != null)
                {
                    try { await candidate.DisposeAsync(); } catch { }
                }

                if (candidate?.IsPortConflict == true || EfbConnectionHelper.IsPortConflictException(ex))
                {
                    _log.Log($"EFB port {port} busy; probing next fallback port...", "EFB", "WARN");
                    continue;
                }

                StatusText = $"Faulted ({ex.Message})";
                _log.Log($"EFB server failed on port {port}: {ex.Message}", "EFB", "ERR");
                StatusChanged?.Invoke();
                return;
            }
        }

        StatusText = "Faulted (All ports 54170-54172 busy)";
        _log.Log("All EFB candidate ports (54170-54172) are occupied.", "EFB", "ERR");
        StatusChanged?.Invoke();
    }

    public async Task StopAsync()
    {
        if (_server != null)
        {
            try
            {
                await _server.StopAsync();
                await _server.DisposeAsync();
            }
            catch { }
            _server = null;
        }
        StatusText = "Stopped";
        StatusChanged?.Invoke();
    }

    public async ValueTask DisposeAsync()
    {
        WeatherApiServer.AtmosphereSettingsUpdated -= OnApiAtmosphereSettingsUpdated;
        await StopAsync();
    }
}
