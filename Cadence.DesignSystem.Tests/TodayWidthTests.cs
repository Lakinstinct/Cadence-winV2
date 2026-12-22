using Cadence.DesignSystem.Today;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Today's three designed widths (the Mac's <c>TodayWidth.of</c>): wide above 800, narrow at or below it, compact below 480.
/// </summary>
public sealed class TodayWidthTests
{
    [Theory]
    [InlineData(1400, TodayWidth.Wide)]
    [InlineData(801, TodayWidth.Wide)]
    [InlineData(800, TodayWidth.Narrow)]
    [InlineData(681, TodayWidth.Narrow)]
    [InlineData(480, TodayWidth.Narrow)]
    [InlineData(479, TodayWidth.Compact)]
    [InlineData(360, TodayWidth.Compact)]
    public void TheWidthsBreakWhereTheMacBreaksThem(double windowWidth, TodayWidth expected) =>
        Assert.Equal(expected, TodayGeometry.Of(windowWidth));

    [Fact]
    public void TheHeroInsetTightensOnlyWhenCompact()
    {
        Assert.Equal(24, TodayGeometry.SideFor(TodayWidth.Wide));
        Assert.Equal(24, TodayGeometry.SideFor(TodayWidth.Narrow));
        Assert.Equal(16, TodayGeometry.SideFor(TodayWidth.Compact));
    }

    [Fact]
    public void TheSentenceIsCappedAtTheMacs544OnlyWhenWide()
    {
        Assert.Equal(544, TodayGeometry.SentenceCapFor(TodayWidth.Wide, 1200));
        // The cap still applies when the column is only a little wider than it.
        Assert.Equal(544, TodayGeometry.SentenceCapFor(TodayWidth.Wide, 600));
        // And a column narrower than the cap gets its own width, never a line wider than the space it is in.
        Assert.Equal(400, TodayGeometry.SentenceCapFor(TodayWidth.Wide, 400));
        Assert.Equal(780, TodayGeometry.SentenceCapFor(TodayWidth.Narrow, 780));
    }

    [Fact]
    public void TempoIs150WideNinetySixNarrowAndGoneWhenCompact()
    {
        Assert.Equal(150, TodayGeometry.TempoFor(TodayWidth.Wide));
        Assert.Equal(96, TodayGeometry.TempoFor(TodayWidth.Narrow));
        // Zero, not a smaller character: the Mac hides Tempo when compact rather than shrinking it again.
        Assert.Equal(0, TodayGeometry.TempoFor(TodayWidth.Compact));
    }
}
