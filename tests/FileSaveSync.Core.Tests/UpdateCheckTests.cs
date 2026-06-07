using FileSaveSync.Core;
using Xunit;

namespace FileSaveSync.Core.Tests;

public class UpdateCheckTests
{
    [Theory]
    [InlineData("1.0.0", "1.0.1", true)]
    [InlineData("1.0.0", "v1.1.0", true)]
    [InlineData("1.0.0", "2.0.0", true)]
    [InlineData("0.1.0", "0.1.0", false)]   // same
    [InlineData("1.2.0", "1.1.9", false)]   // older
    [InlineData("1.0.0", "v1.0.0", false)]  // "v" prefix, same
    [InlineData("1.0.0", "1.0.1-beta", true)] // build metadata stripped
    [InlineData("1.0.0+abc", "1.0.1", true)]  // current has metadata
    public void IsNewer_ComparesVersions(string current, string latest, bool expected)
    {
        Assert.Equal(expected, UpdateCheck.IsNewer(current, latest));
    }

    [Theory]
    [InlineData(null, "1.0.0")]
    [InlineData("1.0.0", null)]
    [InlineData("1.0.0", "not-a-version")]
    [InlineData("garbage", "1.0.0")]
    public void IsNewer_BadInput_ReturnsFalse(string? current, string? latest)
    {
        Assert.False(UpdateCheck.IsNewer(current, latest));
    }

    [Theory]
    [InlineData("v1.2.3", 1, 2, 3)]
    [InlineData("1.2", 1, 2, 0)]
    [InlineData("2.0.0-rc1", 2, 0, 0)]
    public void TryParse_ParsesLooseVersions(string text, int major, int minor, int build)
    {
        Assert.True(UpdateCheck.TryParse(text, out var v));
        Assert.Equal(major, v.Major);
        Assert.Equal(minor, v.Minor);
        Assert.Equal(build, v.Build < 0 ? 0 : v.Build);
    }
}
