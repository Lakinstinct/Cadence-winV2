using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Tempo;

namespace Cadence.Capture;

/// <summary>
/// Renders Tempo's poses and measures each one against the Mac's own reference image.
///
/// This is the measurement the port rests on. It renders at the reference's own geometry - a 96-point drawing with a
/// 24-point margin, which is a 144 by 168 frame at 1x - on the canvas colour the reference was drawn on, and then counts
/// the pixels that differ by more than the Mac's own snapshot tolerance. A pose is either identical within that tolerance
/// or it is not, and either way the difference is reported rather than a bare pass.
/// </summary>
public static class TempoComparison
{
    /// <summary>The Mac's snapshot rule: at most this share of pixels may differ by more than eight of 255.</summary>
    public const double AllowedShare = 0.005;
    public const int AllowedChannelDifference = 8;

    /// <summary>The two grounds the references were rendered on: the canvas colour in each theme.</summary>
    public static readonly IReadOnlyList<(string Theme, Rgba Background)> Backgrounds =
    [
        ("light", CadenceColor.Canvas.Light),
        ("dark", CadenceColor.Canvas.Dark),
    ];

    /// <summary>
    /// The poses whose props or badges carry letters. A glyph needs the same font the Mac rendered with, so these are
    /// named as not comparable rather than measured against something this side cannot draw.
    /// </summary>
    public static readonly IReadOnlyList<(TempoPose.PoseName Pose, string Carries)> TextPoses =
    [
        (TempoPose.PoseName.Learn, "the question mark on the badge"),
        (TempoPose.PoseName.Sleep, "the two z's on the badge"),
        (TempoPose.PoseName.Worried, "the exclamation mark on the badge"),
        (TempoPose.PoseName.Lookback, "the date on the page in its hand"),
        (TempoPose.PoseName.Carry, "the word on the box it carries"),
    ];

    /// <summary>One pose's result against one reference.</summary>
    public sealed record Result(
        string Pose, string Theme, int Scale, bool Comparable, string? NotComparableBecause,
        double DifferingShare, int WorstChannelDifference, int Width, int Height)
    {
        public bool Matches => Comparable && DifferingShare <= AllowedShare;

        /// <summary>One line for the report: never a bare pass or fail.</summary>
        public string Line()
        {
            if (!Comparable) return $"{Pose} {Theme}@{Scale}x: not compared - {NotComparableBecause}";
            var verdict = Matches ? "matches" : "differs";
            return $"{Pose} {Theme}@{Scale}x: {verdict} - {DifferingShare:P2} of pixels differ by more than "
                 + $"{AllowedChannelDifference} of 255 (worst channel {WorstChannelDifference}), {Width}x{Height}";
        }
    }

    /// <summary>Draws one pose on one ground at one scale, as the reference frame.</summary>
    public static PathCanvas Render(TempoSpec spec, Rgba background, int scale = 1)
    {
        ArgumentNullException.ThrowIfNull(spec);
        // 96 points wide with 24 points of margin all round: 144 by 168 at 1x, and the reference's own frame.
        var canvas = new PathCanvas(144 * scale, 168 * scale, background);
        TempoRenderer.Draw(canvas, spec);
        return canvas;
    }

    /// <summary>Measures one pose against the reference bytes for its theme and scale.</summary>
    public static Result Compare(
        TempoPose.PoseName pose, string theme, int scale, Rgba background, byte[] referencePng)
    {
        ArgumentNullException.ThrowIfNull(referencePng);

        var notComparable = TextPoses.FirstOrDefault(p => p.Pose == pose).Carries;
        if (notComparable is not null)
        {
            return new Result(pose.ToString(), theme, scale, false, notComparable, 0, 0, 0, 0);
        }

        var reference = PngReader.Read(referencePng);
        var canvas = Render(TempoSpec.ForPose(pose), background, scale);
        var drawn = canvas.ToBgra();

        var differing = 0;
        var worst = 0;
        for (var y = 0; y < reference.Height; y++)
        {
            for (var x = 0; x < reference.Width; x++)
            {
                var (r, g, b, _) = reference.At(x, y);
                var at = ((y * reference.Width) + x) * 4;
                // The canvas is premultiplied BGRA over an opaque ground, so its channels are the colour itself.
                var (dr, dg, db) = (Math.Abs(drawn[at + 2] - r), Math.Abs(drawn[at + 1] - g), Math.Abs(drawn[at] - b));
                var channel = Math.Max(dr, Math.Max(dg, db));
                if (channel > AllowedChannelDifference) differing++;
                worst = Math.Max(worst, channel);
            }
        }

        var total = reference.Width * reference.Height;
        return new Result(
            pose.ToString(), theme, scale, true, null, total == 0 ? 1 : differing / (double)total, worst,
            reference.Width, reference.Height);
    }
}
