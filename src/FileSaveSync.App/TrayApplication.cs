using System.Diagnostics;
using FileSaveSync.App.Dialogs;
using FileSaveSync.App.Startup;
using FileSaveSync.Core;

namespace FileSaveSync.App;

/// <summary>
/// The WinForms tray host: owns the <see cref="NotifyIcon"/>, the shared state, and the
/// <see cref="DialogWatcher"/>. Provides enable/pause, current-folder display, a recent
/// list, run-at-startup toggle, and quit.
/// </summary>
public sealed class TrayApplication : IDisposable
{
    private readonly JsonStatePersistence _persistence;
    private readonly CurrentFolderStore _store;
    private readonly AppConfig _config;

    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private DialogWatcher? _watcher;

    public TrayApplication()
    {
        _persistence = JsonStatePersistence.Default();
        _store = new CurrentFolderStore(_persistence.LoadState());
        _config = _persistence.LoadConfig();

        _menu = new ContextMenuStrip();
        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "File Save Sync",
            Visible = true,
            ContextMenuStrip = _menu,
        };

        _store.CurrentFolderChanged += _ =>
        {
            Persist();
            // Marshal menu refresh onto the UI thread.
            if (_menu.IsHandleCreated)
                _menu.BeginInvoke(new Action(BuildMenu));
            else
                BuildMenu();
        };

        BuildMenu();
    }

    public void Start()
    {
        _watcher = new DialogWatcher(_store, _config, Log);
        if (_config.Enabled)
            _watcher.Start();
    }

    private void BuildMenu()
    {
        _menu.Items.Clear();

        // Current folder (display only).
        var current = _store.CurrentFolder;
        var currentItem = new ToolStripMenuItem(
            current is null ? "No current folder yet" : $"Current: {Shorten(current)}")
        {
            Enabled = current is not null,
        };
        currentItem.Click += (_, _) => OpenInExplorer(current);
        _menu.Items.Add(currentItem);

        _menu.Items.Add(new ToolStripSeparator());

        // Enable / pause.
        var enabledItem = new ToolStripMenuItem("Enabled")
        {
            Checked = _config.Enabled,
            CheckOnClick = true,
        };
        enabledItem.Click += (_, _) => ToggleEnabled(enabledItem.Checked);
        _menu.Items.Add(enabledItem);

        // Track all apps vs allow-list.
        var allAppsItem = new ToolStripMenuItem("Track all apps")
        {
            Checked = _config.TrackAllApps,
            CheckOnClick = true,
        };
        allAppsItem.Click += (_, _) =>
        {
            _config.TrackAllApps = allAppsItem.Checked;
            _persistence.SaveConfig(_config);
        };
        _menu.Items.Add(allAppsItem);

        // Recent submenu.
        var recent = _store.RecentFolders;
        var recentItem = new ToolStripMenuItem("Recent folders") { Enabled = recent.Count > 0 };
        foreach (var folder in recent)
        {
            var entry = new ToolStripMenuItem(Shorten(folder));
            var captured = folder;
            entry.Click += (_, _) =>
            {
                _store.SetCurrentFolder(captured);
            };
            recentItem.DropDownItems.Add(entry);
        }
        _menu.Items.Add(recentItem);

        _menu.Items.Add(new ToolStripSeparator());

        // Run at startup.
        var startupItem = new ToolStripMenuItem("Run at startup")
        {
            Checked = RunAtStartup.IsEnabled(),
            CheckOnClick = true,
        };
        startupItem.Click += (_, _) =>
        {
            RunAtStartup.SetEnabled(startupItem.Checked);
            _config.RunAtStartup = startupItem.Checked;
            _persistence.SaveConfig(_config);
        };
        _menu.Items.Add(startupItem);

        // Quit.
        var quitItem = new ToolStripMenuItem("Quit");
        quitItem.Click += (_, _) => ExitApplication();
        _menu.Items.Add(quitItem);
    }

    private void ToggleEnabled(bool enabled)
    {
        _config.Enabled = enabled;
        _persistence.SaveConfig(_config);

        if (enabled)
            _watcher?.Start();
        else
        {
            _watcher?.Dispose();
            _watcher = new DialogWatcher(_store, _config, Log);
        }
    }

    private void Persist() => _persistence.SaveState(_store.ToState());

    private static void OpenInExplorer(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder)
            || !SafePath.IsSafeLocalPath(folder)
            || !Directory.Exists(folder)) return;
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"")
            {
                UseShellExecute = true,
            });
        }
        catch
        {
            // ignored — opening Explorer is best-effort
        }
    }

    private static string Shorten(string path, int max = 50)
        => path.Length <= max ? path : "…" + path[^(max - 1)..];

    private void ExitApplication()
    {
        Persist();
        _notifyIcon.Visible = false;
        Application.Exit();
    }

    private void Log(string message) => Debug.WriteLine($"[FileSaveSync] {message}");

    public void Dispose()
    {
        _watcher?.Dispose();
        _notifyIcon.Dispose();
        _menu.Dispose();
    }
}
