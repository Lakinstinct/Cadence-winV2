using Cadence.Contracts;
using Cadence.DesignSystem.Motion;

namespace Cadence.DesignSystem.Tempo;

/// <summary>
/// The day's own numbers, as Tempo reads them (the Mac's <c>DayStory.Input</c>, reduced to the fields the figure uses).
/// </summary>
public sealed record TempoDay(
    int Items,
    int? UsualByNowLow,
    int? UsualByNowHigh,
    int Planned,
    int Resolved,
    DateTimeOffset? SealedAt,
    (int Done, int Total)? Importing = null)
{
    /// <summary>Usual by now as a range, or null when the ledger has no range to give, which reads as in rhythm.</summary>
    public (int Low, int High)? UsualByNow =>
        UsualByNowLow is { } low && UsualByNowHigh is { } high ? (low, high) : null;
}

/// <summary>
/// Tempo composed from the day, never looked up (the Mac's <c>Tempo/TempoSpec.swift</c>, docs/SPEC.md section 5.3). A state
/// picks a pose, then the day's own numbers adapt it: the water is plan progress, the walking poses keep the pace of the
/// count against usual by now, and the time of day changes what Tempo does.
/// </summary>
public sealed record TempoSpec
{
    public TempoPose.PoseName Name { get; init; }
    /// <summary>The water, 0 to 1.</summary>
    public double Level { get; init; }
    /// <summary>Milliseconds per beat.</summary>
    public int Period { get; init; }
    public TempoPose.WaterSurface Surface { get; init; }
    /// <summary>Bubbles rising through the water on a lively day, 0 to 3.</summary>
    public int Bubbles { get; init; }

    public TempoPose Pose => TempoPose.Named(Name);

    /// <summary>A pose by name, for recaps, first run and other moments. The level defaults to the pose's own.</summary>
    public static TempoSpec ForPose(TempoPose.PoseName name, double? level = null)
    {
        var pose = TempoPose.Named(name);
        return new TempoSpec
        {
            Name = name,
            Level = Math.Clamp(level ?? pose.Level, 0, 1),
            Period = pose.Period ?? CadenceTempoTokens.Motion.DefaultPeriod,
            Surface = pose.Surface ?? TempoPose.WaterSurface.Wave,
            Bubbles = pose.Surface == TempoPose.WaterSurface.Choppy ? 2 : 0,
        };
    }

    /// <summary>The count against usual by now, which sets the walking poses' pace.</summary>
    public sealed record Pace(int Items, int? UsualLow, int? UsualHigh)
    {
        public Pace(TempoDay day) : this(day.Items, day.UsualByNowLow, day.UsualByNowHigh) { }

        /// <summary>Items above the bracket's high, when positive.</summary>
        public int Over => UsualHigh is { } high ? Math.Max(0, Items - high) : 0;

        /// <summary>Items below the bracket's low, when positive.</summary>
        public int Under => UsualLow is { } low ? Math.Max(0, low - Items) : 0;
    }

    /// <summary>The poses whose beat follows the count.</summary>
    private static readonly HashSet<TempoPose.PoseName> Walkers =
        [TempoPose.PoseName.Walk, TempoPose.PoseName.Brisk, TempoPose.PoseName.Mug, TempoPose.PoseName.Lantern];

