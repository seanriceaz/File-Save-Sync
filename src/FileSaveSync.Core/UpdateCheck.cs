namespace FileSaveSync.Core;

/// <summary>Parsed metadata about a published release.</summary>
public sealed record ReleaseInfo(string TagName, string Name, string Notes, string HtmlUrl);

/// <summary>
/// Pure, platform-agnostic version-comparison logic for the in-app update check.
/// Lives in Core so it can be unit-tested on any OS without network or UI.
/// </summary>
public static class UpdateCheck
{
    /// <summary>
    /// True when <paramref name="latestTag"/> represents a strictly newer version than
    /// <paramref name="currentVersion"/>. Both may carry a leading "v" and extra build
    /// metadata; everything after the numeric "major.minor.patch[.rev]" is ignored.
    /// Unparseable input returns false (fail safe: never nag about a bad tag).
    /// </summary>
    public static bool IsNewer(string? currentVersion, string? latestTag)
    {
        if (!TryParse(currentVersion, out var current)) return false;
        if (!TryParse(latestTag, out var latest)) return false;
        return latest > current;
    }

    /// <summary>
    /// Parse a loose version string ("v1.2.3", "1.2", "1.2.3-beta+sha") into a
    /// <see cref="Version"/>. Returns false when no numeric version can be found.
    /// </summary>
    public static bool TryParse(string? text, out Version version)
    {
        version = new Version(0, 0);
        if (string.IsNullOrWhiteSpace(text)) return false;

        var s = text.Trim();
        if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            s = s[1..];

        // Strip pre-release / build metadata ("-beta", "+sha").
        var cut = s.IndexOfAny(new[] { '-', '+', ' ' });
        if (cut >= 0) s = s[..cut];

        // Keep only the leading numeric.dotted portion.
        var parts = s.Split('.');
        var numeric = new List<int>();
        foreach (var part in parts)
        {
            if (int.TryParse(part, out var n) && n >= 0)
                numeric.Add(n);
            else
                break;
        }

        if (numeric.Count == 0) return false;
        while (numeric.Count < 2) numeric.Add(0); // Version needs >= 2 components

        version = numeric.Count switch
        {
            2 => new Version(numeric[0], numeric[1]),
            3 => new Version(numeric[0], numeric[1], numeric[2]),
            _ => new Version(numeric[0], numeric[1], numeric[2], numeric[3]),
        };
        return true;
    }
}
