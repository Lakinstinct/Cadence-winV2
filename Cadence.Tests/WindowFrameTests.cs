using Cadence.Platform;
using Xunit;

namespace Cadence.Tests;

/// <summary>
/// The window's remembered frame (UI-WIN-01): the Mac's first size and floor are its own numbers, and a frame read back from
/// the file has to survive being damaged, because a window at 0 by 0 is worse than a window at the first size.
/// </summary>
public sealed class WindowFrameTests
{
    private static string Folder()
    {
        var root = Path.Combine(Path.GetTempPath(), "cadence-window-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    [Fact]
    public void TheFirstSizeAndTheFloorAreTheMacsOwnNumbers()
    {
        Assert.Equal(1100, WindowFrameSize.Initial.Width);
        Assert.Equal(760, WindowFrameSize.Initial.Height);
        Assert.Equal(360, WindowFrameSize.Minimum.Width);
        Assert.Equal(480, WindowFrameSize.Minimum.Height);
    }

    [Fact]
    public void AFrameBelowTheFloorIsLiftedToIt()
    {
        var small = new WindowFrameSize(200, 100, 40, 50).AtLeastMinimum();
        Assert.Equal(360, small.Width);
        Assert.Equal(480, small.Height);
        // The place is the person's, not the size's: clamping the size must not move the window.
        Assert.Equal(40, small.X);
        Assert.Equal(50, small.Y);
    }

    [Fact]
    public void TheFrameComesBackExactlyAsItWentIn()
    {
        var folders = DataFolders.At(Folder());
        new WindowsSettings(Window: new WindowFrameSize(1280, 820, 120, 64)).Save(folders);

        Assert.Equal(new WindowFrameSize(1280, 820, 120, 64), WindowsSettings.Load(folders).Window);
    }

    [Fact]
    public void AFrameWithNoSizeIsForgottenRatherThanHalfRead()
    {
        var folders = DataFolders.At(Folder());
        new WindowsSettings().Save(folders);
        File.WriteAllText(folders.WindowsSettings, "{\"window\":{\"x\":40,\"y\":50}}");

        Assert.Null(WindowsSettings.Load(folders).Window);
    }
}
