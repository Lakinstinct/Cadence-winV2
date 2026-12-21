using Cadence.UI.Screens;
using Cadence.UI.Screens.Inbox;
using Cadence.UI.Screens.Insights;
using Cadence.UI.Screens.Log;
using Cadence.UI.Screens.Proof;
using Cadence.UI.Screens.Recap;
using Cadence.UI.Screens.Settings;
using Cadence.UI.Screens.Today;
using Microsoft.UI.Xaml;
using Windows.ApplicationModel.DataTransfer;

namespace Cadence.App;

/// <summary>
/// The Phase 1 shell: one window that shows what the app actually found on this machine, so a build can be checked
/// without a single invented screen. The real surfaces arrive in Phase 3 and Phase 5, from the design system and the
/// view models the other half owns; nothing here pretends to be one of them.
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly Shell _shell;

    public MainWindow(Shell shell)
    {
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
        InitializeComponent();
        Title = "Cadence";
        // The proof's file pickers need the window's handle, and the design-system project cannot reach the app to ask.
        ProofFileDialogs.Window = WinRT.Interop.WindowNative.GetWindowHandle(this);
        AppWindow.Resize(new Windows.Graphics.SizeInt32(760, 560));
        if (_shell.IsCoreRunning)
        {
            // The core answered, so the window is the app: the frame with the one section that exists, Today.
            ShowApp();
            return;
        }

        // No core: the window says what this build found instead of drawing a day it does not have.
        SubtitleText.Text = "Native Windows shell. No WebView, no browser control, no network code in this process.";
        FooterText.Text = "The core is not running, so there is no day to show. The log below says why.";
        Refresh();
    }

    /// <summary>
    /// The frame, with Today in it. A section is registered here by the commit that builds it, so the toolbar never offers
    /// a place to go that leads nowhere.
    /// </summary>
    private void ShowApp()
    {
        var frame = new WindowFrame();
        frame.Register("Today", () => new TodaySection(_shell.Bridge));
        frame.Register("Log", () => new LogSection(_shell.Bridge));
        frame.Register("Insights", () => new InsightsSection(_shell.Bridge));
        frame.Register("Recap", () => new RecapSection(_shell.Bridge));
        frame.Register("Panel", () => new Cadence.UI.Screens.Panel.PanelSection(_shell.Bridge));
        frame.Register("Proof", () => new ProofSection(_shell.Bridge));
        frame.Register("Inbox", () => new InboxSection(_shell.Bridge));
        frame.Register("Settings", () => new SettingsSection(_shell.Bridge));
        frame.Open("Today");
        Content = frame;
    }

    private void Refresh()
    {
        StatusText.Text = _shell.Diagnostics();
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e) => _shell.OpenStoreFolder();

    private void CopyDiagnostics_Click(object sender, RoutedEventArgs e)
    {
        var package = new DataPackage();
        package.SetText(_shell.Diagnostics());
        Clipboard.SetContent(package);
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();
}
