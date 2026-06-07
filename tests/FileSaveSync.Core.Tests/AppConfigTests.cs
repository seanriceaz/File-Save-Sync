using FileSaveSync.Core;
using Xunit;

namespace FileSaveSync.Core.Tests;

public class AppConfigTests
{
    [Fact]
    public void ShouldTrack_DefaultAllowList_MatchesAdobeApps()
    {
        var config = new AppConfig();

        Assert.True(config.ShouldTrack("photoshop.exe"));
        Assert.True(config.ShouldTrack("Illustrator.exe"));   // case-insensitive
        Assert.True(config.ShouldTrack("indesign"));          // missing extension
    }

    [Fact]
    public void ShouldTrack_UntrackedApp_ReturnsFalse()
    {
        var config = new AppConfig();
        Assert.False(config.ShouldTrack("notepad.exe"));
    }

    [Fact]
    public void ShouldTrack_Disabled_AlwaysFalse()
    {
        var config = new AppConfig { Enabled = false };
        Assert.False(config.ShouldTrack("photoshop.exe"));
    }

    [Fact]
    public void ShouldTrack_TrackAllApps_MatchesAnything()
    {
        var config = new AppConfig { TrackAllApps = true };
        Assert.True(config.ShouldTrack("notepad.exe"));
        Assert.True(config.ShouldTrack("randomtool"));
    }

    [Fact]
    public void ShouldTrack_NullOrBlank_ReturnsFalse()
    {
        var config = new AppConfig();
        Assert.False(config.ShouldTrack(null));
        Assert.False(config.ShouldTrack("  "));
    }
}
