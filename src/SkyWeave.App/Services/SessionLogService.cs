using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

namespace SkyWeave.App.Services;

public sealed record LogEntry(
    DateTime TimestampUtc,
    string Category,
    string Message,
    string Severity)
{
    public string TimeText => TimestampUtc.ToString("HH:mm:ss");
}

/// <summary>
/// Bounded O(1) session event ring buffer + rolling %LOCALAPPDATA%\SkyWeave\Logs file sink.
/// </summary>
public sealed class SessionLogService
{
    public const int MaxEntries = 500;
    private readonly object _fileLock = new();

    public string LogsDirectory { get; }
    public ObservableCollection<LogEntry> Entries { get; } = new();

    public SessionLogService(string? customLogsDirectory = null)
    {
        LogsDirectory = customLogsDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SkyWeave",
            "Logs");
        try
        {
            Directory.CreateDirectory(LogsDirectory);
        }
        catch
        {
            // Graceful degradation when log directory is read-only
        }
    }

    public void Log(string message, string category = "SYS", string severity = "INFO")
    {
        if (string.IsNullOrWhiteSpace(message)) return;

        var resolvedSeverity = severity;
        if (resolvedSeverity == "INFO")
        {
            var upper = message.ToUpperInvariant();
            if (upper.Contains("ERROR") || upper.Contains("FAILED") || upper.Contains("EXCEPTION"))
                resolvedSeverity = "ERR";
            else if (upper.Contains("WARN") || upper.Contains("REJECTED") || upper.Contains("FALLBACK"))
                resolvedSeverity = "WARN";
            else if (upper.Contains("VERIFIED") || upper.Contains("CONNECTED") || upper.Contains("SUCCESS") || upper.Contains("INJECTED"))
                resolvedSeverity = "OK";
        }

        var entry = new LogEntry(DateTime.UtcNow, category, message.Trim(), resolvedSeverity);
        WriteToFile(entry);

        void AppendUi()
        {
            Entries.Insert(0, entry);
            while (Entries.Count > MaxEntries)
            {
                Entries.RemoveAt(Entries.Count - 1);
            }
        }

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke((Action)AppendUi);
        }
        else
        {
            AppendUi();
        }
    }

    public void Clear()
    {
        void ClearUi() => Entries.Clear();
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
            dispatcher.BeginInvoke((Action)ClearUi);
        else
            ClearUi();
    }

    private void WriteToFile(LogEntry entry)
    {
        try
        {
            lock (_fileLock)
            {
                Directory.CreateDirectory(LogsDirectory);
                var file = Path.Combine(LogsDirectory, $"session-{entry.TimestampUtc:yyyyMMdd}.log");
                File.AppendAllText(file, $"[{entry.TimeText}Z] [{entry.Severity}] [{entry.Category}] {entry.Message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Never throw on log file failure
        }
    }
}
