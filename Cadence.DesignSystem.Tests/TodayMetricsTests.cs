using Cadence.Contracts;
using Cadence.DesignSystem.Today;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The day's metric cards: the core's numbers, worded for the card and kept in the Mac's order.
/// </summary>
public sealed class TodayMetricsTests
{
    private static DayMetricDto Card(string label, params DayMetricPartDto[] value) =>
        new(label, "A sentence.", value, "Compared with last week", [], "Spoken line.");

    [Fact]
    public void ANumberAndItsUnitAreJoinedTheWayTheRoleSetsThem()
    {
        Assert.Equal("3 reviews", TodayMetrics.Value([new DayMetricPartDto("3", "reviews")]));
        Assert.Equal("92%", TodayMetrics.Value([new DayMetricPartDto("92", "%")]));
        Assert.Equal("4h 20m", TodayMetrics.Value([new DayMetricPartDto("4", "h"), new DayMetricPartDto("20", "m")]));
    }

    [Fact]
    public void NoValueIsADashRatherThanAZero()
    {
        Assert.Equal("-", TodayMetrics.Value([]));
        Assert.Equal("-", TodayMetrics.Value(null));
        Assert.Equal("-", TodayMetrics.Value([new DayMetricPartDto("")]));
    }

    [Fact]
    public void TheCardsComeInTheMacsOrder()
    {
        var ordered = TodayMetrics.InOrder([
            Card("Beyond the plan"), Card("Delivery"), Card("Day length"), Card("Reviews"),
        ]);

        Assert.Equal(["Delivery", "Reviews", "Day length", "Beyond the plan"], ordered.Select(card => card.Label));
    }

    [Fact]
    public void ACardTheShellDidNotExpectIsKeptRatherThanDropped()
    {
        var ordered = TodayMetrics.InOrder([Card("Delivery"), Card("Something new")]);

        Assert.Equal(["Delivery", "Something new"], ordered.Select(card => card.Label));
    }

    [Fact]
    public void NoCardsMeansNothingToDraw()
    {
        Assert.Empty(TodayMetrics.InOrder(null));
        Assert.Empty(TodayMetrics.InOrder([]));
    }
}
