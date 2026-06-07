using System.Text.Json;

namespace FileSaveSync.Core;

/// <summary>
/// Loads and saves <see cref="AppState"/> and <see cref="AppConfig"/> as JSON under a
/// base directory (normally %APPDATA%\FileSaveSync). All file access is best-effort:
/// a missing or corrupt file yields defaults rather than throwing.
/// </summary>
public sealed class JsonStatePersistence
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _stateFile;
    private readonly string _configFile;
    private readonly object _gate = new();

    public JsonStatePersistence(string baseDirectory)
    {
        if (string.IsNullOrWhiteSpace(baseDirectory))
            throw new ArgumentException("Base directory required", nameof(baseDirectory));

        BaseDirectory = baseDirectory;
        _stateFile = Path.Combine(baseDirectory, "state.json");
        _configFile = Path.Combine(baseDirectory, "config.json");
    }

    public string BaseDirectory { get; }

    /// <summary>Default location: %APPDATA%\FileSaveSync.</summary>
    public static JsonStatePersistence Default()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return new JsonStatePersistence(Path.Combine(appData, "FileSaveSync"));
    }

    public AppState LoadState() => Load<AppState>(_stateFile) ?? new AppState();

    public AppConfig LoadConfig() => Load<AppConfig>(_configFile) ?? new AppConfig();

    public void SaveState(AppState state) => Save(_stateFile, state);

    public void SaveConfig(AppConfig config) => Save(_configFile, config);

    private static T? Load<T>(string path) where T : class
    {
        try
        {
            if (!File.Exists(path)) return null;
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<T>(json, Options);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Treat unreadable/corrupt state as "no state" rather than crashing the helper.
            return null;
        }
    }

    private void Save<T>(string path, T value)
    {
        lock (_gate)
        {
            Directory.CreateDirectory(BaseDirectory);
            var json = JsonSerializer.Serialize(value, Options);

            // Write-then-rename to avoid leaving a half-written file on crash.
            var temp = path + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, path, overwrite: true);
        }
    }
}
