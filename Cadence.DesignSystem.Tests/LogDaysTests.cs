using Cadence.Contracts;
using Cadence.DesignSystem.Log;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The Log's ordering rule: days newest first, and inside a day the entries newest first (CORE-UI-088). The row asked for an
/// ordering assertion beside its screenshot and had neither, because the order was written into the view's drawing loop.
/// </summary>
public sealed class LogDaysTests
{
    private static readonly DateOnly Monday = new(2026, 10, 26);
    private static readonly DateOnly Tuesday = new(2026, 10, 27);
    private static readonly DateOnly Wednesday = new(2026, 10, 28);

    private static EntryDto Entry(string id, DateOnly day, int? hour, int minute = 0) => new(
        id,
        day,
        EntryKind.Shipped,
        Family.Delivery,
        id,
        hour is { } h ? new DateTimeOffset(day.ToDateTime(new TimeOnly(h, minute)), TimeSpan.Zero) : null,
        null,
        1,
        null,
        [],
        [],
        Origin.SelfReported,
        null,
        null,
        EntryStatus.Accepted,
        false,
        false,
        ExportPolicy.TitlesAndKeys);

    [Fact]
    public void DaysComeNewestFirst()
    {
        var groups = LogDays.Group([Entry("a", Monday, 9), Entry("b", Wednesday, 9), Entry("c", Tuesday, 9)]);

        Assert.Equal([Wednesday, Tuesday, Monday], groups.Select(group => group.Day));
    }

    [Fact]
    public void InsideADayTheEntriesComeNewestFirst()
    {
        var groups = LogDays.Group([Entry("early", Tuesday, 9), Entry("late", Tuesday, 17), Entry("mid", Tuesday, 13)]);

        var day = Assert.Single(groups);
        Assert.Equal(["late", "mid", "early"], day.Entries.Select(entry => entry.Id));
    }

    [Fact]
    public void AnEntryWithNoTimeSortsAfterTheTimedOnesInItsDay()
    {
        // A line logged without a time is the day's least specific fact; putting it first would push every timed row down.
        var groups = LogDays.Group([Entry("untimed", Tuesday, null), Entry("timed", Tuesday, 9)]);

        var day = Assert.Single(groups);
        Assert.Equal(["timed", "untimed"], day.Entries.Select(entry => entry.Id));
    }

    [Fact]
    public void EveryEntryLandsInItsOwnDayAndNoEntryIsLost()
    {
        var entries = new[]
        {
            Entry("a", Monday, 9), Entry("b", Monday, 10), Entry("c", Tuesday, 9), Entry("d", Wednesday, null),
        };

        var groups = LogDays.Group(entries);

        Assert.Equal(3, groups.Count);
        Assert.Equal(entries.Length, groups.Sum(group => group.Entries.Count));
        Assert.All(groups, group => Assert.All(group.Entries, entry => Assert.Equal(group.Day, entry.Day)));
    }

    [Fact]
    public void AnEmptyLogHasNoDays()
    {
        Assert.Empty(LogDays.Group([]));
    }
}
