using Cadence.Contracts;
using Cadence.DesignSystem.Today;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The ribbon's split, which is the part of the band a picture cannot check: a two-tone fill with the median in the wrong
/// place looks plausible and is wrong.</summary>
public sealed class BandRibbonTests
{
    private static TodayBandDto Band(IReadOnlyList<BandPointDto> history, int? todayMedian = 6, int low = 4, int high = 9) => new(
        history, new DateOnly(2026, 12, 3), 7, low, high, null, null, false, "now", null, "voice", "legend", [], todayMedian);

    [Fact]
    public void TheHighBandRunsFromTheHighToTheMedianAndTheLowFromTheMedianToTheLow()
    {
        var band = Band([new BandPointDto(new DateOnly(2026, 12, 1), 6, 4, 9, true, 6)]);
        var bands = BandRibbon.Bands(band);

        Assert.NotNull(bands);
        var (high, low) = bands!.Value;
        Assert.Equal(new BandRibbon.Step(0, 9, 6), high[0]);
        Assert.Equal(new BandRibbon.Step(0, 6, 4), low[0]);
        // Today is the last step, from the day's own range.
        Assert.Equal(new BandRibbon.Step(1, 9, 6), high[^1]);
    }

    [Fact]
    public void TheRunStartsAtTheFirstDateThatHasARange()
    {
        var band = Band(
        [
            new BandPointDto(new DateOnly(2026, 11, 30), 3, null, null, false),
            new BandPointDto(new DateOnly(2026, 12, 1), 6, 4, 9, true, 6),
        ]);

        var (high, _) = BandRibbon.Bands(band)!.Value;

        // Two steps, not three: the date with no range is not drawn, and the ribbon does not start at the band's left edge.
        Assert.Equal(2, high.Count);
        Assert.Equal(1, high[0].Index);
    }

    [Fact]
    public void NoRangeAtAllDrawsNoRibbon()
    {
        Assert.Null(BandRibbon.Bands(Band([new BandPointDto(new DateOnly(2026, 12, 1), 6, null, null, false)], todayMedian: null)));
    }

    [Fact]
    public void ARangeWithoutItsMedianStopsTheRunRatherThanSplittingAtAGuess()
    {
        var band = Band(
        [
            new BandPointDto(new DateOnly(2026, 12, 1), 6, 4, 9, true, 6),
            new BandPointDto(new DateOnly(2026, 12, 2), 6, 4, 9, true, null),
        ]);

        var (high, _) = BandRibbon.Bands(band)!.Value;

        Assert.Single(high);
        Assert.Equal(0, high[0].Index);
    }
}
