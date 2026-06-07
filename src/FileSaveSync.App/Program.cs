using FileSaveSync.App.Update;

namespace FileSaveSync.App;

internal static class Program
{
    private static Mutex? _singleInstance;

    [STAThread]
    private static void Main()
    {
        // Single-instance guard so we don't run two watchers at once.
        _singleInstance = new Mutex(initiallyOwned: true, "FileSaveSync.SingleInstance", out var isNew);
        if (!isNew)
        {
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        using var tray = new TrayApplication();
        tray.Start();

        // Fire-and-forget background check for a newer release.
        _ = UpdateChecker.Default().CheckAndNotifyAsync();

        Application.Run();

        _singleInstance.ReleaseMutex();
    }
}
