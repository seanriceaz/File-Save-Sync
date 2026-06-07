using System.Collections.Concurrent;
using FileSaveSync.Core;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Identifiers;
using FlaUI.UIA3;

namespace FileSaveSync.App.Dialogs;

/// <summary>
/// Subscribes to UI Automation window-open events and, for each native file dialog of a
/// tracked app, redirects the dialog's *initial* folder to the shared current folder and
/// later captures wherever the user actually confirmed the save/open.
/// </summary>
public sealed class DialogWatcher : IDisposable
{
    private readonly CurrentFolderStore _store;
    private readonly AppConfig _config;
    private readonly Action<string>? _log;

    private UIA3Automation? _automation;
    private AutomationElement? _desktop;

    // Dialogs we've already redirected, so we never touch them twice (no locking).
    private readonly ConcurrentDictionary<int, DialogSession> _sessions = new();

    public DialogWatcher(CurrentFolderStore store, AppConfig config, Action<string>? log = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _log = log;
    }

    public void Start()
    {
        if (_automation is not null) return;

        _automation = new UIA3Automation();
        _desktop = _automation.GetDesktop();

        // The returned handler is unregistered automatically when the automation is
        // disposed, so we don't need to track it explicitly.
        _desktop.RegisterAutomationEvent(
            _automation.EventLibrary.Window.WindowOpenedEvent,
            TreeScope.Descendants,
            OnWindowOpened);

        _log?.Invoke("DialogWatcher started.");
    }

    private void OnWindowOpened(AutomationElement element, EventId eventId)
    {
        try
        {
            var window = element?.AsWindow();
            if (window is null) return;

            if (!FileDialogController.LooksLikeFileDialog(window)) return;

            var controller = new FileDialogController(window);
            var processName = controller.OwningProcessName;

            if (!_config.ShouldTrack(processName))
            {
                _log?.Invoke($"Ignoring dialog from untracked process '{processName}'.");
                return;
            }

            var runtimeId = GetRuntimeKey(window);
            var session = new DialogSession(controller);
            if (!_sessions.TryAdd(runtimeId, session))
                return; // already handling this dialog

            _log?.Invoke($"Tracked file dialog opened for '{processName}'.");

            RedirectInitialFolder(controller, session);
            WatchForClose(window, runtimeId, controller, session);
        }
        catch (Exception ex)
        {
            _log?.Invoke($"OnWindowOpened error: {ex.Message}");
        }
    }

    /// <summary>
    /// One-time initial-folder redirect. Sets the dialog's starting location to the
    /// shared current folder, then never touches it again — the user stays free to
    /// navigate anywhere from there.
    /// </summary>
    private void RedirectInitialFolder(FileDialogController controller, DialogSession session)
    {
        if (session.Redirected) return;

        var target = _store.CurrentFolder;
        if (string.IsNullOrWhiteSpace(target))
        {
            session.Redirected = true; // nothing to redirect to yet
            return;
        }

        // Respect user intent: never override a name the user already started typing.
        if (controller.UserHasTypedFileName())
        {
            session.Redirected = true;
            return;
        }

        if (controller.TryNavigateTo(target))
        {
            _log?.Invoke($"Set initial dialog folder to '{target}'.");
        }
        session.Redirected = true;
    }

    /// <summary>
    /// Poll the dialog until it closes; track the latest folder shown and commit it as
    /// the new shared current folder when the dialog is confirmed/closed.
    /// </summary>
    private void WatchForClose(Window window, int runtimeId, FileDialogController controller, DialogSession session)
    {
        Task.Run(async () =>
        {
            try
            {
                while (true)
                {
                    await Task.Delay(300).ConfigureAwait(false);

                    bool open;
                    try { open = !window.IsOffscreen && window.Properties.IsEnabled.ValueOrDefault; }
                    catch { open = false; }

                    if (!open) break;

                    var folder = controller.TryReadCurrentFolder();
                    if (!string.IsNullOrWhiteSpace(folder))
                        session.LastSeenFolder = folder;
                }
            }
            catch (Exception ex)
            {
                _log?.Invoke($"WatchForClose error: {ex.Message}");
            }
            finally
            {
                _sessions.TryRemove(runtimeId, out _);

                // Commit whatever folder the dialog last showed. If the user navigated
                // away from the redirected folder, that new folder is captured here.
                if (!string.IsNullOrWhiteSpace(session.LastSeenFolder))
                {
                    if (_store.SetCurrentFolder(session.LastSeenFolder))
                        _log?.Invoke($"Captured current folder '{session.LastSeenFolder}'.");
                }
            }
        });
    }

    private static int GetRuntimeKey(Window window)
    {
        try
        {
            var id = window.Properties.RuntimeId.ValueOrDefault;
            if (id is { Length: > 0 })
            {
                int hash = 17;
                foreach (var part in id) hash = hash * 31 + part;
                return hash;
            }
        }
        catch
        {
            // fall through
        }
        return window.Properties.NativeWindowHandle.ValueOrDefault.ToInt32();
    }

    public void Dispose()
    {
        // Disposing the automation unregisters the window-opened handler.
        _automation?.Dispose();
        _automation = null;
        _desktop = null;
    }

    private sealed class DialogSession
    {
        public DialogSession(FileDialogController controller) => Controller = controller;

        public FileDialogController Controller { get; }
        public bool Redirected { get; set; }
        public string? LastSeenFolder { get; set; }
    }
}
