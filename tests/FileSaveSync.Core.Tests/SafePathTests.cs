using FileSaveSync.Core;
using Xunit;

namespace FileSaveSync.Core.Tests;

public class SafePathTests
{
    [Theory]
    [InlineData(@"C:\Users\Bob\Project")]
    [InlineData(@"C:\")]
    [InlineData(@"D:\a b\c")]
    [InlineData(@"C:\Reports & Drafts")]   // '&' is legal in a Windows folder name
    [InlineData(@"C:\100% done")]          // '%' is legal too
    public void IsSafeLocalPath_AcceptsNormalPaths(string path)
    {
        Assert.True(SafePath.IsSafeLocalPath(path));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(@"C:\t"" & calc")]         // double-quote breakout attempt
    [InlineData(@"C:\a|b")]
    [InlineData(@"C:\a<b")]
    [InlineData(@"C:\a>b")]
    [InlineData(@"C:\a*b")]
    [InlineData(@"C:\a?b")]
    [InlineData("C:\\a\nb")]                // control character
    public void IsSafeLocalPath_RejectsUnsafePaths(string? path)
    {
        Assert.False(SafePath.IsSafeLocalPath(path));
    }
}
