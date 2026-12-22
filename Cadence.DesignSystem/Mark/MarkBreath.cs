using Cadence.DesignSystem.Motion;

namespace Cadence.DesignSystem.Mark;

/// <summary>
/// The mark's attention breathe (the Mac's frame animation): the 1.6 second breath token played three times when a state
/// arrives that has something to say, then it holds still. Only the part that carries the attention moves - the notch, the
/// half or the centre - which is the model's business, not this clock's.
/// </summary>
public static class MarkBreath
{
    /// <summary>How many breaths the animation makes, from the same token the Mac reads.</summary>
    public const int Cycles = CadenceMotion.Breaths;

    /// <summary>One breath's length: the Mac's breath token, 1.6 seconds.</summary>
    public static readonly TimeSpan Cycle = TimeSpan.FromSeconds(MotionToken.Breath.DurationSeconds);

    /// <summary>
    /// How long it runs for: three breaths, 4.8 seconds. After this the mark is still, so a tray icon is not animating all
    /// day and the animation confirms the change rather than decorating it.
    /// </summary>
    public static readonly TimeSpan Duration = Cycle * Cycles;

    /// <summary>
    /// How far through a breath the animation is at this elapsed time, or null once it has finished. Null is the signal to
    /// stop asking: a still mark is the end state, not a failure to animate.
    /// </summary>
    public static double? Phase(TimeSpan elapsed) => Phase(elapsed, reduceMotion: false);

    /// <summary>
    /// The same phase, with the Mac's Reduce Motion rule: the animation is dropped and the end state is drawn at once.
    /// </summary>
    public static double? Phase(TimeSpan elapsed, bool reduceMotion)
    {
        if (reduceMotion) return null;
        if (elapsed < TimeSpan.Zero) return 0;
        if (elapsed >= Duration) return null;
        var within = elapsed.TotalMilliseconds % Cycle.TotalMilliseconds;
        return within / Cycle.TotalMilliseconds;
    }
}
