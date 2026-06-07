namespace FileSaveSync.Core;

/// <summary>
/// Defensive validation for filesystem paths that are about to be handed to a child
/// process (e.g. launching Explorer at the current folder). The path is normally quoted
/// and existence-checked before use, so this is belt-and-suspenders: it rejects any
/// character that could break out of a quoted command-line argument or that simply cannot
/// occur in a genuine Windows path. Legal Windows folder names never trip this guard.
/// </summary>
public static class SafePath
{
    // Characters that are illegal in a real Windows path AND/OR could escape a quoted
    // argument. The double-quote is the only true quote-breakout vector; the rest are
    // wildcard/redirect characters. We deliberately allow '&', '%', '^', ';' and backtick
    // because those are legal in Windows folder names and cannot escape a quoted argument.
    // A fixed set (rather than the OS-dependent Path.GetInvalidPathChars) keeps behaviour
    // and unit tests deterministic across platforms.
    private static readonly char[] Forbidden = { '"', '<', '>', '|', '*', '?' };

    /// <summary>
    /// True when <paramref name="path"/> is non-blank and contains no character that is
    /// forbidden in a real local path or that could break out of a quoted argument.
    /// </summary>
    public static bool IsSafeLocalPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;

        foreach (var c in path)
        {
            if (c < ' ') return false;            // control characters (incl. CR/LF/tab)
            if (Array.IndexOf(Forbidden, c) >= 0) return false;
        }
        return true;
    }
}