    /// <summary>Tempo for this day. <paramref name="hour"/> is the local hour, 0 to 23.</summary>
    public static TempoSpec Compose(DayState state, TempoDay day, int hour, Pace? pace = null)
    {
        ArgumentNullException.ThrowIfNull(day);

        var name = TempoPose.ForDayState(state);
        if (state == DayState.Morning && hour >= CadenceTempoTokens.PonderHour) name = TempoPose.PoseName.Ponder;
        if (state == DayState.FewerThanUsual && hour >= CadenceTempoTokens.LanternHour) name = TempoPose.PoseName.Lantern;
        if (day.Planned > 0 && day.Resolved >= day.Planned && day.SealedAt is null && !KeepsItsPose(state))
        {
            name = TempoPose.PoseName.Tada;
        }

        var pose = TempoPose.Named(name);
        var spec = ForPose(name);

        if (day.SealedAt is not null)
        {
            spec = spec with { Level = 1 };
        }
        else if (day.Planned > 0)
        {
            spec = spec with { Level = Math.Min(1, Math.Max(0, day.Resolved) / (double)day.Planned) };
        }
        else if (state == DayState.FirstSync && day.Importing is { } importing)
        {
            spec = spec with { Level = importing.Total > 0 ? Math.Min(1, Math.Max(0, importing.Done / (double)importing.Total)) : 0 };
        }
        else
        {
            spec = spec with { Level = pose.Level };
        }

        if (Walkers.Contains(name))
        {
            // Pace follows the count against your usual range: never a reward, only a tempo.
            var chosen = pace ?? new Pace(day);
            var (over, under) = (chosen.Over, chosen.Under);
            var p = (BriskBase: CadenceTempoTokens.Pace.BriskBase, BriskStep: CadenceTempoTokens.Pace.BriskStep,
                     BriskFloor: CadenceTempoTokens.Pace.BriskFloor, SlowBase: CadenceTempoTokens.Pace.SlowBase,
                     SlowStep: CadenceTempoTokens.Pace.SlowStep, SlowCeiling: CadenceTempoTokens.Pace.SlowCeiling,
                     RhythmBase: CadenceTempoTokens.Pace.RhythmBase, RhythmNoon: CadenceTempoTokens.Pace.RhythmNoon,
                     RhythmStep: CadenceTempoTokens.Pace.RhythmStep, BubbleCap: CadenceTempoTokens.Pace.BubbleCap);

            var period = over > 0
                ? Math.Max(p.BriskFloor, p.BriskBase - (over * p.BriskStep))
                : under > 0
                    ? Math.Min(p.SlowCeiling, p.SlowBase + (under * p.SlowStep))
                    : p.RhythmBase + ((hour - p.RhythmNoon) * p.RhythmStep);

            spec = spec with
            {
                Period = period,
                Surface = over > 0 ? TempoPose.WaterSurface.Choppy : under > 0 ? TempoPose.WaterSurface.Calm : TempoPose.WaterSurface.Wave,
                Bubbles = over > 0 ? Math.Min(p.BubbleCap, over) : 0,
            };
            if (name == TempoPose.PoseName.Walk && over > 0) spec = spec with { Name = TempoPose.PoseName.Brisk };
            if (name == TempoPose.PoseName.Brisk && over <= 0) spec = spec with { Name = TempoPose.PoseName.Walk };
        }

        return spec;
    }

    /// <summary>Days off, errors and days already settled or sealed keep their own pose when the plan is all resolved.</summary>
    private static bool KeepsItsPose(DayState state) => state is
        DayState.Leave or DayState.Sick or DayState.Holiday or DayState.Weekend or DayState.StoreProblem
        or DayState.PlanSettled or DayState.Sealed or DayState.EditedAfterWrapUp;

    // ---- Motion ----------------------------------------------------------------------------------------------------

    /// <summary>Whether the pose has a gesture to play.</summary>
    public bool Moves => Pose.Go is not null;

    /// <summary>Seconds per beat.</summary>
    public double Beat => Period / 1000.0;

    /// <summary>The gesture's length: 8 swings of two beats each, as the prototype's 8 iterations of a two-beat cycle.</summary>
    public double GestureDuration => Moves ? Beat * 2 * CadenceMotion.TempoBeats : 0;

    /// <summary>Whether bubbles rise while the gesture plays: a lively day, and enough water to rise through.</summary>
    public bool ShowsBubbles => Moves && Bubbles > 0 && Level > CadenceTempoTokens.Motion.BubbleLevel;

    /// <summary>
    /// How long anything moves after the view appears or the spec changes, once the renderer has said when each bubble
    /// starts. After this Tempo holds still.
    /// </summary>
    public double PlayDuration(IReadOnlyList<double> bubbleDelays)
    {
        ArgumentNullException.ThrowIfNull(bubbleDelays);
        if (!Moves) return 0;
        // Read the type at each use: Motion is a static class, so it cannot be held in a variable.
        var lastBubble = ShowsBubbles && bubbleDelays.Count > 0 ? bubbleDelays.Take(Bubbles).Max() : 0;
        var rising = ShowsBubbles
            ? lastBubble + ((CadenceTempoTokens.Motion.BubbleRiseMilliseconds / 1000) * CadenceTempoTokens.Motion.BubbleRises)
            : 0;
        return Math.Max(GestureDuration, rising);
    }
}
