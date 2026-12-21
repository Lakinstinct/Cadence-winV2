using Microsoft.UI.Xaml;

namespace Cadence.UI.CaptureHarness;

/// <summary>
/// The application object WinUI needs. Its resources come from App.xaml, which merges the WinUI control set the way
/// <c>Cadence.App/App.xaml</c> does; the harness drives its own window, so nothing is launched here.
/// </summary>
public sealed partial class HarnessApp : Application
{
    public HarnessApp()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
    }
}
