using Cadence.Diagnostics;
using Microsoft.UI.Xaml;

namespace Cadence.App;

/// <summary>
/// The shell's lifetime. Everything that must exist before a window does is built once, in order: the store's folders,
/// the log, the crash reporter, the settings, the single-instance guard, then the bridge. A failure anywhere in that
/// chain is written to the crash report and the app stops rather than opening a window that cannot work.
/// </summary>
public partial class App : Application
{
    private Shell? _shell;
    private Window? _window;

    public App() => InitializeComponent();

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            _shell = Shell.Start();
            if (_shell.IsAnotherInstance)
            {
                // The running app has been asked to come forward. This process has nothing to do.
                _shell.Dispose();
                Exit();
                return;
            }

            _window = new MainWindow(_shell);
            _window.Closed += (_, _) =>
            {
                _shell?.Dispose();
                _shell = null;
            };
            _window.Activate();
            _shell.BringToFrontRequested += () => DispatcherQueue.TryEnqueue(() => _window?.Activate());
        }
        catch (Exception failure)
        {
            _shell?.ReportCrash("startup", failure);
            _shell?.Dispose();
            throw;
        }
    }
}
