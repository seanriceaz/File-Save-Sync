namespace FileSaveSync.Core;

/// <summary>
/// Thread-safe holder of the single shared "current project folder" and a bounded
/// most-recently-used list. This is the heart of the cross-app memory: every tracked
/// app reads/writes the same folder through this store.
/// </summary>
public sealed class CurrentFolderStore
{
    /// <summary>Maximum number of folders kept in the recent list.</summary>
    public const int MaxRecent = 10;

    private readonly object _gate = new();
    private string? _current;
    private readonly List<string> _recent = new();

    public CurrentFolderStore()
    {
    }

    /// <summary>Rehydrate the store from a persisted snapshot.</summary>
    public CurrentFolderStore(AppState state)
    {
        if (state is null) throw new ArgumentNullException(nameof(state));

        _current = Normalize(state.CurrentFolder);
        if (state.RecentFolders is not null)
        {
            // The persisted list is newest-first; AddRecentInternal inserts at the
            // front, so replay in reverse to preserve the original ordering.
            for (var i = state.RecentFolders.Count - 1; i >= 0; i--)
            {
                AddRecentInternal(state.RecentFolders[i]);
            }
        }
    }

    /// <summary>Raised after the current folder changes (new value passed as argument).</summary>
    public event Action<string?>? CurrentFolderChanged;

    /// <summary>The shared current project folder, or null if none captured yet.</summary>
    public string? CurrentFolder
    {
        get { lock (_gate) return _current; }
    }

    /// <summary>Snapshot of the recent-folder list, newest first.</summary>
    public IReadOnlyList<string> RecentFolders
    {
        get { lock (_gate) return _recent.ToList(); }
    }

    /// <summary>
    /// Record that a tracked app confirmed a save/open in <paramref name="folder"/>.
    /// Becomes the new current folder and is promoted to the top of the recent list.
    /// No-ops for blank input or when the folder already equals the current one.
    /// </summary>
    /// <returns>true if the current folder actually changed.</returns>
    public bool SetCurrentFolder(string? folder)
    {
        var normalized = Normalize(folder);
        if (normalized is null) return false;

        bool changed;
        lock (_gate)
        {
            AddRecentInternal(normalized);

            changed = !PathsEqual(_current, normalized);
            _current = normalized;
        }

        if (changed)
        {
            CurrentFolderChanged?.Invoke(normalized);
        }
        return changed;
    }

    /// <summary>Export the current state for persistence.</summary>
    public AppState ToState()
    {
        lock (_gate)
        {
            return new AppState
            {
                CurrentFolder = _current,
                RecentFolders = _recent.ToList(),
            };
        }
    }

    private void AddRecentInternal(string? folder)
    {
        var normalized = Normalize(folder);
        if (normalized is null) return;

        // Dedupe (case-insensitive) and promote to front.
        _recent.RemoveAll(f => PathsEqual(f, normalized));
        _recent.Insert(0, normalized);

        if (_recent.Count > MaxRecent)
        {
            _recent.RemoveRange(MaxRecent, _recent.Count - MaxRecent);
        }
    }

    /// <summary>Trim whitespace and a single trailing separator; null/blank -> null.</summary>
    internal static string? Normalize(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder)) return null;

        var trimmed = folder.Trim();
        // Drop a trailing slash/backslash but preserve a root like "C:\".
        if (trimmed.Length > 1 &&
            (trimmed[^1] == '\\' || trimmed[^1] == '/') &&
            trimmed[^2] != ':')
        {
            trimmed = trimmed[..^1];
        }
        return trimmed;
    }

    internal static bool PathsEqual(string? a, string? b)
        => string.Equals(Normalize(a), Normalize(b), StringComparison.OrdinalIgnoreCase);
}
