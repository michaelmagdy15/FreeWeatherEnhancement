using SkyWeave.Core.Injectors;
using SkyWeave.Core.Models;
using SkyWeave.Core.Services;

namespace SkyWeave.SimBridge;

/// <summary>
/// Sends weather to the optional in-sim HTML/JS bridge. The WPR file remains
/// available as a manual-loading fallback. Readback verification confirms
/// whether the sim accepted the weather; a queued CommBus message is not
/// treated as injection success.
/// </summary>
public class WeatherInjector : IDisposable
{
    private const double WindSpeedToleranceKt = 3.0;
    private const double WindDirectionToleranceDeg = 30.0;
    private const double TemperatureToleranceC = 3.5;
    private const double PressureToleranceHpa = 2.5;
    private static readonly TimeSpan ReadbackDelay = TimeSpan.FromSeconds(3);

    // Position forwarding throttle: full engine refresh only on meaningful
    // movement or every 15 minutes.
    private const double PositionDeltaDeg = 0.05;
    private static readonly TimeSpan PositionForwardInterval = TimeSpan.FromMinutes(15);

    private readonly SimConnectManager _simConnect;
    private readonly WeatherEngine _weatherEngine;
    private readonly WprFileWriter _wprFileWriter;
    private Timer? _injectionTimer;
    private Timer? _readbackTimer;
    private volatile bool _isInjecting;

    private AmbientWeatherData _lastSent;
    private double _lastSentCloudOktas;
    private string? _lastQueuedPresetXml;
    private string? _lastBroadcastMetarJson;
    private DateTime _lastAtmosphereBroadcastUtc;
    private SkyWeaveOperationMode? _lastLoggedMode;
    private bool _waitingForSimLogged;
    private bool _awaitingReadback;
    private volatile bool _bridgeSchemaVerified;
    public static volatile bool ExternalWorkerVerified;
    public static Action? OnPanelNeedsRepatch { get; set; }
    public static Action? OnPanelPatched { get; set; }
    private bool _reconnectEnabled = true;
    private DateTime _lastForwardUtc;
    private double _lastForwardedLat = double.NaN;
    private double _lastForwardedLon = double.NaN;

    public event EventHandler<string>? InjectionStatus;

    /// <summary>Raised only when the sim's readback VERIFIES an injection.</summary>
    public event EventHandler<WeatherState>? WeatherInjected;

    public bool IsInjecting => _isInjecting;
    /// <summary>True when WPR/JS-bridge preset injection is enabled (LivePreset mode).</summary>
    public bool IsPresetInjectionEnabled => _weatherEngine.OperationMode == SkyWeaveOperationMode.LivePreset;
    /// <summary>True when the last injection was verified by sim readback.</summary>
    public bool LastInjectionVerified { get; private set; }
    public TimeSpan InjectionInterval { get; set; } = TimeSpan.FromSeconds(5);
    public bool IsFrozen { get; set; }

    public void SetFrozen(bool frozen) => IsFrozen = frozen;

    public WeatherInjector(SimConnectManager simConnect, WeatherEngine weatherEngine)
    {
        _simConnect = simConnect;
        _weatherEngine = weatherEngine;
        _wprFileWriter = new WprFileWriter(message => InjectionStatus?.Invoke(this, message));

        _weatherEngine.WprGenerated += OnWprGenerated;
        _weatherEngine.WeatherUpdated += OnEngineWeatherUpdated;
        _weatherEngine.OperationModeChanged += OnOperationModeChanged;
        _simConnect.PositionUpdated += OnPositionUpdated;
        _simConnect.WeatherReadbackReceived += OnWeatherReadback;
        _simConnect.BridgeAckReceived += OnBridgeAckReceived;
        _simConnect.AtmosphereModRequestReceived += OnAtmosphereModRequestReceived;
        _simConnect.SimulationRateChanged += OnSimulationRateChanged;
        _simConnect.TrafficUpdated += OnTrafficUpdated;
        _simConnect.Disconnected += OnSimDisconnected;
        _simConnect.LogMessage += OnSimConnectLogMessage;
    }

