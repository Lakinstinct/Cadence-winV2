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

    /// <summary>
    /// What the difference looks like, so a cause can be named instead of guessed at: where the differing pixels are, how
    /// many of them sit on an edge in the reference, and whether moving this side by a whole pixel would fit better.
    /// </summary>
    public sealed record Diagnosis(
        int Left, int Top, int Right, int Bottom, int Differing, int OnEdge,
        int ShiftX, int ShiftY, double ShareAtShift, double MeanChannel, long ChannelSum,
        IReadOnlyList<WorstPixel> Worst);

    /// <summary>
    /// One pixel, worst first: where it is, what the reference has there and what this side drew. A handful of these
    /// says more about a difference than any summary - ground where the reference has ink is a boundary in the wrong
    /// place, a paler version of the same colour is a coverage difference, and a different colour altogether is a
    /// drawing that disagrees.
    /// </summary>
    public sealed record WorstPixel(int X, int Y, int ReferenceR, int ReferenceG, int ReferenceB, int DrawnR, int DrawnG, int DrawnB, int Channel);

    /// <summary>One pose's result against one reference.</summary>
    public sealed record Result(
        string Pose, string Theme, int Scale, bool Comparable, string? NotComparableBecause,
        double DifferingShare, int WorstChannelDifference, int Width, int Height, Diagnosis? Detail = null,
        bool PaddingRowSkipped = false)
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

    /// <summary>Draws one pose on one ground at one scale, in the reference's own frame.</summary>
    public static PathCanvas Render(TempoSpec spec, Rgba background, int scale = 1, double? elapsed = null)
    {
        ArgumentNullException.ThrowIfNull(spec);
        // 96 points wide with 24 points of margin all round, and the padded box rounded up to whole pixels the way the
        // Mac's renderer leaves it: 144 by 168 at 1x, and 288 by 335 at 2x, because 119.04 points of drawing plus 48 of
        // margin is 334.08 pixels there. Rounding this side's frame the same way keeps the two comparable instead of
        // leaving one of them a row taller.
        var canvas = new PathCanvas(144 * scale, (int)Math.Ceiling(((CadenceTempoTokens.Size.HeightFor(96)) + 48) * scale), background);
        TempoRenderer.Draw(canvas, spec, elapsed);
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
        var (width, height) = (reference.Width, reference.Height);
        // The Mac's own snapshot leaves the last row black in all 196 images: its bitmap is a fraction of a point taller
        // than the drawing, and the row that rounds it up was never painted. That row is padding rather than a drawing,
        // so it is not compared - and it is named in the report rather than quietly dropped.
        var padding = LastRowIsPadding(reference);
        var rows = padding ? height - 1 : height;

        var differing = 0;
        var worst = 0;
        var onEdge = 0;
        var channelSum = 0L;
        var heaviest = new List<WorstPixel>();
        for (var y = 0; y < rows; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var channel = ChannelAt(drawn, width, x, y, reference, x, y);
                if (channel <= AllowedChannelDifference) continue;
                differing++;
                channelSum += channel;
                worst = Math.Max(worst, channel);
                if (OnAnEdge(reference, x, y)) onEdge++;
                if (heaviest.Count < 10 || channel > heaviest[^1].Channel) Keep(heaviest, Worst(drawn, width, x, y, reference, channel));
            }
        }

        var total = width * rows;
        var share = total == 0 ? 1 : differing / (double)total;
        var detail = total == 0
            ? null
            : Diagnose(drawn, width, rows, reference, differing, onEdge, share, channelSum, heaviest);
        return new Result(pose.ToString(), theme, scale, true, null, share, worst, width, rows, detail, padding);
    }

    /// <summary>
    /// Where the difference sits and what would fit better. A one-pixel shift that shrinks the difference is a frame
    /// offset; a difference that lies along edges is antialiasing; a difference spread over flat colour is neither.
    /// </summary>
    private static Diagnosis Diagnose(
        byte[] drawn, int width, int rows, PngReader.Image reference,
        int differing, int onEdge, double share, long channelSum, IReadOnlyList<WorstPixel> heaviest)
    {
        var (left, top, right, bottom) = (int.MaxValue, int.MaxValue, -1, -1);
        for (var y = 0; y < rows; y++)
        {
            for (var x = 0; x < width; x++)
            {
                if (ChannelAt(drawn, width, x, y, reference, x, y) <= AllowedChannelDifference) continue;
                if (x < left) left = x;
                if (x > right) right = x;
                if (y < top) top = y;
                if (y > bottom) bottom = y;
            }
        }

        var (bestX, bestY, bestShare) = (0, 0, share);
        for (var dy = -2; dy <= 2; dy++)
        {
            for (var dx = -2; dx <= 2; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                var moved = 0;
                var counted = 0;
                for (var y = Math.Max(0, -dy); y < Math.Min(rows, rows - dy); y++)
                {
                    for (var x = Math.Max(0, -dx); x < Math.Min(width, width - dx); x++)
                    {
                        counted++;
                        if (ChannelAt(drawn, width, x + dx, y + dy, reference, x, y) > AllowedChannelDifference) moved++;
                    }
                }
                if (counted == 0) continue;
                var movedShare = moved / (double)counted;
                if (movedShare < bestShare) (bestX, bestY, bestShare) = (dx, dy, movedShare);
            }
        }

        var mean = differing == 0 ? 0 : channelSum / (double)differing;
        return new Diagnosis(
            left == int.MaxValue ? 0 : left, top == int.MaxValue ? 0 : top, Math.Max(0, right), Math.Max(0, bottom),
            differing, onEdge, bestX, bestY, bestShare, mean, channelSum, heaviest);
    }

    /// <summary>One pixel's worth of detail.</summary>
    private static WorstPixel Worst(byte[] drawn, int width, int x, int y, PngReader.Image reference, int channel)
    {
        var (r, g, b, _) = reference.At(x, y);
        var at = ((y * width) + x) * 4;
        return new WorstPixel(x, y, r, g, b, drawn[at + 2], drawn[at + 1], drawn[at], channel);
    }

    /// <summary>Keeps the ten heaviest pixels.</summary>
    private static void Keep(List<WorstPixel> heaviest, WorstPixel candidate)
    {
        heaviest.Add(candidate);
        heaviest.Sort((left, right) => right.Channel.CompareTo(left.Channel));
        if (heaviest.Count > 10) heaviest.RemoveAt(10);
    }

    /// <summary>
    /// The Mac's reference against itself: its own 2x image averaged down to 1x, measured against its own 1x image with
    /// the same tolerance. This is the floor any independent renderer is measured against, because it is the difference
    /// the same drawing shows when nothing but the sampling has changed.
    /// </summary>
    public static (double Share, double MeanChannel) SelfFloor(byte[] oneX, byte[] twoX)
    {
        var fine = PngReader.Read(twoX);
        var coarse = PngReader.Read(oneX);
        var (width, height) = (coarse.Width, coarse.Height);
        var differing = 0;
        var channelSum = 0L;
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var (r, g, b, _) = coarse.At(x, y);
                var (sr, sg, sb) = Average(fine, x, y);
                var channel = Math.Max(Math.Abs(sr - r), Math.Max(Math.Abs(sg - g), Math.Abs(sb - b)));
                if (channel <= AllowedChannelDifference) continue;
                differing++;
                channelSum += channel;
            }
        }
        var total = width * height;
        return (total == 0 ? 0 : differing / (double)total, differing == 0 ? 0 : channelSum / (double)differing);
    }

    /// <summary>The 2x2 block at a 1x pixel, averaged, which is what the same drawing looks like at half the resolution.</summary>
    private static (int R, int G, int B) Average(PngReader.Image fine, int x, int y)
    {
        var (r, g, b) = (0, 0, 0);
        for (var dy = 0; dy < 2; dy++)
        {
            for (var dx = 0; dx < 2; dx++)
            {
                var fx = Math.Min(fine.Width - 1, (2 * x) + dx);
                var fy = Math.Min(fine.Height - 1, (2 * y) + dy);
                var (fr, fg, fb, _) = fine.At(fx, fy);
                r += fr;
                g += fg;
                b += fb;
            }
        }
        return ((r + 2) / 4, (g + 2) / 4, (b + 2) / 4);
    }

    /// <summary>Whether the reference's last row is entirely black, which is the Mac's bitmap padding and not a drawing.</summary>
    private static bool LastRowIsPadding(PngReader.Image reference)
    {
        for (var x = 0; x < reference.Width; x++)
        {
            var (r, g, b, _) = reference.At(x, reference.Height - 1);
            if (r != 0 || g != 0 || b != 0) return false;
        }
        return true;
    }

    /// <summary>The largest channel difference between this side's pixel and the reference's, both in the same place.</summary>
    private static int ChannelAt(byte[] drawn, int width, int x, int y, PngReader.Image reference, int referenceX, int referenceY)
    {
        var (r, g, b, _) = reference.At(referenceX, referenceY);
        var at = ((y * width) + x) * 4;
        // The canvas is premultiplied BGRA over an opaque ground, so its channels are the colour itself.
        return Math.Max(Math.Abs(drawn[at + 2] - r), Math.Max(Math.Abs(drawn[at + 1] - g), Math.Abs(drawn[at] - b)));
    }

    /// <summary>Whether the reference's own pixel sits on an edge: a neighbour differing by more than the tolerance.</summary>
    private static bool OnAnEdge(PngReader.Image reference, int x, int y)
    {
        var (r, g, b, _) = reference.At(x, y);
        return (x > 0 && Apart(reference, x - 1, y, r, g, b))
            || (x < reference.Width - 1 && Apart(reference, x + 1, y, r, g, b))
            || (y > 0 && Apart(reference, x, y - 1, r, g, b))
            || (y < reference.Height - 1 && Apart(reference, x, y + 1, r, g, b));
    }

    private static bool Apart(PngReader.Image reference, int x, int y, byte r, byte g, byte b)
    {
        var (nr, ng, nb, _) = reference.At(x, y);
        return Math.Max(Math.Abs(nr - r), Math.Max(Math.Abs(ng - g), Math.Abs(nb - b))) > AllowedChannelDifference;
    }
}
