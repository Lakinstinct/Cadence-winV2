using Cadence.DesignSystem.Geometry;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The reserved scroll bar gutter (WindowRoot.swift:147-155): a section that scrolls and one that does not must end at the same
/// content edge, so switching between them never moves the page sideways.
/// </summary>
public class ScrollGutterTests
{
    [Fact]
    public void AnOverlayScrollBarTakesNoRoom()
    {
        Assert.Equal(0, ScrollGutter.Width(autoHideScrollBars: true, rasterizationScale: 1.5));
    }

    [Fact]
    public void AScrollBarThatAlwaysShowsReservesItsOwnWidth()
    {
        Assert.Equal(ScrollGutter.SystemWidth, ScrollGutter.Width(autoHideScrollBars: false, rasterizationScale: 1));
    }

    [Fact]
    public void TheGutterFollowsTheDisplayScale()
    {
        Assert.Equal(ScrollGutter.SystemWidth * 1.5, ScrollGutter.Width(autoHideScrollBars: false, rasterizationScale: 1.5));
    }

    [Fact]
    public void AScaleThatIsNotYetKnownIsTreatedAsOneToOne()
    {
        Assert.Equal(ScrollGutter.SystemWidth, ScrollGutter.Width(autoHideScrollBars: false, rasterizationScale: 0));
    }
}
