namespace SkyWeave.Core.Models;

/// <summary>
/// Operational status of an external weather data provider or offline fallback source.
/// </summary>
public enum SourceHealthState
{
    Unknown,
    Ok,
    Degraded,
    Offline
}

/// <summary>
/// Live telemetry snapshot for an individual weather data source.
/// </summary>
public sealed record SourceHealthEntry
{
    public required string SourceName { get; init; }
    public SourceHealthState State { get; init; } = SourceHealthState.Unknown;
    public DateTime? LastSuccessUtc { get; init; }
    public DateTime? LastAttemptUtc { get; init; }
    public string? LastError { get; init; }
    public int ConsecutiveFailures { get; init; }
    public long LatencyMs { get; init; }
}
