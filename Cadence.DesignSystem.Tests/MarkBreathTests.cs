using Cadence.DesignSystem.Mark;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The attention breathe: the Mac's 1.6 second breath, three times, then still.</summary>
public sealed class MarkBreathTests
{
    [Fact]
    public void TheBreathIsTheMacTokenPlayedThreeTimes()
    {
        Assert.Equal(3, MarkBreath.Cycles);
        Assert.Equal(1.6, MarkBreath.Cycle.TotalSeconds, 6);
        Assert.Equal(4.8, MarkBreath.Duration.TotalSeconds, 6);
    }

    [Fact]
    public void ThePhaseStartsAtNothingRisesAndComesBack()
    {
        Assert.Equal(0, MarkBreath.Phase(TimeSpan.Zero));
        Assert.Equal(0.5, MarkBreath.Phase(MarkBreath.Cycle / 2)!.Value, 6);
        // The second cycle starts again from the beginning rather than continuing.
        Assert.Equal(0, MarkBreath.Phase(MarkBreath.Cycle)!.Value, 6);
        Assert.Equal(0.25, MarkBreath.Phase(MarkBreath.Cycle * 2 + MarkBreath.Cycle / 4)!.Value, 6);
    }

    [Fact]
    public void AfterTheDurationTheMarkIsStillAndTheAnswerIsNull()
    {
        Assert.Null(MarkBreath.Phase(MarkBreath.Duration));
        Assert.Null(MarkBreath.Phase(MarkBreath.Duration + TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void ReduceMotionDropsTheAnimationAndDrawsTheEndStateAtOnce()
    {
        Assert.Null(MarkBreath.Phase(TimeSpan.Zero, reduceMotion: true));
        Assert.Null(MarkBreath.Phase(MarkBreath.Cycle / 4, reduceMotion: true));
    }
}
