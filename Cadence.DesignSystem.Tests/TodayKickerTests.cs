using Cadence.DesignSystem.Today;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The hero's kicker line: the Mac's format, and the day it would be wrong on.</summary>
public sealed class TodayKickerTests
{
    [Fact]
    public void TheDateIsTheWeekdaysFullNameAndTheShortMonth()
    {
        Assert.Equal("Thursday, 29 Oct", TodayKicker.Date(new DateOnly(2026, 10, 29)));
        Assert.Equal("Sunday, 1 Nov", TodayKicker.Date(new DateOnly(2026, 11, 1)));
        Assert.Equal("Saturday, 3 Jan", TodayKicker.Date(new DateOnly(2026, 1, 3)));
    }

    [Fact]
    public void TheLineCarriesTheFirstActivityAndOnCallOnlyWhenTheyAreTrue()
    {
        var day = new DateOnly(2026, 10, 29);
        Assert.Equal("Thursday, 29 Oct", TodayKicker.For(day));
        Assert.Equal("Thursday, 29 Oct, first activity 09:41", TodayKicker.For(day, new TimeOnly(9, 41)));
        Assert.Equal("Thursday, 29 Oct, on call", TodayKicker.For(day, onCall: true));
        Assert.Equal(
            "Thursday, 29 Oct, first activity 07:05, on call",
            TodayKicker.For(day, new TimeOnly(7, 5), onCall: true));
    }

    [Fact]
    public void MidnightIsMidnightRatherThanAnEmptyTime()
    {
        Assert.Equal("Friday, 30 Oct, first activity 00:00", TodayKicker.For(new DateOnly(2026, 10, 30), new TimeOnly(0, 0)));
    }
}
