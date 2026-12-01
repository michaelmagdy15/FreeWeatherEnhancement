using System.Diagnostics;
using Microsoft.FlightSimulator.SimConnect;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Text;
using SkyWeave.Core.Models;

namespace SkyWeave.SimBridge;

public enum DEFINITIONS
{
    AircraftPosition = 0,
    WeatherReadback = 1,
    Traffic = 2,
    AircraftTelemetry = 3,
    AirframePerturbation = 4
}

public enum REQUESTS
{
    AircraftPosition = 0,
    WeatherReadback = 1,
    Traffic = 2,
    AircraftTelemetry = 3
}

public enum CommBusEvents
{
    BridgeAck = 0,
    BridgeHeartbeat = 1,
    AtmosphereModState = 2,
    AtmosphereModRequest = 3
}

public enum EVENTS
{
    SimRate = 100,
    GsxDeicing = 101,
    GsxBoarding = 102,
    GsxPushback = 103,
    GsxCatering = 104,
    GsxRefueling = 105
}

public enum GROUPS
{
    Generic = 0
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct TrafficObjectData
{
    public double Latitude;
    public double Longitude;
    public double AltitudeFeet;
    public double HeadingDegrees;
    public double GroundSpeedKnots;
    public double TotalWeightPounds;
    public double SimOnGround; // 1.0 = true, 0.0 = false
    public double AtcHeavy;    // 1.0 = true, 0.0 = false
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct AircraftPositionData
{
    public double Latitude;
    public double Longitude;
    public double AltitudeFeet;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct AmbientWeatherData
{
    public double WindDirectionDegrees;
    public double WindSpeedKnots;
    public double TemperatureCelsius;
    public double SeaLevelPressureHpa;
    public double VisibilityMeters;

    // MSFS exposes no supported sky-cover SimVar. A computed property adds no
    // bytes to the five-double native layout; unknown must never mean clear.
    public readonly double CloudCoverageOktas => double.NaN;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct AircraftTelemetryData
{
    public double StructuralIcePercent;
    public double GroundAltitudeFeet;
    public double SimOnGround;
    public double Com1ActiveFrequencyMhz;
    public double Com2ActiveFrequencyMhz;
    public double TotalWeightPounds;
    public double HeadingDegreesTrue;
    public double TrueAirspeedKnots;
    public double SimulationRate;
    public double RotationVelocityBodyXRadPerSec;
    public double RotationVelocityBodyYRadPerSec;
    public double RotationVelocityBodyZRadPerSec;
    public double VelocityBodyYFeetPerSec;

    public readonly bool IsOnGround => SimOnGround > 0.5;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct AirframePerturbationData
{
    public double RotationVelocityBodyXRadPerSec; // Pitch rate
    public double RotationVelocityBodyYRadPerSec; // Yaw rate
    public double RotationVelocityBodyZRadPerSec; // Roll rate
    public double VelocityBodyYFeetPerSec;        // Vertical velocity in body frame
}

/// <summary>A message received from the in-sim HTML/JS bridge over CommBus.</summary>
public sealed record BridgeAckData(uint EventID, string? Data);

/// <summary>
/// Real SimConnect bridge using the typed managed SDK assembly
/// (Microsoft.FlightSimulator.SimConnect.dll). Connection is only "connected"
/// after the sim acknowledges via OnRecvOpen. Position is only available from
/// real sim readback — there is no default position.
/// </summary>
public class SimConnectManager : IDisposable
{
    private const string APP_NAME = "SkyWeave";
    private const uint WM_USER_SIMCONNECT = 0x0402;

    // MSFS 2024 and 2020 both run as "FlightSimulator"; check both names (audit C5).
    private static readonly string[] MSFS_PROCESS_NAMES = { "FlightSimulator", "FlightSimulator2024" };

    private readonly object _stateLock = new();
    private readonly object _simConnectCallLock = new();

    private SimConnect? _simConnect;
    private Thread? _pumpThread;
    private volatile bool _pumpRunning;

    private bool _isConnected;
    private bool _disposed;
    private bool _definitionsRegistered;
    private DateTime _connectAttemptStartedUtc;

    private AircraftPositionData _lastPosition;
    private bool _hasPosition;
    private AircraftTelemetryData _lastTelemetry;
    private bool _hasTelemetry;

    private readonly List<AircraftTraffic> _accumulatingTraffic = new();
    private IReadOnlyList<AircraftTraffic> _nearbyTraffic = Array.Empty<AircraftTraffic>();
    private DateTime _lastTrafficScanTime = DateTime.MinValue;
    private static readonly TimeSpan TrafficScanInterval = TimeSpan.FromSeconds(2.5);
    public const uint DefaultTrafficScanRadiusMeters = 27780; // 15 NM

    public event EventHandler? Connected;
    public event EventHandler? Disconnected;
    public event EventHandler<string>? ErrorOccurred;
    public event EventHandler<string>? LogMessage;
    public event EventHandler<AircraftPositionData>? PositionUpdated;
    public event EventHandler<AmbientWeatherData>? WeatherReadbackReceived;
    public event EventHandler<AircraftTelemetryData>? TelemetryUpdated;
    public event EventHandler<BridgeAckData>? BridgeAckReceived;
    public event EventHandler<string>? AtmosphereModStateReceived;
    public event EventHandler<string>? AtmosphereModRequestReceived;
    public event EventHandler<double>? SimulationRateChanged;
    public event EventHandler<IReadOnlyList<AircraftTraffic>>? TrafficUpdated;

    /// <summary>True only after the sim acknowledged the connection (OnRecvOpen).</summary>
    public bool IsConnected
    {
        get { lock (_stateLock) return _isConnected; }
    }

    /// <summary>Simulator name reported by OnRecvOpen (e.g. KittyHawk / MSFS 2024).</summary>
    public string? ConnectedSimName
    {
        get { lock (_stateLock) return _connectedSimName; }
    }

    /// <summary>Simulator version reported by OnRecvOpen.</summary>
    public string? ConnectedSimVersion
    {
        get { lock (_stateLock) return _connectedSimVersion; }
    }

    private string? _connectedSimName;
    private string? _connectedSimVersion;

    /// <summary>True only after a real position fix arrived from the sim. Never defaults.</summary>
    public bool HasPosition
    {
        get { lock (_stateLock) return _hasPosition; }
    }

    /// <summary>Returns the latest aircraft telemetry snapshot (structural ice, COM frequencies, weight, AGL), or null when unavailable.</summary>
    public AircraftTelemetryData? GetAircraftTelemetry()
    {
        lock (_stateLock)
        {
            return _hasTelemetry ? _lastTelemetry : null;
        }
    }

    /// <summary>Returns the latest snapshot of nearby aircraft traffic within 15 NM.</summary>
    public IReadOnlyList<AircraftTraffic> NearbyTraffic
    {
        get { lock (_stateLock) return _nearbyTraffic; }
    }

    public bool IsSimRunning()
    {
        try
        {
            var processes = Process.GetProcesses();
            foreach (var process in processes)
            {
                if (MSFS_PROCESS_NAMES.Contains(process.ProcessName, StringComparer.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }
        catch
        {
            // Process enumeration failure should not block the attempt.
        }
        return false;
    }

    /// <summary>
    /// True when the installed managed SimConnect SDK exposes the CommBus
    /// call used to reach the in-sim HTML/JS weather bridge. The local SDK
    /// build can lag the MSFS 2024 docs, so this is probed at runtime.
    /// </summary>
    public static bool IsCommBusSupported()
    {
        try
        {
            return typeof(SimConnect).GetMethod(
                "CallCommBusEvent",
                BindingFlags.Instance | BindingFlags.Public) != null;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Starts a connection attempt against the running sim.
    /// Returns true when the attempt is underway — NOT when connected.
    /// Connection itself is only established when the sim answers OnRecvOpen,
    /// which raises the <see cref="Connected"/> event. This method never
    /// reports success on failure paths (audit C2).
    /// </summary>
    public bool Connect()
    {
        bool shouldResetStale = false;
        lock (_stateLock)
        {
            if (_isConnected)
                return true;
            if (_simConnect != null)
            {
                if (DateTime.UtcNow - _connectAttemptStartedUtc <= TimeSpan.FromSeconds(15))
                    return true; // attempt already in progress
                shouldResetStale = true;
            }
        }

        if (shouldResetStale)
        {
            Teardown("Previous SimConnect handshake timed out", emitError: false);
        }

        if (!IsSimRunning())
        {
            ErrorOccurred?.Invoke(this, "MSFS is not running. Start the simulator, then connect.");
            return false;
        }

        if (!OperatingSystem.IsWindows())
        {
            ErrorOccurred?.Invoke(this, "SimConnect is only available on Windows.");
            return false;
        }

        try
        {
            var simConnect = new SimConnect(APP_NAME, IntPtr.Zero, WM_USER_SIMCONNECT, null, 0);

            simConnect.OnRecvOpen += OnSimConnectOpen;
            simConnect.OnRecvQuit += OnSimConnectQuit;
            simConnect.OnRecvException += OnSimConnectException;
            simConnect.OnRecvSimobjectData += OnSimConnectSimObjectData;
            simConnect.OnRecvSimobjectDataBytype += OnSimConnectSimObjectDataByType;
            simConnect.OnRecvEvent += OnSimConnectEvent;

            lock (_stateLock)
            {
                _simConnect = simConnect;
                _connectAttemptStartedUtc = DateTime.UtcNow;
            }

            StartPumpThread();
            return true;
        }
        catch (Exception ex)
        {
            lock (_stateLock)
            {
                _simConnect = null;
                _isConnected = false;
            }
            ErrorOccurred?.Invoke(this, $"SimConnect connection failed: {ex.Message}");
            return false;
        }
    }

    public void Disconnect()
    {
        Teardown("Disconnected by user");
    }

    /// <summary>
    /// Dispatches a GSX Pro ground service request event into the simulator via the JS bridge CommBus.
    /// (GSX Pro uses L:Vars rather than legacy SimConnect client events.)
    /// </summary>
    public bool TriggerGsxService(string service)
    {
        if (!IsConnected || string.IsNullOrWhiteSpace(service))
            return false;

        var normalized = service.Trim().ToLowerInvariant();
        if (normalized is not ("deicing" or "boarding" or "pushback" or "catering" or "refueling"))
            return false;

        var payload = $"{{\"protocol\":1,\"type\":\"gsx\",\"service\":\"{normalized}\"}}";
        return SendCommBusMessage("SkyWeave.Gsx.Command", payload);
    }

    /// <summary>
    /// Returns the last real position fix from the sim, or null when none has
    /// arrived yet. There is no default position (audit C4).
    /// </summary>
    public AircraftPositionData? GetAircraftPosition()
    {
        lock (_stateLock)
        {
            return _hasPosition ? _lastPosition : null;
        }
    }

    /// <summary>
    /// Loads a weather preset by name. The preset WPR file must already
    /// exist in the MSFS weather presets folder. This uses the deprecated
    /// SimConnect_WeatherSetModeTheme API — it may or may not work in
    /// MSFS 2024. Returns true if the call was made without error.
    /// </summary>
    public bool SetWeatherTheme(string presetName)
    {
        var simConnect = CurrentSimConnect;
        if (simConnect == null || string.IsNullOrWhiteSpace(presetName))
            return false;

        try
        {
            LogMessage?.Invoke(this, $"WeatherSetModeTheme(\"{presetName}\")");
            lock (_simConnectCallLock)
            {
                simConnect.WeatherSetModeTheme(presetName);
            }
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"WeatherSetModeTheme failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Sends a versioned weather command to the optional in-sim HTML/JS bridge.
    /// This bypasses the managed wrapper's CallCommBusEvent, whose internal
    /// MarshalToPtr walks uninitialized heap past the ANSI string terminator
    /// and computes a garbage buffer size (AccessViolation, seen live
    /// 2026-08-19). The native export is called directly with an exact
    /// UTF-8 buffer. A true return only means the message was queued; the
    /// bridge ack and the readback remain authoritative.
    /// </summary>
    public bool SendWeatherBridgeMessage(string message)
        => SendCommBusMessage(WeatherBridgeProtocol.ApplyEventName, message);

    public bool SendAtmosphereModMetar(string json)
        => SendCommBusMessage(SkyWeave.Core.Services.AtmosphereModService.MetarCommBusEvent, json, broadcastToClients: true);

    public bool SendAtmosphereModSettings(string json)
        => SendCommBusMessage(SkyWeave.Core.Services.AtmosphereModService.SettingsCommBusEvent, json, broadcastToClients: true);

    public bool SendCommBusMessage(string eventName, string message, bool broadcastToClients = false)
    {
        var simConnect = CurrentSimConnect;
        if (simConnect == null || string.IsNullOrWhiteSpace(eventName) || string.IsNullOrWhiteSpace(message))
            return false;

        try
        {
            if (!IsCommBusSupported())
            {
                LogMessage?.Invoke(this,
                    "Weather bridge unavailable — installed SimConnect SDK has no CallCommBusEvent");
                return false;
            }

            var handle = GetSimConnectHandle(simConnect);
            if (handle == IntPtr.Zero)
            {
                ErrorOccurred?.Invoke(this, "CommBus command failed — no SimConnect handle");
                return false;
            }

            var bytes = Encoding.UTF8.GetBytes(message);
            var buffer = Marshal.AllocHGlobal(bytes.Length + 1);
            try
            {
                Marshal.Copy(bytes, 0, buffer, bytes.Length);
                Marshal.WriteByte(buffer, bytes.Length, 0);

                uint broadcastMask = broadcastToClients
                    ? 3u // SIMCONNECT_COMM_BUS_BROADCAST_TO_JS (1) | SIMCONNECT_COMM_BUS_BROADCAST_TO_CLIENTS (2)
                    : (uint)SIMCONNECT_COMM_BUS_BROADCAST_TO.JS;

                lock (_simConnectCallLock)
                {
                    var result = NativeCallCommBusEvent(
                        handle,
                        eventName,
                        broadcastMask,
                        (uint)bytes.Length + 1,
                        buffer);
                    if (result < 0)
                    {
                        ErrorOccurred?.Invoke(this,
                            $"CommBus command failed ({eventName}) — SimConnect_CallCommBusEvent HRESULT 0x{result:X8}");
                        return false;
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }

            if (eventName == WeatherBridgeProtocol.ApplyEventName)
            {
                LogMessage?.Invoke(this, "Weather bridge command queued for JS");
            }
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"CommBus command failed ({eventName}): {ex.Message}");
            return false;
        }
    }

    [DllImport("SimConnect.dll", EntryPoint = "SimConnect_CallCommBusEvent", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    private static extern int NativeCallCommBusEvent(
        IntPtr hSimConnect,
        string eventName,
        uint broadcastTo,
        uint bufferSize,
        IntPtr data);

    private static IntPtr GetSimConnectHandle(SimConnect simConnect)
    {
        try
        {
            var field = typeof(SimConnect).GetField(
                "hSimConnect",
                BindingFlags.Instance | BindingFlags.NonPublic);
            return field?.GetValue(simConnect) is IntPtr handle ? handle : IntPtr.Zero;
        }
        catch
        {
            return IntPtr.Zero;
        }
    }

    /// <summary>Requests a one-shot readback of the ambient weather sim vars.</summary>
    public bool RequestWeatherReadback()
    {
        var simConnect = CurrentSimConnect;
        if (simConnect == null)
            return false;

        try
        {
            lock (_simConnectCallLock)
            {
                simConnect.RequestDataOnSimObject(
                    REQUESTS.WeatherReadback,
                    DEFINITIONS.WeatherReadback,
                    SimConnect.SIMCONNECT_OBJECT_ID_USER,
                    SIMCONNECT_PERIOD.ONCE,
                    SIMCONNECT_DATA_REQUEST_FLAG.DEFAULT,
                    0, 0, 0);
            }
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Weather readback request failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Requests an asynchronous snapshot of all aircraft within the specified radius.
    /// Default radius is 27780 meters (15 NM).
    /// </summary>
    public bool RequestTrafficUpdate(uint radiusMeters = DefaultTrafficScanRadiusMeters)
    {
        var simConnect = CurrentSimConnect;
        if (simConnect == null)
            return false;

        try
        {
            lock (_simConnectCallLock)
            {
                simConnect.RequestDataOnSimObjectType(
                    REQUESTS.Traffic,
                    DEFINITIONS.Traffic,
                    radiusMeters,
                    SIMCONNECT_SIMOBJECT_TYPE.AIRCRAFT);
            }
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Traffic request failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Requests a one-shot readback of aircraft telemetry (structural ice, COM frequencies, weight, AGL).
    /// </summary>
    public bool RequestAircraftTelemetry()
    {
        var simConnect = CurrentSimConnect;
        if (simConnect == null)
            return false;

        try
        {
            lock (_simConnectCallLock)
            {
                simConnect.RequestDataOnSimObject(
                    REQUESTS.AircraftTelemetry,
                    DEFINITIONS.AircraftTelemetry,
                    SimConnect.SIMCONNECT_OBJECT_ID_USER,
                    SIMCONNECT_PERIOD.ONCE,
                    SIMCONNECT_DATA_REQUEST_FLAG.DEFAULT,
                    0, 0, 0);
            }
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Aircraft telemetry request failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Applies a 6-DOF airframe body rotational/vertical velocity perturbation (wake vortex roll, microburst downdraft, spectral CAT).
    /// </summary>
    public bool ApplyAirframePerturbation(AirframePerturbationData perturbation)
    {
        var simConnect = CurrentSimConnect;
        if (simConnect == null)
            return false;

        try
        {
            lock (_simConnectCallLock)
            {
                simConnect.SetDataOnSimObject(
                    DEFINITIONS.AirframePerturbation,
                    SimConnect.SIMCONNECT_OBJECT_ID_USER,
                    SIMCONNECT_DATA_SET_FLAG.DEFAULT,
                    perturbation);
            }
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Airframe perturbation write failed: {ex.Message}");
            return false;
        }
    }

    private SimConnect? CurrentSimConnect
    {
        get { lock (_stateLock) return _isConnected ? _simConnect : null; }
    }

    private void StartPumpThread()
    {
        _pumpRunning = true;
        _pumpThread = new Thread(PumpLoop)
        {
            IsBackground = true,
            Name = "SimConnectPump"
        };
        _pumpThread.Start();
    }

    private void PumpLoop()
    {
        while (_pumpRunning)
        {
            SimConnect? simConnect;
            lock (_stateLock)
            {
                simConnect = _simConnect;
            }

            if (simConnect == null)
                return;

            try
            {
                lock (_simConnectCallLock)
                {
                    simConnect.ReceiveMessage();
                }

                if (IsConnected && DateTime.UtcNow - _lastTrafficScanTime >= TrafficScanInterval)
                {
                    _lastTrafficScanTime = DateTime.UtcNow;
                    RequestTrafficUpdate();
                }
            }
            catch (Exception ex)
            {
                // The pipe broke — the sim is gone or the connection died.
                Teardown($"Connection to sim lost: {ex.Message}");
                return;
            }

            Thread.Sleep(50);
        }
    }

    private void RegisterDefinitionsAndRequests(SimConnect simConnect)
    {
        if (_definitionsRegistered)
            return;

        // Position (read)
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftPosition, "Plane Latitude", "degrees", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftPosition, "Plane Longitude", "degrees", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftPosition, "Plane Altitude", "feet", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.RegisterDataDefineStruct<AircraftPositionData>(DEFINITIONS.AircraftPosition);

        // Ambient weather readback (5-double struct — NEVER modify order or count)
        simConnect.AddToDataDefinition(DEFINITIONS.WeatherReadback, "AMBIENT WIND DIRECTION", "degrees", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.WeatherReadback, "AMBIENT WIND VELOCITY", "knots", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.WeatherReadback, "AMBIENT TEMPERATURE", "celsius", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.WeatherReadback, "SEA LEVEL PRESSURE", "millibars", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.WeatherReadback, "AMBIENT VISIBILITY", "meters", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.RegisterDataDefineStruct<AmbientWeatherData>(DEFINITIONS.WeatherReadback);

        // Traffic (read)
        simConnect.AddToDataDefinition(DEFINITIONS.Traffic, "Plane Latitude", "degrees", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.Traffic, "Plane Longitude", "degrees", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.Traffic, "Plane Altitude", "feet", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.Traffic, "Plane Heading Degrees True", "degrees", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.Traffic, "Ground Velocity", "knots", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.Traffic, "Total Weight", "pounds", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.Traffic, "Sim On Ground", "bool", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.Traffic, "Atc Heavy", "bool", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.RegisterDataDefineStruct<TrafficObjectData>(DEFINITIONS.Traffic);

        // Aircraft telemetry (structural ice readback, COM frequencies for 122.0 Flight Watch, weight, AGL, heading, TAS, sim rate)
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, WeatherSimVars.STRUCTURAL_ICE_PCT, "percent", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, WeatherSimVars.GROUND_ALTITUDE, "feet", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, WeatherSimVars.SIM_ON_GROUND, "bool", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, "COM ACTIVE FREQUENCY:1", "MHz", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, "COM ACTIVE FREQUENCY:2", "MHz", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, "Total Weight", "pounds", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, "Plane Heading Degrees True", "degrees", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, "Airspeed True", "knots", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, "SIMULATION RATE", "number", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, "ROTATION VELOCITY BODY X", "radians per second", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, "ROTATION VELOCITY BODY Y", "radians per second", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, "ROTATION VELOCITY BODY Z", "radians per second", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AircraftTelemetry, "VELOCITY BODY Y", "feet per second", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.RegisterDataDefineStruct<AircraftTelemetryData>(DEFINITIONS.AircraftTelemetry);

        // 6-DOF Airframe perturbation (writable body rates & vertical velocity)
        simConnect.AddToDataDefinition(DEFINITIONS.AirframePerturbation, "ROTATION VELOCITY BODY X", "radians per second", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AirframePerturbation, "ROTATION VELOCITY BODY Y", "radians per second", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AirframePerturbation, "ROTATION VELOCITY BODY Z", "radians per second", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.AddToDataDefinition(DEFINITIONS.AirframePerturbation, "VELOCITY BODY Y", "feet per second", SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simConnect.RegisterDataDefineStruct<AirframePerturbationData>(DEFINITIONS.AirframePerturbation);

        // Periodic position & telemetry: 1 Hz while connected
        simConnect.RequestDataOnSimObject(
            REQUESTS.AircraftPosition,
            DEFINITIONS.AircraftPosition,
            SimConnect.SIMCONNECT_OBJECT_ID_USER,
            SIMCONNECT_PERIOD.SECOND,
            SIMCONNECT_DATA_REQUEST_FLAG.DEFAULT,
            0, 0, 0);

        simConnect.RequestDataOnSimObject(
            REQUESTS.AircraftTelemetry,
            DEFINITIONS.AircraftTelemetry,
            SimConnect.SIMCONNECT_OBJECT_ID_USER,
            SIMCONNECT_PERIOD.SECOND,
            SIMCONNECT_DATA_REQUEST_FLAG.DEFAULT,
            0, 0, 0);

        _definitionsRegistered = true;
    }

    private void OnSimConnectOpen(SimConnect sender, SIMCONNECT_RECV_OPEN data)
    {
        var simName = data.szApplicationName?.Trim();
        var simVersion = $"{data.dwApplicationVersionMajor}.{data.dwApplicationVersionMinor}.{data.dwApplicationBuildMajor}.{data.dwApplicationBuildMinor}";

        lock (_stateLock)
        {
            _isConnected = true;
            _connectedSimName = string.IsNullOrWhiteSpace(simName) ? "MSFS" : simName;
            _connectedSimVersion = simVersion;
        }

        RegisterDefinitionsAndRequests(sender);
        TrySubscribeCommBusAck(sender);
        LogMessage?.Invoke(this, $"SimConnect opened: {ConnectedSimName} v{simVersion}");
        Connected?.Invoke(this, EventArgs.Empty);
    }

    private void OnSimConnectEvent(SimConnect sender, SIMCONNECT_RECV_EVENT data)
    {
        if (data.uEventID == (uint)EVENTS.SimRate)
        {
            var rate = (double)data.dwData;
            if (rate >= 0.25 && rate <= 128.0)
            {
                SimulationRateChanged?.Invoke(this, rate);
            }
        }
    }

    /// <summary>
    /// Subscribes to the bridge acknowledgement event so the desktop learns
    /// whether the in-sim JS actually accepted the weather command. Requires
    /// the SDK 1.6.4+ CommBus API; older SDKs degrade gracefully.
    /// </summary>
    private void TrySubscribeCommBusAck(SimConnect sender)
    {
        try
        {
            if (!IsCommBusSupported())
            {
                LogMessage?.Invoke(this,
                    "CommBus ack subscription unavailable — installed SimConnect SDK has no CommBus support");
                return;
            }

            sender.OnRecvCommBus += OnSimConnectCommBus;
            sender.SubscribeToCommBusEvent(
                CommBusEvents.BridgeAck,
                WeatherBridgeProtocol.AcknowledgeEventName);
            sender.SubscribeToCommBusEvent(
                CommBusEvents.BridgeHeartbeat,
                WeatherBridgeProtocol.HeartbeatEventName);
            sender.SubscribeToCommBusEvent(
                CommBusEvents.AtmosphereModState,
                SkyWeave.Core.Services.AtmosphereModService.StateCommBusEvent);
            sender.SubscribeToCommBusEvent(
                CommBusEvents.AtmosphereModRequest,
                SkyWeave.Core.Services.AtmosphereModService.RequestCommBusEvent);

            LogMessage?.Invoke(this,
                $"CommBus ack/heartbeat + AtmosphereMod subscription active");
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"CommBus ack subscription failed: {ex.Message}");
        }
    }

    private void OnSimConnectCommBus(SimConnect sender, SIMCONNECT_RECV_COMM_BUS data)
    {
        try
        {
            if (data.uEventID == (uint)CommBusEvents.BridgeAck)
            {
                BridgeAckReceived?.Invoke(this, new BridgeAckData(data.uEventID, data.rgData));
            }
            else if (data.uEventID == (uint)CommBusEvents.AtmosphereModState)
            {
                AtmosphereModStateReceived?.Invoke(this, data.rgData ?? string.Empty);
            }
            else if (data.uEventID == (uint)CommBusEvents.AtmosphereModRequest)
            {
                AtmosphereModRequestReceived?.Invoke(this, data.rgData ?? string.Empty);
            }
            else if (data.uEventID == (uint)CommBusEvents.BridgeHeartbeat)
            {
                try 
                {
                    var doc = System.Text.Json.JsonDocument.Parse(data.rgData);
                    if (doc.RootElement.TryGetProperty("version", out var versionElement))
                    {
                        if (versionElement.GetInt32() != WeatherBridgeProtocol.Version)
                        {
                            LogMessage?.Invoke(this, $"WARNING: JS bridge protocol mismatch. C# v{WeatherBridgeProtocol.Version}, JS v{versionElement.GetInt32()}");
                        }
                    }
                }
                catch { }
            }
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"CommBus message parse error: {ex.Message}");
        }
    }

    private void OnSimConnectQuit(SimConnect sender, SIMCONNECT_RECV data)
    {
        Teardown("Simulator closed the connection (sim quit or weather system reset)");
    }

    private void OnSimConnectSimObjectData(SimConnect sender, SIMCONNECT_RECV_SIMOBJECT_DATA data)
    {
        if (data.dwData == null || data.dwData.Length == 0)
            return;

        try
        {
            if (data.dwRequestID == (uint)REQUESTS.AircraftPosition)
            {
                var pos = (AircraftPositionData)data.dwData[0]!;
                lock (_stateLock)
                {
                    _lastPosition = pos;
                    _hasPosition = true;
                }
                PositionUpdated?.Invoke(this, pos);
            }
            else if (data.dwRequestID == (uint)REQUESTS.WeatherReadback)
            {
                var readback = (AmbientWeatherData)data.dwData[0]!;
                WeatherReadbackReceived?.Invoke(this, readback);
            }
            else if (data.dwRequestID == (uint)REQUESTS.AircraftTelemetry)
            {
                var telemetry = (AircraftTelemetryData)data.dwData[0]!;
                double prevSimRate;
                lock (_stateLock)
                {
                    prevSimRate = _lastTelemetry.SimulationRate;
                    _lastTelemetry = telemetry;
                    _hasTelemetry = true;
                }
                if (telemetry.SimulationRate >= 0.25 && telemetry.SimulationRate <= 128.0 &&
                    Math.Abs(telemetry.SimulationRate - prevSimRate) > 0.05)
                {
                    SimulationRateChanged?.Invoke(this, telemetry.SimulationRate);
                }
                TelemetryUpdated?.Invoke(this, telemetry);
            }
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Sim data parse error: {ex.Message}");
        }
    }

    private void OnSimConnectSimObjectDataByType(SimConnect sender, SIMCONNECT_RECV_SIMOBJECT_DATA_BYTYPE data)
    {
        if (data.dwData == null || data.dwData.Length == 0)
            return;

        try
        {
            if (data.dwRequestID == (uint)REQUESTS.Traffic)
            {
                var trafficData = (TrafficObjectData)data.dwData[0]!;
                var objectId = data.dwObjectID;

                lock (_stateLock)
                {
                    if (data.dwentrynumber == 1)
                    {
                        _accumulatingTraffic.Clear();
                    }

                    // Skip the user's aircraft (SIMCONNECT_OBJECT_ID_USER is 0)
                    var isUser = objectId == SimConnect.SIMCONNECT_OBJECT_ID_USER;
                    if (!isUser && _hasPosition)
                    {
                        var dLat = Math.Abs(trafficData.Latitude - _lastPosition.Latitude);
                        var dLon = Math.Abs(trafficData.Longitude - _lastPosition.Longitude);
                        var dAlt = Math.Abs(trafficData.AltitudeFeet - _lastPosition.AltitudeFeet);
                        if (dLat < 0.0001 && dLon < 0.0001 && dAlt < 10)
                        {
                            isUser = true;
                        }
                    }

                    if (!isUser)
                    {
                        var weightPounds = trafficData.TotalWeightPounds;
                        var isHeavy = trafficData.AtcHeavy > 0.5;
                        var weightClass = DetermineWeightClass(weightPounds, isHeavy);

                        var traffic = new AircraftTraffic
                        {
                            Callsign = $"AC-{objectId}",
                            Latitude = trafficData.Latitude,
                            Longitude = trafficData.Longitude,
                            AltitudeFeet = trafficData.AltitudeFeet,
                            HeadingDegrees = trafficData.HeadingDegrees,
                            SpeedKnots = trafficData.GroundSpeedKnots,
                            GroundSpeedKnots = trafficData.GroundSpeedKnots,
                            WeightClass = weightClass,
                            OnGround = trafficData.SimOnGround > 0.5
                        };

                        _accumulatingTraffic.Add(traffic);
                    }

                    if (data.dwentrynumber >= data.dwoutof)
                    {
                        _nearbyTraffic = _accumulatingTraffic.ToList();
                        var snapshot = _nearbyTraffic;
                        Task.Run(() => TrafficUpdated?.Invoke(this, snapshot));
                    }
                }
            }
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Traffic parse error: {ex.Message}");
        }
    }

    private static AircraftWeightClass DetermineWeightClass(double weightPounds, bool isHeavy)
    {
        if (weightPounds > 660_000) return AircraftWeightClass.Super;
        if (isHeavy || weightPounds > 300_000) return AircraftWeightClass.Heavy;
        if (weightPounds > 41_000) return AircraftWeightClass.Medium;
        return AircraftWeightClass.Light;
    }


    private void OnSimConnectException(SimConnect sender, SIMCONNECT_RECV_EXCEPTION data)
    {
        var description = DescribeException(data.dwException);
        ErrorOccurred?.Invoke(this, $"SimConnect exception ({data.dwException}): {description}");
    }

    private static string DescribeException(uint code)
    {
        return code switch
        {
            1 => "error",
            2 => "size mismatch",
            3 => "unrecognized ID",
            7 => "name not recognized",
            13 => "weather invalid port",
            14 => "weather invalid METAR",
            15 => "weather unable to get observation",
            16 => "weather unable to create station",
            17 => "weather unable to remove station",
            18 => "invalid data type",
            19 => "invalid data size",
            20 => "data error",
            21 => "invalid array (usually a write to read-only SimVars)",
            27 => "invalid enum",
            31 => "out of bounds",
            _ => "see SimConnect SDK documentation"
        };
    }

    private void Teardown(string reason, bool emitError = true)
    {
        SimConnect? toDispose;
        Thread? pumpThread;
        lock (_stateLock)
        {
            if (!_isConnected && _simConnect == null)
                return;

            _pumpRunning = false;
            toDispose = _simConnect;
            pumpThread = _pumpThread;
            _simConnect = null;
            _isConnected = false;
            _hasPosition = false;
            _hasTelemetry = false;
            _definitionsRegistered = false;
            _connectedSimName = null;
            _connectedSimVersion = null;
            _accumulatingTraffic.Clear();
            _nearbyTraffic = Array.Empty<AircraftTraffic>();
        }

        if (toDispose != null)
        {
            if (Thread.CurrentThread == pumpThread)
            {
                try { toDispose.Dispose(); } catch { /* disposal of a dead pipe */ }
            }
            else
            {
                lock (_simConnectCallLock)
                {
                    try { toDispose.Dispose(); } catch { /* disposal of a dead pipe */ }
                }
            }
        }

        Disconnected?.Invoke(this, EventArgs.Empty);
        if (emitError)
        {
            ErrorOccurred?.Invoke(this, reason);
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Teardown("Disposed", emitError: false);
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
