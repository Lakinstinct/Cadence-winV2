using Cadence.DesignSystem.Motion;

namespace Cadence.DesignSystem.Tempo;

/// <summary>
/// The prototype's keyframes, evaluated at a moment. Every move runs eight two-beat cycles and comes home to rest.
///
/// A gesture is not a timeline of pictures: it is the held drawing moved by a transform computed from an elapsed time,
/// and with no elapsed time every move is at rest. That is why the Mac's reference images are all held poses - its
/// snapshot passes no elapsed time - and it is why Reduce Motion is the same code path rather than a second drawing.
///
/// This is a port of the Mac's <c>TempoMotion</c>, curve for curve and number for number. What it cannot claim is that
/// the timing matches the Mac's: no Mac ever rendered a gesture for us to compare against, so the arithmetic is checked
/// against the Swift source and the result is checked for being a coherent gesture, and nothing more.
/// </summary>
public sealed class TempoMotion
{
    public TempoMotion(double beat, double? elapsed)
    {
        Beat = beat;
        Elapsed = elapsed;
    }

    /// <summary>Seconds per beat, the same unit as <c>TempoSpec.Beat</c>.</summary>
    public double Beat { get; }

    /// <summary>Nil when held: every move is at rest.</summary>
    public double? Elapsed { get; }

    /// <summary>One cycle is two beats.</summary>
    public double Cycle => Beat * 2;

    /// <summary>Progress through the current cycle, or nil once the eight cycles have run or when held.</summary>
    public double? Phase(double offset = 0)
    {
        if (Elapsed is not { } elapsed || Cycle <= 0) return null;
        var t = elapsed + offset;
        if (t < 0 || t >= Cycle * CadenceMotion.TempoBeats) return null;
        return (t / Cycle) % 1.0;
    }

    /// <summary><c>tbeat</c>: out to the amplitude, back, out to minus it, back, on sine curves.</summary>
    public double Swing(double amplitude)
    {
        if (Phase() is not { } p) return 0;
        return Keyframes.Value(p, [(0, 0), (0.25, amplitude), (0.5, 0), (0.75, -amplitude), (1, 0)],
            [CubicCurve.SineOut, CubicCurve.SineIn, CubicCurve.SineOut, CubicCurve.SineIn]);
    }

    /// <summary><c>tstep</c>: each foot lifts in turn, the second half a cycle ahead.</summary>
    public double Step(int foot)
    {
        if (Phase(Beat * foot) is not { } p) return 0;
        return Keyframes.Value(p, [(0, 0), (0.25, -CadenceTempoTokens.Motion.Step), (0.5, 0), (1, 0)],
            [CubicCurve.EaseInOut]);
    }

    /// <summary><c>tbreathe</c>: the glass swells a little and settles.</summary>
    public (double Width, double Height) Breathe()
    {
        if (Phase() is not { } p) return (1, 1);
        var x = Keyframes.Value(p, [(0, 1), (0.5, CadenceTempoTokens.Motion.BreatheWidth), (1, 1)], [CubicCurve.EaseInOut]);
        var y = Keyframes.Value(p, [(0, 1), (0.5, CadenceTempoTokens.Motion.BreatheHeight), (1, 1)], [CubicCurve.EaseInOut]);
        return (x, y);
    }

    /// <summary><c>trock</c>: a sway either side.</summary>
    public double Rock()
    {
        if (Phase() is not { } p) return 0;
        var a = CadenceTempoTokens.Motion.Rock;
        return Keyframes.Value(p, [(0, 0), (0.25, a), (0.75, -a), (1, 0)], [CubicCurve.EaseInOut]);
    }

    /// <summary><c>thop</c>: up and down, then a pause.</summary>
    public double Hop()
    {
        if (Phase() is not { } p) return 0;
        return Keyframes.Value(p, [(0, 0), (0.3, -CadenceTempoTokens.Motion.Hop), (0.6, 0), (1, 0)],
            [CubicCurve.EaseInOut]);
    }

    /// <summary>
    /// <c>tbub</c>: a bubble's rise from 0 to 1 of its travel and its opacity, or nil while it waits or once it has
    /// risen six times.
    /// </summary>
    public static (double Rise, double Opacity)? Bubble(double elapsed)
    {
        // Seconds, like every other time here: the token is in milliseconds and the Mac's own is a TimeInterval.
        var rise = CadenceTempoTokens.Motion.BubbleRiseMilliseconds / 1000.0;
        if (elapsed < 0 || elapsed >= rise * CadenceTempoTokens.Motion.BubbleRises) return null;
        var p = (elapsed / rise) % 1.0;
        return (CubicCurve.EaseIn.Ease(p),
            Keyframes.Value(p, [(0, 0), (0.2, CadenceTempoTokens.Motion.BubbleOpacity), (1, 0)], [CubicCurve.EaseIn]));
    }
}

/// <summary>CSS keyframes: each segment eases on its own timing curve.</summary>
public static class Keyframes
{
    public static double Value(double p, IReadOnlyList<(double At, double Value)> frames, IReadOnlyList<CubicCurve> curves)
    {
        for (var i = 1; i < frames.Count; i++)
        {
            if (p > frames[i].At) continue;
            var (a, b) = (frames[i - 1], frames[i]);
            var curve = curves[Math.Min(i - 1, curves.Count - 1)];
            var local = b.At > a.At ? (p - a.At) / (b.At - a.At) : 1;
            return a.Value + ((b.Value - a.Value) * curve.Ease(local));
        }
        return frames.Count == 0 ? 0 : frames[^1].Value;
    }
}

/// <summary>A CSS cubic-bezier timing curve, solved the way the Mac solves it: bisection, twenty-four steps.</summary>
public readonly record struct CubicCurve(double X1, double Y1, double X2, double Y2)
{
    public static readonly CubicCurve EaseInOut = new(0.42, 0, 0.58, 1);
    public static readonly CubicCurve EaseIn = new(0.42, 0, 1, 1);
    public static readonly CubicCurve SineOut = new(0.61, 1, 0.88, 1);
    public static readonly CubicCurve SineIn = new(0.12, 0, 0.39, 0);

    public double Ease(double t)
    {
        if (t <= 0) return 0;
        if (t >= 1) return 1;
        static double Axis(double u, double a, double b) =>
            (3 * (1 - u) * (1 - u) * u * a) + (3 * (1 - u) * u * u * b) + (u * u * u);
        var (low, high) = (0.0, 1.0);
        for (var i = 0; i < 24; i++)
        {
            var middle = (low + high) / 2;
            if (Axis(middle, X1, X2) < t) low = middle;
            else high = middle;
        }
        return Axis((low + high) / 2, Y1, Y2);
    }
}
