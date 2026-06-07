using FileSaveSync.Core;
using Xunit;

namespace FileSaveSync.Core.Tests;

public class JsonStatePersistenceTests : IDisposable
{
    private readonly string _dir;

    public JsonStatePersistenceTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "FileSaveSyncTests_" + Guid.NewGuid().ToString("N"));
    }

    [Fact]
    public void State_RoundTrips()
    {
        var persistence = new JsonStatePersistence(_dir);
        var state = new AppState
        {
            CurrentFolder = @"C:\Projects\ClientA",
            RecentFolders = new List<string> { @"C:\Projects\ClientA", @"C:\Projects\ClientB" },
        };

        persistence.SaveState(state);
        var loaded = persistence.LoadState();

        Assert.Equal(state.CurrentFolder, loaded.CurrentFolder);
        Assert.Equal(state.RecentFolders, loaded.RecentFolders);
    }

    [Fact]
    public void Config_RoundTrips()
    {
        var persistence = new JsonStatePersistence(_dir);
        var config = new AppConfig
        {
            Enabled = false,
            TrackAllApps = true,
            RunAtStartup = true,
            TrackedProcesses = new List<string> { "photoshop.exe", "blender.exe" },
        };

        persistence.SaveConfig(config);
        var loaded = persistence.LoadConfig();

        Assert.False(loaded.Enabled);
        Assert.True(loaded.TrackAllApps);
        Assert.True(loaded.RunAtStartup);
        Assert.Equal(config.TrackedProcesses, loaded.TrackedProcesses);
    }

    [Fact]
    public void LoadState_MissingFile_ReturnsDefault()
    {
        var persistence = new JsonStatePersistence(_dir);
        var loaded = persistence.LoadState();

        Assert.Null(loaded.CurrentFolder);
        Assert.Empty(loaded.RecentFolders);
    }

    [Fact]
    public void LoadConfig_CorruptFile_ReturnsDefault()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "config.json"), "{ this is not valid json ");

        var persistence = new JsonStatePersistence(_dir);
        var loaded = persistence.LoadConfig();

        Assert.True(loaded.Enabled); // default
    }

    public void Dispose()
    {
        try { if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true); }
        catch { /* best-effort cleanup */ }
    }
}
