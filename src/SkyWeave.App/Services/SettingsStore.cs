using System;
using System.IO;
using System.Text.Json;
using SkyWeave.App.Models;

namespace SkyWeave.App.Services;

/// <summary>
/// Atomic JSON settings store persisting UserSettings under %LOCALAPPDATA%\SkyWeave\settings.json.
/// </summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string SettingsDirectory { get; }
    public string SettingsFilePath { get; }

    public SettingsStore(string? customDirectory = null)
    {
        SettingsDirectory = customDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SkyWeave");
        SettingsFilePath = Path.Combine(SettingsDirectory, "settings.json");
    }

    public UserSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
                return new UserSettings();

            var json = File.ReadAllText(SettingsFilePath);
            return JsonSerializer.Deserialize<UserSettings>(json, JsonOptions) ?? new UserSettings();
        }
        catch
        {
            return new UserSettings();
        }
    }

    public void Save(UserSettings settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            var tmpPath = SettingsFilePath + ".tmp";
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(tmpPath, json);
            File.Move(tmpPath, SettingsFilePath, overwrite: true);
        }
        catch
        {
            // Never crash UI on disk settings write error
        }
    }
}
