using System.Reflection;
using Xunit;

namespace Cadence.UITests;

/// <summary>
/// The prompt's first rule, checked against the built app rather than promised in a document: the shell carries no
/// browser control. A WebView2 reference would appear here as a referenced assembly, and a browser runtime would appear
/// as a shipped file. The Windows App SDK delivers `WebView2Loader.dll` as a framework asset whether or not one is used,
/// so `build/NoBrowserPayload.targets` drops it from the output; if it ever comes back, this test says so.
/// </summary>
public class NoBrowserTests
{
    private static Assembly AppAssembly => typeof(Cadence.App.Shell).Assembly;

    [Fact]
    public void TheAppReferencesNoBrowserControl()
    {
        var references = AppAssembly.GetReferencedAssemblies().Select(name => name.Name ?? string.Empty).ToList();
        Assert.DoesNotContain(references, name => name.Contains("WebView", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(references, name => name.Contains("CefSharp", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(references, name => name.Contains("Electron", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(references, name => name.Contains("Chromium", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void NoBrowserRuntimeIsShippedBesideTheApp()
    {
        var folder = Path.GetDirectoryName(AppAssembly.Location)!;
        var folders = Directory.GetDirectories(folder).Select(Path.GetFileName).ToList();
        Assert.DoesNotContain("WebView2", folders, StringComparer.OrdinalIgnoreCase);
        var browserFiles = Directory.GetFiles(folder, "*WebView2*", SearchOption.AllDirectories);
        Assert.Empty(browserFiles);
    }

    [Fact]
    public void TheShellIsTheAssemblyTheInstallerShips()
    {
        Assert.Equal("Cadence", AppAssembly.GetName().Name);
    }
}
