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
        AppWindow.Resize(new Windows.Graphics.SizeInt32(760, 560));
        SubtitleText.Text = "Native Windows shell. No WebView, no browser control, no network code in this process.";
        FooterText.Text = "Phase 1 shell: the store, the log, the crash report and the bridge to the core. The screens arrive in Phase 3 and Phase 5.";
        Refresh();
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
