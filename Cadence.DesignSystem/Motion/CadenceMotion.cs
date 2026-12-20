namespace Cadence.DesignSystem.Motion;

/// <summary>How a motion is drawn between two values.</summary>
public enum Curve { Ease, Spring }

/// <summary>
/// One motion token (docs/SPEC.md 4.1 and 5.7). Motion confirms and then stops; Reduce Motion removes every animation
/// and keeps the end states.
/// </summary>
public sealed record MotionToken(string Name, string UsedFor, double DurationSeconds, Curve Curve)
{
    public static readonly MotionToken Press = new("press", "Press and hover", 0.12, Curve.Ease);
    public static readonly MotionToken Open = new("open", "Panel and sheet open", 0.18, Curve.Ease);
    public static readonly MotionToken World = new("world", "Colour world change, menu-bar crossfade", 0.45, Curve.Ease);
    public static readonly MotionToken Tick = new("tick", "Task tick", 0.22, Curve.Spring);
    public static readonly MotionToken Entry = new("entry", "New entry appears", 0.42, Curve.Spring);
    public static readonly MotionToken Sweep = new("sweep", "Sealing sweep", 1.40, Curve.Ease);
    public static readonly MotionToken RecapTile = new("recap tile", "Recap tiles, staggered", 0.36, Curve.Spring);
    public static readonly MotionToken MarkRise = new("mark rise", "Menu-bar water after a tick", 0.30, Curve.Ease);
    public static readonly MotionToken MarkSeal = new("mark seal", "Menu-bar water closing into a disc", 0.60, Curve.Ease);
    public static readonly MotionToken Breath = new("breath", "Menu-bar attention, then held", 1.60, Curve.Ease);
    public static readonly MotionToken Bubbles = new("bubbles", "Tempo bubbles, on lively days only", 1.60, Curve.Ease);

    public static readonly IReadOnlyList<MotionToken> All =
        [Press, Open, World, Tick, Entry, Sweep, RecapTile, MarkRise, MarkSeal, Breath, Bubbles];
}

/// <summary>The curves, and the two frame-by-frame helpers the Mac uses, ported so frame n is the Mac's frame n.</summary>
public static class CadenceMotion
{
    /// <summary>cubic-bezier(0.22, 0.61, 0.36, 1).</summary>
    public static readonly (double X1, double Y1, double X2, double Y2) Ease = (0.22, 0.61, 0.36, 1);

    public const double SpringResponse = 0.35;
    public const double SpringDamping = 0.8;

    /// <summary>Attention breathes this many times at onset, then holds. It never loops.</summary>
    public const int Breaths = 3;

    /// <summary>Tempo plays its one gesture for this many beats, then holds.</summary>
    public const int TempoBeats = 8;

    /// <summary>Ease progress at t in 0 to 1: solve the bezier's x by bisection, then read its y.</summary>
    public static double EaseProgress(double t)
    {
        if (t <= 0) return 0;
        if (t >= 1) return 1;
        static double Axis(double u, double a, double b) =>
            3 * (1 - u) * (1 - u) * u * a + 3 * (1 - u) * u * u * b + u * u * u;
        double low = 0, high = 1;
        for (var i = 0; i < 24; i++)
        {
            var middle = (low + high) / 2;
            if (Axis(middle, Ease.X1, Ease.X2) < t) low = middle;
            else high = middle;
        }
        return Axis((low + high) / 2, Ease.Y1, Ease.Y2);
    }

    /// <summary>Spring progress at an elapsed time. It passes 1 once and settles on it.</summary>
    public static double SpringProgress(double elapsedSeconds)
    {
        var natural = 2 * Math.PI / SpringResponse;
        var damped = natural * Math.Sqrt(1 - SpringDamping * SpringDamping);
        var decay = Math.Exp(-SpringDamping * natural * elapsedSeconds);
        return 1 - decay * (Math.Cos(damped * elapsedSeconds) + SpringDamping * natural / damped * Math.Sin(damped * elapsedSeconds));
    }

    /// <summary>The value to draw at <paramref name="elapsedSeconds"/>, or the end state under Reduce Motion.</summary>
    public static double Progress(MotionToken token, double elapsedSeconds, bool reduceMotion)
    {
        if (reduceMotion) return 1;
        var t = Math.Clamp(elapsedSeconds / token.DurationSeconds, 0, 1);
        return token.Curve == Curve.Ease ? EaseProgress(t) : SpringProgress(elapsedSeconds);
    }
}