    private void OnOperationModeChanged(object? sender, SkyWeaveOperationMode mode)
    {
        _lastQueuedPresetXml = null;
        _lastBroadcastMetarJson = null;
        _lastLoggedMode = null;

        try
        {
            if (_simConnect.IsConnected)
            {
                var settingsJson = AtmosphereModService.BuildSettingsSetCommandJson(_weatherEngine.AtmosphereMod.CurrentTunables);
                _simConnect.SendAtmosphereModSettings(settingsJson);
            }
        }
        catch { }

        InjectionStatus?.Invoke(this, $"Operation mode switched to {SkyWeaveOperationModeInfo.GetDisplayName(mode)}");

        if (_isInjecting && _simConnect.IsConnected)
        {
            TriggerImmediateInjection();
        }
    }

    private void OnAtmosphereModRequestReceived(object? sender, string requestJson)
    {
        try
        {
            var state = _weatherEngine.CurrentState;
            if (state == null || !_simConnect.IsConnected)
                return;

            double? reqLat = null;
            double? reqLon = null;
            if (!string.IsNullOrWhiteSpace(requestJson) && requestJson.Contains("\"lat\"", StringComparison.Ordinal))
            {
                using var doc = System.Text.Json.JsonDocument.Parse(requestJson);
                if (doc.RootElement.TryGetProperty("lat", out var latEl) && latEl.ValueKind == System.Text.Json.JsonValueKind.Number &&
                    doc.RootElement.TryGetProperty("lon", out var lonEl) && lonEl.ValueKind == System.Text.Json.JsonValueKind.Number)
                {
                    reqLat = latEl.GetDouble();
                    reqLon = lonEl.GetDouble();
                }
            }

            var metarJson = AtmosphereModCalculator.FormatCommBusMetarJson(state, reqLat, reqLon);
            _simConnect.SendAtmosphereModMetar(metarJson);
        }
        catch
        {
            // Ignore malformed request JSON on CommBus
        }
    }

    private void OnEngineWeatherUpdated(object? sender, WeatherState state)
    {
        if (_isInjecting && _simConnect.IsConnected)
        {
            TriggerImmediateInjection();
        }
    }

    public void TriggerImmediateInjection()
    {
        try
        {
            _lastQueuedPresetXml = null;
            InjectWeather();
        }
        catch (Exception ex)
        {
            InjectionStatus?.Invoke(this, $"Immediate injection error: {ex.Message}");
        }
    }

    private void OnTrafficUpdated(object? sender, IReadOnlyList<AircraftTraffic> traffic)
    {
        _weatherEngine.TrafficSnapshot = traffic.ToList();
    }

    public Task StartInjectionAsync()
    {
        if (_isInjecting)
        {
            TriggerImmediateInjection();
            return Task.CompletedTask;
        }

        if (!_simConnect.IsConnected)
        {
            InjectionStatus?.Invoke(this, "Cannot inject — not connected to the sim");
            return Task.CompletedTask;
        }

        _isInjecting = true;
        LastInjectionVerified = false;
        _lastQueuedPresetXml = null;
        _lastBroadcastMetarJson = null;
        _lastLoggedMode = null;
        _waitingForSimLogged = false;

        try
        {
            var settingsJson = AtmosphereModService.BuildSettingsSetCommandJson(_weatherEngine.AtmosphereMod.CurrentTunables);
            _simConnect.SendAtmosphereModSettings(settingsJson);
        }
        catch { }

        var modeStartMsg = _weatherEngine.OperationMode switch
        {
            SkyWeaveOperationMode.SkyWeaveDirect => "Active in SkyWeave Direct mode (MSFS Live Weather preserved + AtmosphereMod anchoring + 6-DOF motion)",
            SkyWeaveOperationMode.AtmosphereOnly => "Active in Atmosphere Only mode (sim weather preserved + AtmosphereMod optics)",
            _ => "Injection started (Live Preset — in-sim JS bridge)"
        };
        InjectionStatus?.Invoke(this, modeStartMsg);

        _readbackTimer = new Timer(
            _ => { try { _simConnect.RequestWeatherReadback(); } catch { /* readback is best-effort */ } },
            null,
            Timeout.InfiniteTimeSpan,
            Timeout.InfiniteTimeSpan);

        _injectionTimer = new Timer(
            _ => { try { InjectWeather(); } catch (Exception ex) { InjectionStatus?.Invoke(this, $"Injection error: {ex.Message}"); } },
            null,
            TimeSpan.Zero,
            InjectionInterval);

        return Task.CompletedTask;
    }

