namespace FileSaveSync.Core;

/// <summary>
/// Serializable snapshot of the helper's persisted state: the single shared
/// "current project folder" plus a small most-recently-used list.
/// </summary>
public sealed class AppState
{
    /// <summary>The shared current project folder, or null if none captured yet.</summary>
    public string? CurrentFolder { get; set; }

    /// <summary>Most-recently-used folders, newest first.</summary>
    public List<string> RecentFolders { get; set; } = new();
}
