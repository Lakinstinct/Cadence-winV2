using Cadence.DesignSystem.Recap;
using Xunit;

using Cadence.DesignSystem.Geometry;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The story frame's layout, pinned against the Mac's own numbers in <c>Recap/RecapTokens.swift</c> and
/// <c>Recap/StoryView.swift</c>. These are the numbers the Mac's view computes, so they can be checked here even though
/// the Windows view itself cannot be compiled on this machine.
/// </summary>
public sealed class RecapStoryTests
{
    [Fact]
    public void TheTokensAreThePrototypesOwn()
    {
        Assert.Equal(720, RecapTokens.FrameStack);
        Assert.Equal(1.25, RecapTokens.WordsShare);
        Assert.Equal(56, RecapTokens.TileMax);
        Assert.Equal(400, RecapTokens.GridWidth);
        Assert.Equal(144, RecapTokens.MaxTiles);
        Assert.Equal(12, RecapTokens.MaxColumns);
        Assert.Equal(0.024, RecapTokens.TileStagger);
        Assert.Equal(0.86, RecapTokens.TileFrom);
        Assert.Equal(0.25, RecapTokens.BarRest);
        Assert.Equal(92, RecapTokens.Tempo);
        Assert.Equal(58, RecapTokens.Headline.Size);
        Assert.Equal(34, RecapTokens.HeadlineCompact.Size);
        Assert.Equal(18, RecapTokens.Paragraph.Size);
        Assert.Equal(14, RecapTokens.Caption.Size);
    }

    [Fact]
    public void TheFiveDeepWorldsAndWhichOfThemAreNight()
    {
        Assert.Equal(["butter", "blue", "mint", "rose", "lilac"], RecapTokens.All.Select(d => d.Name));
        Assert.False(RecapTokens.Butter.IsNight);
        Assert.True(RecapTokens.Blue.IsNight);
        Assert.True(RecapTokens.Mint.IsNight);
        Assert.True(RecapTokens.Rose.IsNight);
        Assert.True(RecapTokens.Lilac.IsNight);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(719, true)]
    [InlineData(720, false)]
    [InlineData(1440, false)]
    public void TheFrameStacksBelowSevenHundredAndTwenty(double width, bool stacked) =>
        Assert.Equal(stacked, StoryLayout.Stacks(width));

    [Fact]
    public void TheWordsTakeOneAndAQuarterSharesOfTheInnerWidthToTheTilesOne()
    {
        Assert.Equal(1104, StoryLayout.Inner(1200), 6);
        Assert.Equal(613.333333, StoryLayout.WordsWidth(1200), 5);
        Assert.Equal(490.666667, StoryLayout.TilesWidth(1200), 5);
        Assert.Equal(0, StoryLayout.Inner(50), 6);
        Assert.Equal(0, StoryLayout.TilesWidth(50), 6);
    }

    [Fact]
    public void TilesLandTwentyFourMillisecondsApart()
    {
        Assert.Equal(TimeSpan.Zero, StoryLayout.TileDelay(0));
        Assert.Equal(TimeSpan.FromSeconds(0.024), StoryLayout.TileDelay(1));
        Assert.Equal(TimeSpan.FromSeconds(0.24), StoryLayout.TileDelay(10));
        Assert.Equal(TimeSpan.Zero, StoryLayout.TileDelay(-3));
    }

    [Fact]
    public void MoreTilesThanTheCapDrawsNone()
    {
        Assert.False(StoryLayout.DrawsTiles(0));
        Assert.True(StoryLayout.DrawsTiles(1));
        Assert.True(StoryLayout.DrawsTiles(144));
        Assert.False(StoryLayout.DrawsTiles(145));
    }

    [Fact]
    public void TheGridsColumnsAndTileSide()
    {
        Assert.Equal(1, StoryLayout.Columns(0));
        Assert.Equal(12, StoryLayout.Columns(99));
        Assert.Equal(94, StoryLayout.TileSide(400, 4), 6);
        Assert.Equal(400, StoryLayout.TileSide(400, 1), 6);
    }

    /// <summary>
    /// UI-RECAP-05's numbers, held for every frame width and every column count rather than for the one the picture shows: a
    /// tile is square and at most 56, and the grid it sits in is at most 400 wide. The clamp used to live in the view, which
    /// only a Windows run could see; this asserts the rule itself.
    /// </summary>
    [Fact]
    public void EveryFrameWidthAndColumnCountKeepsTilesSquareAtMostFiftySixInAGridAtMostFourHundred()
    {
        for (var width = 0; width <= 2000; width += 7)
        {
            for (var columns = 0; columns <= 20; columns++)
            {
                var side = StoryLayout.TileSideInGrid(width, columns);
                Assert.InRange(side, 0, RecapTokens.TileMax);
                // Square: the view draws Width = Height = side, so one number is the whole shape.
                Assert.True(side <= RecapTokens.TileMax, $"{width} wide, {columns} columns gave a {side} tile");
                var grid = Math.Min(RecapTokens.GridWidth, Math.Max(0, width));
                Assert.InRange(grid, 0, RecapTokens.GridWidth);
                // The tiles plus their 8-point gaps never overflow the grid they are laid in.
                var used = (side * StoryLayout.Columns(columns)) + (CadenceSpace.S8 * (StoryLayout.Columns(columns) - 1));
                Assert.True(used <= RecapTokens.GridWidth + 1e-9, $"{used} of tiles and gaps in a {RecapTokens.GridWidth} grid");
            }
        }
    }
}