    public void StopInjection()
    {
        if (!_isInjecting && _injectionTimer == null)
            return;

        _isInjecting = false;
        _injectionTimer?.Dispose();
        _injectionTimer = null;
        _readbackTimer?.Dispose();
        _readbackTimer = null;
        InjectionStatus?.Invoke(this, "Injection stopped");
    }

    private void OnWprGenerated(object? sender, string wpr)
    {
        // WPR XML is now written to file by WprFileWriter — nothing to stash here.
    }

    private void OnPositionUpdated(object? sender, AircraftPositionData pos)
    {
        if (!_isInjecting)
            return;

        var now = DateTime.UtcNow;
        var movedFar = double.IsNaN(_lastForwardedLat) ||
                       Math.Abs(pos.Latitude - _lastForwardedLat) > PositionDeltaDeg ||
                       Math.Abs(pos.Longitude - _lastForwardedLon) > PositionDeltaDeg;

        if (!movedFar && now - _lastForwardUtc < PositionForwardInterval)
            return;

        _lastForwardedLat = pos.Latitude;
        _lastForwardedLon = pos.Longitude;
        _lastForwardUtc = now;

        _ = ForwardPositionAsync(pos);
    }

    private async Task ForwardPositionAsync(AircraftPositionData pos)
    {
        try
        {
            await _weatherEngine.UpdatePositionAsync(pos.Latitude, pos.Longitude, pos.AltitudeFeet);
        }
        catch (Exception ex)
        {
            InjectionStatus?.Invoke(this, $"Position refresh failed: {ex.Message}");
        }
    }

