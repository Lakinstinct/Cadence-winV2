using Cadence.DesignSystem.Panel;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Where the panel opens. The Mac anchors its popover to the menu-bar item; the tray flyout does the same against
/// whichever edge the taskbar is on, and these pin the arithmetic before any window uses it.
/// </summary>
public sealed class PanelPlacementTests
{
    private const double Width = 340;
    private const double Height = 420;

    // A 1920x1080 screen with a 48-pixel taskbar along the bottom.
    private static readonly ScreenRect BottomWork = new(0, 0, 1920, 1032);
    private static readonly ScreenRect BottomIcon = new(1860, 1044, 24, 24);

    [Fact]
    public void ABottomTaskbarHangsThePanelAboveTheIconAndAlignsItsTrailingEdge()
    {
        // A taskbar that hides itself: the work area is the whole screen, so the icon is inside it and the gap is real.
        var autoHide = new ScreenRect(0, 0, 1920, 1080);
        var placed = PanelPlacement.Place(BottomIcon, autoHide, Width, Height, TaskbarEdge.Bottom);

        Assert.Equal(BottomIcon.Right - Width, placed.X);
        Assert.Equal(BottomIcon.Y - PanelPlacement.Gap - Height, placed.Y);
        Assert.Equal(Width, placed.Width);
        Assert.Equal(Height, placed.Height);

        // And the gap really is a gap: the panel's bottom edge is the icon's top edge less the gap.
        Assert.Equal(BottomIcon.Y - PanelPlacement.Gap, placed.Bottom);
    }

    [Fact]
    public void WithAShownTaskbarThePanelSitsOnItsEdgeNotOverIt()
    {
        // The tray icon lives in the taskbar, which is outside the work area, so hanging the panel a gap above the icon
        // would put its last 8 pixels over the taskbar. It is pulled back to the work area's edge instead.
        var placed = PanelPlacement.Place(BottomIcon, BottomWork, Width, Height, TaskbarEdge.Bottom);

        Assert.Equal(BottomIcon.Right - Width, placed.X);
        Assert.Equal(BottomWork.Bottom - Height, placed.Y);
        Assert.Equal(BottomWork.Bottom, placed.Bottom);
    }

    [Fact]
    public void ATopTaskbarHangsItBelow()
    {
        var work = new ScreenRect(0, 48, 1920, 1032);
        var icon = new ScreenRect(1860, 12, 24, 24);

        var placed = PanelPlacement.Place(icon, work, Width, Height, TaskbarEdge.Top);

        // The icon is in the top taskbar, above the work area, so the panel is pulled down to the work area's top edge.
        Assert.Equal(icon.Right - Width, placed.X);
        Assert.Equal(work.Y, placed.Y);
    }

    [Fact]
    public void ALeftTaskbarPutsItBesideTheIconAndATopTaskbarOnTheRightPutsItTheOtherSide()
    {
        var work = new ScreenRect(48, 0, 1872, 1080);
        var icon = new ScreenRect(12, 500, 24, 24);

        // The icon is in the left taskbar, left of the work area, so the panel starts at the work area's left edge.
        var beside = PanelPlacement.Place(icon, work, Width, Height, TaskbarEdge.Left);
        Assert.Equal(work.X, beside.X);
        Assert.Equal(icon.Y, beside.Y);

        var work2 = new ScreenRect(0, 0, 1872, 1080);
        var icon2 = new ScreenRect(1860, 500, 24, 24);
        // A right taskbar: the icon is in it, and the panel to its left already fits inside the work area, so it takes
        // the gap rather than the work area's edge.
        var other = PanelPlacement.Place(icon2, work2, Width, Height, TaskbarEdge.Right);
        Assert.Equal(icon2.X - PanelPlacement.Gap - Width, other.X);
        Assert.True(other.Right <= work2.Right);
        Assert.Equal(icon2.Y, other.Y);
    }

