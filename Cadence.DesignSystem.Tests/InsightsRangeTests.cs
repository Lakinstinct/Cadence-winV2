using Cadence.DesignSystem.Insights;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The three ranges' days, against the core's own resolve rule.</summary>
public sealed class InsightsRangeTests
{
    private static readonly DateOnly Friday = new(2026, 10, 30);

    [Fact]
    public void AWeekRunsFromMondayToToday()
    {
        var (from, to) = InsightsRange.Week.Resolve(Friday);
        Assert.Equal(new DateOnly(2026, 10, 26), from);
        Assert.Equal(Friday, to);
        // A Monday is its own week's first day, not the one before.
        Assert.Equal(new DateOnly(2026, 10, 26), InsightsRanges.MondayOf(new DateOnly(2026, 10, 26)));
        Assert.Equal(new DateOnly(2026, 10, 26), InsightsRanges.MondayOf(new DateOnly(2026, 11, 1)));
    }

    [Fact]
    public void AMonthRunsFromTheFirstToToday()
    {
        var (from, to) = InsightsRange.Month.Resolve(Friday);
        Assert.Equal(new DateOnly(2026, 10, 1), from);
        Assert.Equal(Friday, to);
    }

    [Fact]
    public void ACycleUsesTheConfiguredStartWhenItIsUsable()
    {
        var start = new DateOnly(2026, 10, 1);
        Assert.Equal(start, InsightsRange.Cycle.Resolve(Friday, start).From);
        // A start after today is not usable, and falls back to the financial year: October is the month the year turns in, so
        // a day in October belongs to the cycle that began that October.
        Assert.Equal(new DateOnly(2026, 10, 1), InsightsRange.Cycle.Resolve(Friday, new DateOnly(2027, 1, 1)).From);
    }

    [Fact]
    public void ACycleWithoutAStartBeginsOnTheFirstOfOctober()
    {
        Assert.Equal(new DateOnly(2026, 10, 1), InsightsRange.Cycle.Resolve(Friday).From);
        // Before October, the cycle began in the previous year.
        Assert.Equal(new DateOnly(2025, 10, 1), InsightsRange.Cycle.Resolve(new DateOnly(2026, 3, 4)).From);
        // And on 1 October itself, that day is the start.
        Assert.Equal(new DateOnly(2026, 10, 1), InsightsRange.Cycle.Resolve(new DateOnly(2026, 10, 1)).From);
    }

    [Fact]
    public void TheSegmentSaysWeekMonthCycleAndTheRangeCarriesItsOwnLabel()
    {
        Assert.Equal(["Week", "Month", "Cycle"], InsightsRanges.All.Select(range => range.Title()));
        var range = InsightsRange.Week.ToRange(Friday);
        Assert.Equal(Cadence.Contracts.RangeKind.Week, range.Kind);
        Assert.Equal("26 Oct to 30 Oct", range.Label);
    }
}