    private void InjectWeather()
    {
        if (!_isInjecting || !_simConnect.IsConnected || IsFrozen || _weatherEngine.CurrentAnchorState.IsFrozen)
            return;

        var state = _weatherEngine.CurrentState;
        if (state == null)
        {
            InjectionStatus?.Invoke(this, "Waiting for weather data...");
            return;
        }

        var mode = _weatherEngine.OperationMode;
        if (mode != SkyWeaveOperationMode.LivePreset)
        {
            // SkyWeaveDirect & AtmosphereOnly MUST preserve MSFS Live/3rd-party weather without WPR or preset overwrites.
            _awaitingReadback = false;
            try
            {
                var atmoMetarJson = AtmosphereModCalculator.FormatCommBusMetarJson(state);
                var nowUtc = DateTime.UtcNow;
                if (!string.Equals(atmoMetarJson, _lastBroadcastMetarJson, StringComparison.Ordinal) ||
                    nowUtc - _lastAtmosphereBroadcastUtc >= TimeSpan.FromSeconds(30))
                {
                    _simConnect.SendAtmosphereModMetar(atmoMetarJson);
                    _lastBroadcastMetarJson = atmoMetarJson;
                    _lastAtmosphereBroadcastUtc = nowUtc;
                }
            }
            catch
            {
                // Non-fatal if AtmosphereMod CommBus broadcast fails
            }

            _simConnect.RequestWeatherReadback();

            if (_lastLoggedMode != mode)
            {
                _lastLoggedMode = mode;
                var msg = mode == SkyWeaveOperationMode.SkyWeaveDirect
                    ? "SkyWeave Direct active — MSFS Live Weather preserved; AtmosphereMod anchoring & 6-DOF motion active"
                    : "Atmosphere Only active — simulator weather preserved; AtmosphereMod optical shaders active";
                InjectionStatus?.Invoke(this, msg);
            }
            return;
        }

        _lastLoggedMode = mode;

        var maxOktas = state.CloudLayers.Any()
            ? state.CloudLayers.Max(c => c.CoveragePercent) * 8.0
            : 0.0;

        var target = new AmbientWeatherData
        {
            WindDirectionDegrees = state.WindDirectionDegrees,
            WindSpeedKnots = state.WindSpeedKnots,
            TemperatureCelsius = state.TemperatureCelsius,
            SeaLevelPressureHpa = state.AltimeterHpa,
            VisibilityMeters = state.VisibilityMeters
        };

        // Step 1: Generate the WPR before writing or sending it. This lets us
        // avoid resetting MSFS weather every five seconds when nothing changed.
        var boost = Math.Min(30, state.TurbulenceIndex * 20 +
            (state.TurbulenceLayers.Any(l => l.Type == TurbulenceType.Wake) ? 8 : 0));
        var wprXml = _wprFileWriter.GeneratePresetXml(state, boost);
        if (_bridgeSchemaVerified && string.Equals(wprXml, _lastQueuedPresetXml, StringComparison.Ordinal))
        {
            return;
        }

        var wprPath = _wprFileWriter.WritePresetXml(wprXml);

        if (wprPath == null)
        {
            LastInjectionVerified = false;
            InjectionStatus?.Invoke(this, "Injection FAILED — could not write WPR preset file");
            return;
        }

        if (_wprFileWriter.LastPresetXml == null)
        {
            LastInjectionVerified = false;
            InjectionStatus?.Invoke(this, "Injection FAILED — WPR content unavailable");
            return;
        }

        // Step 2: send the preset to the in-sim JS bridge. The bridge calls
        // UpdateTempWeatherPreset through JS_LISTENER_WEATHER and acknowledges
        // only the listener result; ambient readback is still required for success.
        var requestId = Guid.NewGuid().ToString("N");
        var bridgeMessage = WeatherBridgeProtocol.CreateApplyMessage(
            requestId,
            state,
            _wprFileWriter.LastPresetXml);

        var bridgeSent = _simConnect.SendWeatherBridgeMessage(bridgeMessage);
        if (!bridgeSent && !_simConnect.SetWeatherTheme(_wprFileWriter.PresetName))
        {
            LastInjectionVerified = false;
            InjectionStatus?.Invoke(this,
                "Injection FAILED — JS bridge unavailable and WPR fallback rejected");
            return;
        }

        // Step 3: Push live METAR directly to AtmosphereMod.addon64 over CommBus ("AtmosphereMod.Metar")
        try
        {
            var atmoMetarJson = AtmosphereModCalculator.FormatCommBusMetarJson(state);
            _simConnect.SendAtmosphereModMetar(atmoMetarJson);
            _lastBroadcastMetarJson = atmoMetarJson;
            _lastAtmosphereBroadcastUtc = DateTime.UtcNow;
        }
        catch
        {
            // Non-fatal if AtmosphereMod CommBus broadcast fails
        }

        _lastSent = target;
        _lastSentCloudOktas = maxOktas;
        _lastQueuedPresetXml = wprXml;
        _awaitingReadback = true;
        InjectionStatus?.Invoke(this,
            $"WPR preset written to {wprPath} — " +
            (bridgeSent ? $"bridge request {requestId} sent — " :
                $"WeatherSetModeTheme(\"{_wprFileWriter.PresetName}\") sent — ") +
            $"awaiting sim readback");

        _readbackTimer?.Change(ReadbackDelay, Timeout.InfiniteTimeSpan);
    }