    [Fact]
    public void ItIsNeverPushedOffTheScreen()
    {
        // A tray icon in the last column: aligning the trailing edge would leave it 60 points off the left of a narrow
        // screen, so it is clamped and stays wholly inside the work area.
        var narrow = new ScreenRect(0, 0, 320, 1032);
        var placed = PanelPlacement.Place(new ScreenRect(300, 1044, 24, 24), narrow, Width, Height, TaskbarEdge.Bottom);
        Assert.Equal(0, placed.X);

        // An icon near the top of a tall screen: the panel would start above the work area, so it is clamped down.
        var tallIcon = new ScreenRect(1000, 20, 24, 24);
        var low = PanelPlacement.Place(tallIcon, BottomWork, Width, Height, TaskbarEdge.Bottom);
        Assert.Equal(0, low.Y);

        // And the same at the other end.
        var high = PanelPlacement.Place(new ScreenRect(1000, 1030, 24, 24), BottomWork, Width, Height, TaskbarEdge.Top);
        Assert.Equal(BottomWork.Bottom - Height, high.Y);
    }

    [Fact]
    public void EveryEdgeStaysInsideTheWorkAreaWhereverTheIconIs()
    {
        // A sweep rather than a handful: for each edge, every icon position across the screen, the panel is inside.
        var cases = new (TaskbarEdge Edge, ScreenRect Work, ScreenRect Icon)[]
        {
            (TaskbarEdge.Bottom, BottomWork, new ScreenRect(0, 1044, 24, 24)),
            (TaskbarEdge.Bottom, BottomWork, new ScreenRect(1896, 1044, 24, 24)),
            (TaskbarEdge.Top, new ScreenRect(0, 48, 1920, 1032), new ScreenRect(0, 0, 24, 24)),
            (TaskbarEdge.Top, new ScreenRect(0, 48, 1920, 1032), new ScreenRect(1896, 24, 24, 24)),
            (TaskbarEdge.Left, new ScreenRect(48, 0, 1872, 1080), new ScreenRect(0, 0, 24, 24)),
            (TaskbarEdge.Left, new ScreenRect(48, 0, 1872, 1080), new ScreenRect(24, 1056, 24, 24)),
            (TaskbarEdge.Right, new ScreenRect(0, 0, 1872, 1080), new ScreenRect(1872, 0, 24, 24)),
            (TaskbarEdge.Right, new ScreenRect(0, 0, 1872, 1080), new ScreenRect(1872, 1056, 24, 24)),
        };

        foreach (var (edge, work, icon) in cases)
        {
            for (var step = 0; step <= 20; step++)
            {
                var shifted = icon with
                {
                    X = edge is TaskbarEdge.Bottom or TaskbarEdge.Top ? icon.X : icon.X,
                    Y = edge is TaskbarEdge.Left or TaskbarEdge.Right ? work.Y + (work.Height - icon.Height) * step / 20.0 : icon.Y,
                };

                var placed = PanelPlacement.Place(shifted, work, Width, Height, edge);
                Assert.True(placed.X >= work.X, $"{edge}: left {placed.X} < {work.X}");
                Assert.True(placed.Y >= work.Y, $"{edge}: top {placed.Y} < {work.Y}");
                Assert.True(placed.Right <= work.Right + 0.0001, $"{edge}: right {placed.Right} > {work.Right}");
                Assert.True(placed.Bottom <= work.Bottom + 0.0001, $"{edge}: bottom {placed.Bottom} > {work.Bottom}");
            }
        }
    }

    [Fact]
    public void APanelBiggerThanTheWorkAreaIsPutAtItsEdgeRatherThanOffIt()
    {
        var small = new ScreenRect(0, 0, 300, 200);
        var placed = PanelPlacement.Place(new ScreenRect(280, 210, 16, 16), small, Width, Height, TaskbarEdge.Bottom);

        Assert.Equal(0, placed.X);
        Assert.Equal(0, placed.Y);
        // The size is the panel's own; only the position gives way.
        Assert.Equal(Width, placed.Width);
        Assert.Equal(Height, placed.Height);
    }
}
