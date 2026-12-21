using Cadence.Contracts;
using Cadence.DesignSystem.Tempo;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Pins how a day becomes a figure: the pose a state picks, the time of day that changes it, the water that is plan
/// progress, and the pace rules, including their floors. These are the numbers the prototype adapts, so a drift here is a
/// day that walks at the wrong speed rather than a colour that is wrong.
/// </summary>
public class TempoSpecTests
{
    private static TempoDay Day(
        int items = 3, int? low = 2, int? high = 4, int planned = 0, int resolved = 0,
        DateTimeOffset? sealedAt = null, (int, int)? importing = null) =>
        new(items, low, high, planned, resolved, sealedAt, importing);

    [Fact]
    public void AStatePicksItsPose()
    {
        Assert.Equal(TempoPose.PoseName.Clipboard, TempoSpec.Compose(DayState.Planned, Day(), 10).Name);
        Assert.Equal(TempoPose.PoseName.Walk, TempoSpec.Compose(DayState.InRhythm, Day(), 10).Name);
        Assert.Equal(TempoPose.PoseName.Sleep, TempoSpec.Compose(DayState.Sealed, Day(sealedAt: DateTimeOffset.UtcNow), 22).Name);
    }

    [Fact]
    public void TheHourChangesWhatTempoDoes()
    {
        // The morning stretch gives way to pondering at eleven, and a quiet day carries a lantern from six.
        Assert.Equal(TempoPose.PoseName.Stretch, TempoSpec.Compose(DayState.Morning, Day(), 9).Name);
        Assert.Equal(TempoPose.PoseName.Ponder, TempoSpec.Compose(DayState.Morning, Day(), 11).Name);
        Assert.Equal(TempoPose.PoseName.Mug, TempoSpec.Compose(DayState.FewerThanUsual, Day(), 12).Name);
        Assert.Equal(TempoPose.PoseName.Lantern, TempoSpec.Compose(DayState.FewerThanUsual, Day(), 18).Name);
    }

    [Fact]
    public void AResolvedPlanCelebratesUnlessTheDayKeepsItsPose()
    {
        var done = Day(planned: 4, resolved: 4);
        Assert.Equal(TempoPose.PoseName.Tada, TempoSpec.Compose(DayState.Planned, done, 15).Name);
        // A weekend with the same plan stays a weekend.
        Assert.Equal(TempoPose.PoseName.Read, TempoSpec.Compose(DayState.Weekend, done, 15).Name);
    }

    [Fact]
    public void TheWaterIsPlanProgressAndASealedDayIsFull()
    {
        Assert.Equal(0.5, TempoSpec.Compose(DayState.Planned, Day(planned: 4, resolved: 2), 10).Level, 6);
        Assert.Equal(1, TempoSpec.Compose(DayState.Sealed, Day(planned: 4, resolved: 1, sealedAt: DateTimeOffset.UtcNow), 22).Level, 6);
        // The first sync's water is how much of the import has landed.
        Assert.Equal(0.25, TempoSpec.Compose(DayState.FirstSync, Day(importing: (1, 4)), 10).Level, 6);
    }

    [Fact]
    public void WalkingKeepsThePaceOfTheCount()
    {
        var brisk = TempoSpec.Compose(DayState.InRhythm, Day(items: 6, low: 2, high: 4), 12);
        Assert.Equal(TempoPose.PoseName.Brisk, brisk.Name);
        Assert.Equal(TempoPose.WaterSurface.Choppy, brisk.Surface);
        Assert.Equal(2, brisk.Bubbles); // one per item over, capped at three
        Assert.Equal(480 - (2 * 30), brisk.Period);

        var slow = TempoSpec.Compose(DayState.InRhythm, Day(items: 0, low: 2, high: 4), 12);
        Assert.Equal(TempoPose.WaterSurface.Calm, slow.Surface);
        Assert.Equal(1100 + (2 * 80), slow.Period);

        var rhythm = TempoSpec.Compose(DayState.InRhythm, Day(items: 3, low: 2, high: 4), 15);
        Assert.Equal(TempoPose.WaterSurface.Wave, rhythm.Surface);
        Assert.Equal(650 + (3 * 10), rhythm.Period);
    }

    [Fact]
    public void ThePaceNeverGoesPastItsFloorOrCeiling()
    {
        var veryBrisk = TempoSpec.Compose(DayState.InRhythm, Day(items: 40, low: 2, high: 4), 12);
        Assert.Equal(340, veryBrisk.Period);
        Assert.Equal(3, veryBrisk.Bubbles);
        var verySlow = TempoSpec.Compose(DayState.InRhythm, Day(items: 0, low: 30, high: 40), 12);
        Assert.Equal(1600, verySlow.Period);
    }

    [Fact]
    public void NoRangeReadsAsInRhythm()
    {
        var spec = TempoSpec.Compose(DayState.InRhythm, Day(items: 7, low: null, high: null), 12);
        Assert.Equal(TempoPose.PoseName.Walk, spec.Name);
        Assert.Equal(TempoPose.WaterSurface.Wave, spec.Surface);
        Assert.Equal(650, spec.Period);
    }

    [Fact]
    public void AGestureLastsEightSwingsOfTwoBeats()
    {
        var spec = TempoSpec.ForPose(TempoPose.PoseName.Hello);
        Assert.True(spec.Moves);
        Assert.Equal(0.520 * 2 * 8, spec.GestureDuration, 6);
        // A pose with no gesture does not move at all.
        Assert.False(TempoSpec.ForPose(TempoPose.PoseName.Worried).Moves);
        Assert.Equal(0, TempoSpec.ForPose(TempoPose.PoseName.Worried).GestureDuration, 6);
    }
}
