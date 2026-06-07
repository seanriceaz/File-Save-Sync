using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

// WinForms is globally imported in this project, so disambiguate the UI-Automation
// TextBox from System.Windows.Forms.TextBox.
using TextBox = FlaUI.Core.AutomationElements.TextBox;

namespace FileSaveSync.App.Dialogs;

/// <summary>
/// Wraps a single native Windows common file dialog (window class "#32770") and exposes
/// the two operations the helper needs: read the folder currently shown, and set the
/// dialog's initial folder.
///
/// IMPORTANT: <see cref="TryNavigateTo"/> only sets the dialog's *starting* location.
/// It is invoked once and never locks the folder — the user remains free to browse
/// anywhere else afterwards.
/// </summary>
public sealed class FileDialogController
{
    // Well-known control ids inside the Windows common file dialog.
    private const string FileNameEditAutomationId = "1148"; // the "File name" edit
    private const string FileNameComboAutomationId = "1137"; // combo wrapping the edit
    private const string AffirmativeButtonAutomationId = "1"; // Open / Save split button

    private readonly Window _dialog;

    public FileDialogController(Window dialog)
    {
        _dialog = dialog ?? throw new ArgumentNullException(nameof(dialog));
    }

    /// <summary>Process name (e.g. "photoshop.exe") that owns this dialog, or null.</summary>
    public string? OwningProcessName
    {
        get
        {
            try
            {
                var pid = _dialog.Properties.ProcessId.ValueOrDefault;
                if (pid <= 0) return null;
                using var proc = Process.GetProcessById(pid);
                var name = proc.ProcessName;
                return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                    ? name
                    : name + ".exe";
            }
            catch
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Best-effort read of the folder the dialog is currently displaying, parsed from
    /// the breadcrumb address bar whose Name is "Address: &lt;full path&gt;".
    /// </summary>
    public string? TryReadCurrentFolder()
    {
        try
        {
            // There can be several toolbars; find the one exposing the address text,
            // whose Name is "Address: <full path>".
            var toolbars = _dialog.FindAllDescendants(cf =>
                cf.ByControlType(ControlType.ToolBar));
            foreach (var tb in toolbars)
            {
                var name = tb.Name;
                if (!string.IsNullOrEmpty(name) &&
                    name.StartsWith("Address:", StringComparison.OrdinalIgnoreCase))
                {
                    var path = name["Address:".Length..].Trim();
                    return string.IsNullOrWhiteSpace(path) ? null : path;
                }
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>True once the user has typed a file name (so we must not interfere).</summary>
    public bool UserHasTypedFileName()
    {
        var edit = TryGetFileNameEdit();
        if (edit is null) return false;
        try
        {
            return !string.IsNullOrEmpty(edit.Text);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Set the dialog's initial folder to <paramref name="folder"/> by typing the path
    /// into the File name box and pressing Enter — the common dialog treats a bare
    /// directory path as "navigate here", so nothing is saved.
    ///
    /// This sets the starting location ONLY. It does not lock the dialog; the user can
    /// freely navigate elsewhere afterwards.
    /// </summary>
    /// <returns>true if we successfully issued the navigation.</returns>
    public bool TryNavigateTo(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder)) return false;

        var edit = TryGetFileNameEdit();
        if (edit is null) return false;

        try
        {
            // Trailing separator makes the dialog interpret the value as a folder.
            var target = folder.TrimEnd('\\', '/') + "\\";

            edit.Focus();
            edit.Text = target;

            var affirmative = _dialog.FindFirstChild(cf =>
                cf.ByAutomationId(AffirmativeButtonAutomationId));
            if (affirmative is not null)
            {
                affirmative.AsButton().Invoke();
            }
            else
            {
                FlaUI.Core.Input.Keyboard.Press(FlaUI.Core.WindowsAPI.VirtualKeyShort.ENTER);
            }

            // After navigation the dialog usually clears the edit itself; defensively
            // clear any leftover path so it can never be committed as a file name.
            try
            {
                if (!string.IsNullOrEmpty(edit.Text) && edit.Text.Contains('\\'))
                    edit.Text = string.Empty;
            }
            catch
            {
                // non-fatal
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private TextBox? TryGetFileNameEdit()
    {
        try
        {
            var edit = _dialog.FindFirstDescendant(cf =>
                cf.ByAutomationId(FileNameEditAutomationId));

            if (edit is null)
            {
                var combo = _dialog.FindFirstDescendant(cf =>
                    cf.ByAutomationId(FileNameComboAutomationId));
                edit = combo?.FindFirstDescendant(cf =>
                    cf.ByControlType(ControlType.Edit));
            }

            return edit?.AsTextBox();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Heuristic: is this window actually a native common file (Open/Save) dialog?
    /// Requires the "#32770" class plus the File name edit and affirmative button.
    /// </summary>
    public static bool LooksLikeFileDialog(Window window)
    {
        try
        {
            if (!string.Equals(window.ClassName, "#32770", StringComparison.Ordinal))
                return false;

            var edit = window.FindFirstDescendant(cf =>
                cf.ByAutomationId(FileNameEditAutomationId))
                ?? window.FindFirstDescendant(cf =>
                    cf.ByAutomationId(FileNameComboAutomationId));
            var button = window.FindFirstChild(cf =>
                cf.ByAutomationId(AffirmativeButtonAutomationId));

            return edit is not null && button is not null;
        }
        catch
        {
            return false;
        }
    }
}
