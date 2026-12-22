using Cadence.DesignSystem.Panel;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>A pause runs to the top of the hour after next, as the Mac's suggested end does.</summary>
public sealed class CapturePauseTests
{
    private static DateTimeOffset At(int hour, int minute) =>
        new(2026, 12, 22, hour, minute, 0, TimeSpan.FromHours(5.5));

    [Theory]
    [InlineData(13, 32, 15, 0)]
    [InlineData(14, 59, 16, 0)]
    [InlineData(9, 0, 11, 0)]
    [InlineData(23, 15, 1, 0)]
    public void APauseEndsAtTheTopOfTheHourAfterNext(int hour, int minute, int expectedHour, int expectedMinute)
    {
        var end = CapturePause.SuggestedEnd(At(hour, minute));
        Assert.Equal(expectedHour, end.Hour);
        Assert.Equal(expectedMinute, end.Minute);
        Assert.Equal(0, end.Second);
    }

    [Fact]
    public void TheMenuSaysTheEndAsAClockTime()
    {
        Assert.Equal("15:00", CapturePause.ClockText(At(15, 0)));
    }
}
