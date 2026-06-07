using System.Diagnostics;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json.Serialization;
using FileSaveSync.Core;

namespace FileSaveSync.App.Update;

/// <summary>
/// On startup, queries the GitHub "latest release" API for the project and, if a newer
/// version is published, shows a notification with the release notes and a link to the
/// download page. Entirely best-effort: any failure (offline, rate-limited, malformed)
/// is swallowed so it never blocks or crashes the helper.
/// </summary>
public sealed class UpdateChecker
{
    // GitHub API endpoint for the most recent published (non-draft, non-prerelease) release.
    private const string LatestReleaseUrl =
        "https://api.github.com/repos/seanriceaz/file-save-sync/releases/latest";

    // Human-facing releases page used as the download link.
    private const string ReleasesPageUrl =
        "https://github.com/seanriceaz/file-save-sync/releases/latest";

    private readonly string _currentVersion;
    private readonly Func<string, Task<ReleaseInfo?>> _fetch;
    private readonly Action<ReleaseInfo> _notify;

    public UpdateChecker(
        string currentVersion,
        Func<string, Task<ReleaseInfo?>>? fetch = null,
        Action<ReleaseInfo>? notify = null)
    {
        _currentVersion = currentVersion;
        _fetch = fetch ?? FetchLatestReleaseAsync;
        _notify = notify ?? ShowUpdateNotification;
    }

    /// <summary>Build a checker bound to the running assembly's version.</summary>
    public static UpdateChecker Default()
    {
        var version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString()
            ?? "0.0.0";
        return new UpdateChecker(version);
    }

    /// <summary>
    /// Fetch the latest release and, if newer than the current build, notify the user.
    /// Returns the release info when a newer one was found (mainly for testing), else null.
    /// </summary>
    public async Task<ReleaseInfo?> CheckAndNotifyAsync()
    {
        try
        {
            var latest = await _fetch(LatestReleaseUrl).ConfigureAwait(false);
            if (latest is null) return null;

            if (!UpdateCheck.IsNewer(_currentVersion, latest.TagName))
                return null;

            _notify(latest);
            return latest;
        }
        catch
        {
            // Update checks must never disrupt the app.
            return null;
        }
    }

    private static async Task<ReleaseInfo?> FetchLatestReleaseAsync(string url)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        // GitHub requires a User-Agent and a versioned Accept header.
        http.DefaultRequestHeaders.UserAgent.ParseAdd("FileSaveSync-UpdateChecker");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

        var payload = await http.GetFromJsonAsync<GitHubRelease>(url).ConfigureAwait(false);
        if (payload?.TagName is null) return null;

        return new ReleaseInfo(
            TagName: payload.TagName,
            Name: string.IsNullOrWhiteSpace(payload.Name) ? payload.TagName : payload.Name!,
            Notes: payload.Body ?? string.Empty,
            HtmlUrl: string.IsNullOrWhiteSpace(payload.HtmlUrl) ? ReleasesPageUrl : payload.HtmlUrl!);
    }

    private static void ShowUpdateNotification(ReleaseInfo release)
    {
        var notes = release.Notes;
        if (notes.Length > 1000)
            notes = notes[..1000] + "\n…";

        var message =
            $"A new version of File Save Sync is available: {release.Name}\n\n" +
            $"Release notes:\n{notes}\n\n" +
            "Open the download page now?";

        var result = MessageBox.Show(
            message,
            "Update available",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Information);

        if (result == DialogResult.Yes)
            OpenUrl(release.HtmlUrl);
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // best-effort
        }
    }

    /// <summary>Subset of the GitHub release JSON we care about.</summary>
    private sealed class GitHubRelease
    {
        [JsonPropertyName("tag_name")] public string? TagName { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("body")] public string? Body { get; set; }
        [JsonPropertyName("html_url")] public string? HtmlUrl { get; set; }
        [JsonPropertyName("prerelease")] public bool Prerelease { get; set; }
        [JsonPropertyName("draft")] public bool Draft { get; set; }
    }
}