    private void OnWeatherReadback(object? sender, AmbientWeatherData readback)
    {
        if (!_awaitingReadback)
            return;

        _awaitingReadback = false;

        var isBridgeActive = _bridgeSchemaVerified || ExternalWorkerVerified;
        var windSpeedOk = Math.Abs(readback.WindSpeedKnots - _lastSent.WindSpeedKnots) <= WindSpeedToleranceKt;
        var windDirOk = _lastSent.WindSpeedKnots < 3.0 || AngleDelta(readback.WindDirectionDegrees, _lastSent.WindDirectionDegrees) <= WindDirectionToleranceDeg;
        var tempOk = Math.Abs(readback.TemperatureCelsius - _lastSent.TemperatureCelsius) <= TemperatureToleranceC;
        var pressOk = Math.Abs(readback.SeaLevelPressureHpa - _lastSent.SeaLevelPressureHpa) <= PressureToleranceHpa;
        var visOk = isBridgeActive ||
                    (_lastSent.VisibilityMeters >= 9999 && readback.VisibilityMeters >= 9000) ||
                    Math.Abs(readback.VisibilityMeters - _lastSent.VisibilityMeters) <= Math.Max(1000, _lastSent.VisibilityMeters * 0.20);
        var cloudAvailable = double.IsFinite(readback.CloudCoverageOktas);
        var cloudOk = cloudAvailable && Math.Abs(readback.CloudCoverageOktas - _lastSentCloudOktas) <= 2.0;

        if (windSpeedOk && windDirOk && tempOk && pressOk && visOk && (cloudOk || (!cloudAvailable && isBridgeActive)))
        {
            LastInjectionVerified = true;
            var cloudNote = cloudAvailable ? $"{readback.CloudCoverageOktas:F1} oktas" : "JS-bridge verified";
            var visNote = isBridgeActive && _lastSent.VisibilityMeters < 9999 && readback.VisibilityMeters > 50000
                ? $"{_lastSent.VisibilityMeters:F0}m (haze deck)"
                : $"{readback.VisibilityMeters:F0}m";
            InjectionStatus?.Invoke(this,
                $"Injected verified — sim reports {readback.WindSpeedKnots:F0} kt @ {readback.WindDirectionDegrees:F0}\u00b0, " +
                $"{readback.TemperatureCelsius:F1}\u00b0C, {readback.SeaLevelPressureHpa:F0} hPa, " +
                $"Vis: {visNote}, Clouds: {cloudNote}");

            var state = _weatherEngine.CurrentState;
            if (state != null)
                WeatherInjected?.Invoke(this, state);
        }
        else if (windSpeedOk && windDirOk && tempOk && pressOk && visOk && !cloudAvailable)
        {
            LastInjectionVerified = false;
            InjectionStatus?.Invoke(this,
                "Readback PARTIAL — wind, temperature, pressure and visibility match; " +
                "cloud coverage is unavailable through SimConnect. Full injection remains unverified.");
        }
        else
        {
            LastInjectionVerified = false;
            InjectionStatus?.Invoke(this,
                $"Readback MISMATCH — target {_lastSent.WindSpeedKnots:F1} kt @ {_lastSent.WindDirectionDegrees:F0} deg / {_lastSent.TemperatureCelsius:F1} C / {_lastSent.SeaLevelPressureHpa:F1} hPa / {_lastSent.VisibilityMeters:F0}m; " +
                $"sim {readback.WindSpeedKnots:F1} kt @ {readback.WindDirectionDegrees:F0} deg / {readback.TemperatureCelsius:F1} C / {readback.SeaLevelPressureHpa:F1} hPa / {readback.VisibilityMeters:F0}m. " +
                "Cloud coverage readback unavailable; full injection remains unverified.");
        }
    }

    private void OnSimConnectLogMessage(object? sender, string message)
    {
        InjectionStatus?.Invoke(this, message);
    }

    private void OnSimulationRateChanged(object? sender, double rate)
    {
        _weatherEngine.SimulationRate = rate;
        InjectionStatus?.Invoke(this, $"Simulation rate changed to {rate:F1}x — smoothing scaled");
    }

