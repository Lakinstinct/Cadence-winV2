using Cadence.Contracts;
using Cadence.DesignSystem.Today;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The rhythm band's scale: the floor and ceiling that keep a quiet week and a busy week both readable.</summary>
public sealed class BandScaleTests
{
    private static TodayBandDto Band(params int[] items) =>
        new(
            [.. items.Select((value, index) => new BandPointDto(new DateOnly(2026, 12, 1).AddDays(index), value, null, null, true))],
            new DateOnly(2026, 12, 20), null, 4, 9, null, null, false, "16:48", null, "voice", "legend", []);

    [Fact]
    public void TheTopIsTheCeilingUnlessADayIsBusier()
    {
        Assert.Equal(11.5, new BandScale(Band(3, 5, 7)).Range.Top);
        Assert.Equal(20.5, new BandScale(Band(3, 20)).Range.Top);
    }

    [Fact]
    public void TheBottomIsTheFloorUnlessADayIsQuieter()
    {
        Assert.Equal(2.5, new BandScale(Band(3, 5, 7)).Range.Bottom);
        Assert.Equal(-0.5, new BandScale(Band(0, 5)).Range.Bottom);
    }

    [Fact]
    public void AHigherCountSitsHigherUpTheBand()
    {
        var scale = new BandScale(Band(2, 6, 10));
        Assert.True(scale.Y(10) < scale.Y(6));
        Assert.True(scale.Y(6) < scale.Y(2));
    }

    [Fact]
    public void TheTicksOutsideTheRangeAreNotDrawn()
    {
        var scale = new BandScale(Band(3, 5));
        Assert.True(scale.ShowsTick(4));
        Assert.True(scale.ShowsTick(8));
        // The ceiling is 11, so the 12 tick sits above the band's top and is not drawn: a tick outside the range would claim a
        // value the chart does not show.
        Assert.False(scale.ShowsTick(12));

        // A day of 30 stretches the top to 30.5, and then the 12 tick is inside the range.
        var busy = new BandScale(Band(30));
        Assert.True(busy.ShowsTick(12));
    }

    [Fact]
    public void TodayHasItsOwnSlotSoItsMarkStaysInsideTheBand()
    {
        // Eight counted days and today is nine slots; today sits on the last one, at the band's own width less its inset.
        var band = Band(1, 2, 3, 4, 5, 6, 7, 8);
        Assert.Equal(9, BandScale.Slots(band));
        // A dot is a radius in from each edge, so the first and last are whole discs rather than halves, and the band keeps its
        // own inset at the trailing edge as it always did.
        Assert.Equal(BandScale.Dot, BandScale.X(0, 9, 600));
        Assert.Equal(600 - BandScale.Inset - BandScale.Dot, BandScale.X(8, 9, 600));
        // And with nothing logged today the slot is still there, which is why the placeholder lands in the same place.
        Assert.Equal(9, BandScale.Slots(band with { Today = null }));
        Assert.Equal(600 - BandScale.Inset - BandScale.Dot, BandScale.X(8, 9, 600));
    }
}
