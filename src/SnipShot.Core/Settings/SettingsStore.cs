using System.Text.Json;
using System.Text.Json.Serialization;

namespace SnipShot.Core.Settings;

/// <summary>Loads/saves settings as JSON. Never throws on a bad file: falls back to defaults.</summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public string FilePath { get; }

    public SettingsStore(string filePath) => FilePath = filePath;

    public static string DefaultFilePath()
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppInfo.Name, "settings.json");

    /// <param name="warning">Non-null when the file existed but could not be read (a copy is kept as *.corrupt).</param>
    public AppSettings Load(out string? warning)
    {
        warning = null;
        if (!File.Exists(FilePath))
        {
            var fresh = new AppSettings();
            fresh.Normalize();
            return fresh;
        }

        try
        {
            string json = File.ReadAllText(FilePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings();
            settings.Normalize();
            return settings;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            warning = $"Settings file could not be read ({ex.Message}). Defaults were loaded.";
            try { File.Copy(FilePath, FilePath + ".corrupt", overwrite: true); } catch { /* best effort */ }
            var defaults = new AppSettings();
            defaults.Normalize();
            return defaults;
        }
    }

    public void Save(AppSettings settings)
    {
        settings.Normalize();
        string? directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        string temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
        File.Move(temp, FilePath, overwrite: true);
    }
}
