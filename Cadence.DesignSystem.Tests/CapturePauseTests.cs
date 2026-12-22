using Cadence.DesignSystem.Panel;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>A pause runs to the top of the hour after next, as the Mac's suggested end does.</summary>
public sealed class CapturePauseTests
{
    // The instant is built in the machine's own zone, because the menu shows a clock time in that zone. A fixed offset here
    // made the test depend on where it ran: on a runner in UTC, 15:00 at +05:30 is 09:30 on the clock and the assertion failed.
    private static DateTimeOffset At(int hour, int minute) =>
        new(2026, 12, 22, hour, minute, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 22, hour, minute, 0)));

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

    /// <summary>A zone of its own, so the rule is tested against a named zone rather than against wherever this runs.</summary>
    private static readonly TimeZoneInfo Zone =
        TimeZoneInfo.CreateCustomTimeZone("test+0530", TimeSpan.FromHours(5.5), "test", "test");

    [Fact]
    public void TheMenuSaysTheEndAsAClockTime()
    {
        // An instant built at 15:00 in the named zone reads 15:00 there, whatever the machine's own zone is.
        var end = new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.FromHours(5.5));
        Assert.Equal("15:00", CapturePause.ClockText(end, Zone));

        // The same instant is 09:30 UTC, so in a zone five and a half hours behind it reads 04:00. That is the conversion the
        // menu does, and it is what the runner's UTC clock caught.
        var behind = TimeZoneInfo.CreateCustomTimeZone("test-0530", TimeSpan.FromHours(-5.5), "behind", "behind");
        Assert.Equal("04:00", CapturePause.ClockText(end, behind));
    }
}