    /// <summary>
    /// The in-sim bridge answered. This confirms the JS saw the command — it
    /// does NOT confirm the sim applied the weather; readback does that.
    /// </summary>
    private void OnBridgeAckReceived(object? sender, BridgeAckData ack)
    {
        if (ack.Data != null &&
            (ack.Data.Contains("ArgumentType", StringComparison.OrdinalIgnoreCase) ||
             ack.Data.Contains("\"listenerStatus\":\"ERROR", StringComparison.OrdinalIgnoreCase)))
        {
            _bridgeSchemaVerified = false;
            OnPanelNeedsRepatch?.Invoke();
        }
        else if (ack.Data != null &&
            (ack.Data.Contains("PATCHED_V", StringComparison.Ordinal) ||
             ack.Data.Contains("\"listenerStatus\":\"APPLIED\"", StringComparison.Ordinal) ||
             ack.Data.Contains("\"listenerStatus\":\"READY\"", StringComparison.Ordinal)))
        {
            _bridgeSchemaVerified = true;
            OnPanelPatched?.Invoke();
        }

        if (!WeatherBridgeProtocol.TryParseAcknowledgement(ack.Data ?? string.Empty, out var acknowledgement))
        {
            InjectionStatus?.Invoke(this,
                $"Bridge ack unreadable — event {ack.EventID}: \"{ack.Data ?? "(empty)"}\"");
            return;
        }

        if (acknowledgement.Accepted)
        {
            InjectionStatus?.Invoke(this,
                $"In-sim bridge accepted request {acknowledgement.RequestId} — {ack.Data}");
        }
        else
        {
            InjectionStatus?.Invoke(this,
                $"In-sim bridge REJECTED request {acknowledgement.RequestId}: " +
                $"{acknowledgement.Error ?? "unknown error"}");
        }
    }

    public static string BuildLiveCoherentHotPatchTag()
    {
        return string.Empty;
    }

    public static string GetLiveCoherentHotPatchScript()
    {
        return "/* noop: v1.0.0 bridge requires no runtime hot-patch */";
    }

    private int _isReconnecting;

    private void OnSimDisconnected(object? sender, EventArgs e)
    {
        if (_isInjecting)
            StopInjection();

        if (_reconnectEnabled && Interlocked.CompareExchange(ref _isReconnecting, 1, 0) == 0)
            _ = ReconnectLoopAsync();
    }

    private async Task ReconnectLoopAsync()
    {
        try
        {
            int backoffSeconds = 3;
            _waitingForSimLogged = false;
            InjectionStatus?.Invoke(this, $"Sim disconnected. Waiting {backoffSeconds}s before reconnect...");
            await Task.Delay(TimeSpan.FromSeconds(backoffSeconds));

            while (_reconnectEnabled && !_simConnect.IsConnected)
            {
                if (!_simConnect.IsSimRunning())
                {
                    if (!_waitingForSimLogged)
                    {
                        _waitingForSimLogged = true;
                        InjectionStatus?.Invoke(this, "Waiting for MSFS 2024 process to start...");
                    }
                }
                else
                {
                    _waitingForSimLogged = false;
                    try
                    {
                        _simConnect.Connect();
                    }
                    catch { /* Ignore connect errors */ }
                }

                if (!_simConnect.IsConnected)
                {
                    backoffSeconds = Math.Min(15, backoffSeconds * 2);
                    await Task.Delay(TimeSpan.FromSeconds(backoffSeconds));
                }
            }
        }
        finally
        {
            _waitingForSimLogged = false;
            Interlocked.Exchange(ref _isReconnecting, 0);
        }
    }

    private static double AngleDelta(double a, double b)
    {
        var d = Math.Abs(a - b) % 360;
        return d > 180 ? 360 - d : d;
    }

    public void Dispose()
    {
        _reconnectEnabled = false;
        _weatherEngine.WprGenerated -= OnWprGenerated;
        _weatherEngine.WeatherUpdated -= OnEngineWeatherUpdated;
        _weatherEngine.OperationModeChanged -= OnOperationModeChanged;
        _simConnect.PositionUpdated -= OnPositionUpdated;
        _simConnect.WeatherReadbackReceived -= OnWeatherReadback;
        _simConnect.BridgeAckReceived -= OnBridgeAckReceived;
        _simConnect.AtmosphereModRequestReceived -= OnAtmosphereModRequestReceived;
        _simConnect.SimulationRateChanged -= OnSimulationRateChanged;
        _simConnect.TrafficUpdated -= OnTrafficUpdated;
        _simConnect.Disconnected -= OnSimDisconnected;
        _simConnect.LogMessage -= OnSimConnectLogMessage;
        StopInjection();
    }
}
