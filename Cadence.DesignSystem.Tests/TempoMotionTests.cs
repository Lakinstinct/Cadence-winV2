using Xunit;
using Cadence.DesignSystem.Motion;
using Cadence.DesignSystem.Tempo;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The gesture's arithmetic, pinned against the Mac's own numbers. Every expected value here was worked out from the
/// Swift source by hand - the curves solved independently in Python - rather than by running the code under test, so a
/// change to a control point, a period or a curve fails here instead of quietly moving the motion.
///
/// What this cannot show: that the timing matches the Mac's. No Mac rendered a gesture for us to compare against. This
/// checks the arithmetic against the formula; the filmstrip checks the result is a coherent gesture; neither is a
/// comparison with the original.
/// </summary>
public sealed class TempoMotionTests
{
    // Seconds, as TempoSpec.Beat is: a 1600 ms period is a beat of 1.6.
    private const double Beat = 1.6;

    [Fact]
    public void TheCurvesAreThePrototypesOwn()
    {
        Assert.Equal((0.42, 0, 0.58, 1), (CubicCurve.EaseInOut.X1, CubicCurve.EaseInOut.Y1, CubicCurve.EaseInOut.X2, CubicCurve.EaseInOut.Y2));
        Assert.Equal((0.42, 0, 1, 1), (CubicCurve.EaseIn.X1, CubicCurve.EaseIn.Y1, CubicCurve.EaseIn.X2, CubicCurve.EaseIn.Y2));
        Assert.Equal((0.61, 1, 0.88, 1), (CubicCurve.SineOut.X1, CubicCurve.SineOut.Y1, CubicCurve.SineOut.X2, CubicCurve.SineOut.Y2));
        Assert.Equal((0.12, 0, 0.39, 0), (CubicCurve.SineIn.X1, CubicCurve.SineIn.Y1, CubicCurve.SineIn.X2, CubicCurve.SineIn.Y2));
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.25, 0.093464668)]
    [InlineData(0.5, 0.315356794)]
    [InlineData(0.75, 0.621861835)]
    [InlineData(1.0, 1.0)]
    public void EaseInIsTheNumberTheFormulaGives(double t, double expected) =>
        Assert.Equal(expected, CubicCurve.EaseIn.Ease(t), 8);

    [Theory]
    [InlineData(0.25, 0.129161912)]
    [InlineData(0.5, 0.499999955)]
    [InlineData(0.75, 0.870838088)]
    public void EaseInOutIsTheNumberTheFormulaGives(double t, double expected) =>
        Assert.Equal(expected, CubicCurve.EaseInOut.Ease(t), 8);

    [Fact]
    public void AKeyframeRunEasesEachSegmentOnItsOwnCurve() =>
        // Rock between 0 at phase 0 and +4 at phase 0.25, halfway along, is half of the ease-in-out of 4.
        Assert.Equal(1.999999821, Keyframes.Value(0.125, [(0, 0), (0.25, 4), (0.75, -4), (1, 0)], [CubicCurve.EaseInOut]), 6);

    [Fact]
    public void HeldMeansAtRestNotUndrawn()
    {
        var held = new TempoMotion(Beat, null);
        Assert.Null(held.Phase());
        Assert.Equal(0, held.Rock());
        Assert.Equal(0, held.Hop());
        Assert.Equal(0, held.Swing(9));
        Assert.Equal((1.0, 1.0), held.Breathe());
    }

    [Fact]
    public void TheGestureRunsEightTwoBeatCyclesAndThenStops()
    {
        var motion = new TempoMotion(Beat, 0);
        Assert.Equal(Beat * 2, motion.Cycle);
        Assert.Equal(0, motion.Phase());
        Assert.Equal(0.5, new TempoMotion(Beat, Beat).Phase());
        Assert.NotNull(new TempoMotion(Beat, (Beat * 2 * CadenceMotion.TempoBeats) - 1).Phase());
        Assert.Null(new TempoMotion(Beat, Beat * 2 * CadenceMotion.TempoBeats).Phase());
        Assert.Equal(0, new TempoMotion(Beat, Beat * 2 * CadenceMotion.TempoBeats).Rock());
    }

    [Fact]
    public void EveryMoveIsAtItsKeyframeWhereTheKeyframeSays()
    {
        Assert.Equal(4, new TempoMotion(Beat, Beat * 0.5).Rock(), 6);          // a quarter through the cycle
        Assert.Equal(-4, new TempoMotion(Beat, Beat * 1.5).Rock(), 6);         // three quarters
        Assert.Equal(0, new TempoMotion(Beat, 0).Rock(), 6);
        Assert.Equal(-7, new TempoMotion(Beat, Beat * 0.6).Hop(), 6);          // 0.3 through the cycle
        var breathe = new TempoMotion(Beat, Beat).Breathe();                   // half way
        Assert.Equal(1.025, breathe.Width, 6);
        Assert.Equal(0.975, breathe.Height, 6);
        Assert.Equal(9, new TempoMotion(Beat, Beat * 0.5).Swing(9), 6);
        Assert.Equal(-9, new TempoMotion(Beat, Beat * 1.5).Swing(9), 6);
    }

    [Fact]
    public void TheSecondFootStepsHalfACycleBehindTheFirst()
    {
        var motion = new TempoMotion(Beat, Beat * 0.5);       // the first foot's quarter
        Assert.Equal(-3, motion.Step(0), 6);
        Assert.Equal(0, motion.Step(1), 6);                    // the second foot has not started
    }

    [Fact]
    public void ABubbleRisesSixTimesAndThenIsGone()
    {
        Assert.Null(TempoMotion.Bubble(-1));
        var first = TempoMotion.Bubble(0);
        Assert.NotNull(first);
        Assert.Equal(0, first!.Value.Rise, 6);
        var quarter = TempoMotion.Bubble(CadenceTempoTokens.Motion.BubbleRiseMilliseconds / 1000.0 * 0.5);
        Assert.Equal(0.315356794, quarter!.Value.Rise, 6);
        Assert.Null(TempoMotion.Bubble(CadenceTempoTokens.Motion.BubbleRiseMilliseconds / 1000.0 * CadenceTempoTokens.Motion.BubbleRises));
    }
}
