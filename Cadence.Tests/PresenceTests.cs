using Cadence.Presence;
using Xunit;

namespace Cadence.Tests;

public class PresenceTests
{
    [Theory]
    [InlineData(0, false, true)]
    [InlineData(4, false, true)]
    [InlineData(5, false, false)]
    [InlineData(600, false, false)]
    [InlineData(0, true, false)]
    public void ActivityFollowsTheMacsFiveSecondRule(int idle, bool locked, bool expected)
    {
        Assert.Equal(expected, IdleClock.IsActive(idle, locked));
    }

    [Fact]
    public void ASpanStartsWhenTheInputStartedNotWhenItWasNoticed()
    {
        var at = DateTimeOffset.Parse("2026-12-19T09:41:07+05:30");
        Assert.Equal(DateTimeOffset.Parse("2026-12-19T09:41:04+05:30"), IdleClock.ActivityStart(at, 3));
        Assert.Equal(at, IdleClock.ActivityStart(at, 0));
        Assert.Equal(at, IdleClock.ActivityStart(at, -5));
    }

    [Fact]
    public void TheThresholdsAreTheMacs()
    {
        Assert.Equal(5, IdleClock.ActiveThresholdSeconds);
        Assert.Equal(300, IdleClock.CloseAfterIdleSeconds);
    }
}
