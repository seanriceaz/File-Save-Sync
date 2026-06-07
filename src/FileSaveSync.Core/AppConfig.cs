namespace FileSaveSync.Core;

/// <summary>
/// User-tunable behavior: whether redirection is enabled, whether to act on every
/// app or only a tracked allow-list, and the allow-list itself.
/// </summary>
public sealed class AppConfig
{
    /// <summary>Default tracked executables (lower-case, with extension).</summary>
    public static readonly IReadOnlyList<string> DefaultTrackedProcesses = new[]
    {
        "photoshop.exe",
        "illustrator.exe",
        "indesign.exe",
        "afterfx.exe",
        "premiere pro.exe",
        "acrobat.exe",
    };

    /// <summary>Master on/off. When false the helper observes but never redirects.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>When true, act on every app's native dialog, ignoring the allow-list.</summary>
    public bool TrackAllApps { get; set; } = false;

    /// <summary>Executables to track when <see cref="TrackAllApps"/> is false.</summary>
    public List<string> TrackedProcesses { get; set; } = DefaultTrackedProcesses.ToList();

    /// <summary>Launch the helper at Windows login.</summary>
    public bool RunAtStartup { get; set; } = false;

    /// <summary>
    /// True when a dialog owned by <paramref name="processName"/> should be handled.
    /// Matching is case-insensitive and tolerant of a missing ".exe" suffix.
    /// </summary>
    public bool ShouldTrack(string? processName)
    {
        if (!Enabled) return false;
        if (TrackAllApps) return true;
        if (string.IsNullOrWhiteSpace(processName)) return false;

        var name = NormalizeProcessName(processName);
        return TrackedProcesses.Any(p => NormalizeProcessName(p) == name);
    }

    private static string NormalizeProcessName(string name)
    {
        var trimmed = name.Trim().ToLowerInvariant();
        return trimmed.EndsWith(".exe", StringComparison.Ordinal)
            ? trimmed
            : trimmed + ".exe";
    }
}
