using System.Collections.Concurrent;
using SkyWeave.Core.Models;

namespace SkyWeave.Core.Services;

/// <summary>
/// Thread-safe registry tracking real-time health, latency, and error diagnostics across all weather data sources.
/// </summary>
public sealed class SourceHealthTracker
{
    private readonly ConcurrentDictionary<string, SourceHealthEntry> _entries = new(StringComparer.OrdinalIgnoreCase);

    public event Action? HealthChanged;

    public void RecordSuccess(string sourceName, long latencyMs)
    {
        var now = DateTime.UtcNow;
        _entries.AddOrUpdate(
            sourceName,
            _ => new SourceHealthEntry
            {
                SourceName = sourceName,
                State = SourceHealthState.Ok,
                LastSuccessUtc = now,
                LastAttemptUtc = now,
                LastError = null,
                ConsecutiveFailures = 0,
                LatencyMs = Math.Max(0, latencyMs)
            },
            (_, prev) => prev with
            {
                State = SourceHealthState.Ok,
                LastSuccessUtc = now,
                LastAttemptUtc = now,
                LastError = null,
                ConsecutiveFailures = 0,
                LatencyMs = Math.Max(0, latencyMs)
            });
        HealthChanged?.Invoke();
    }

    public void RecordFailure(string sourceName, string errorMessage, bool isOffline = false, long latencyMs = 0)
    {
        var now = DateTime.UtcNow;
        var cleanError = string.IsNullOrWhiteSpace(errorMessage) ? "Unknown error" : errorMessage.Trim();
        _entries.AddOrUpdate(
            sourceName,
            _ => new SourceHealthEntry
            {
                SourceName = sourceName,
                State = isOffline ? SourceHealthState.Offline : SourceHealthState.Degraded,
                LastAttemptUtc = now,
                LastError = cleanError,
                ConsecutiveFailures = 1,
                LatencyMs = Math.Max(0, latencyMs)
            },
            (_, prev) =>
            {
                var failures = prev.ConsecutiveFailures + 1;
                var state = isOffline || failures >= 3
                    ? SourceHealthState.Offline
                    : SourceHealthState.Degraded;
                return prev with
                {
                    State = state,
                    LastAttemptUtc = now,
                    LastError = cleanError,
                    ConsecutiveFailures = failures,
                    LatencyMs = latencyMs > 0 ? latencyMs : prev.LatencyMs
                };
            });
        HealthChanged?.Invoke();
    }

    public IReadOnlyList<SourceHealthEntry> GetSnapshot() =>
        _entries.Values.OrderBy(e => e.SourceName, StringComparer.OrdinalIgnoreCase).ToList();

    public SourceHealthEntry? GetSource(string sourceName) =>
        _entries.TryGetValue(sourceName, out var entry) ? entry : null;
}
