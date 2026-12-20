namespace Cadence.Capture;

/// <summary>
/// What a capture has to pass before it can be reported: a render that came out blank, transparent or one flat colour is
/// a failure, not a picture. It is deliberately blunt, so a broken harness cannot pass quietly.
/// </summary>
public static class PixelCheck
{
    public sealed record Result(int Width, int Height, int DistinctColours, double InkFraction, bool Passed, string? Reason);

    /// <summary>The least share of pixels that must differ from the background for a render to count as drawn.</summary>
    public const double MinimumInkFraction = 0.001;

    public static Result Check(int width, int height, ReadOnlySpan<byte> bgra)
    {
        if (width <= 0 || height <= 0) return new Result(width, height, 0, 0, false, "the capture has no size");
        if (bgra.Length < width * height * 4) return new Result(width, height, 0, 0, false, "the capture has less pixel data than its size needs");

        var counts = new Dictionary<uint, int>(capacity: 64);
        var total = width * height;
        var background = 0u;
        var backgroundCount = 0;
        for (var i = 0; i < total; i++)
        {
            var p = i * 4;
            var pixel = ((uint)bgra[p + 3] << 24) | ((uint)bgra[p + 2] << 16) | ((uint)bgra[p + 1] << 8) | bgra[p];
            counts.TryGetValue(pixel, out var seen);
            counts[pixel] = ++seen;
            if (seen > backgroundCount)
            {
                backgroundCount = seen;
                background = pixel;
            }
        }

        var ink = (total - backgroundCount) / (double)total;
        if (counts.Count == 1)
        {
            return new Result(width, height, 1, 0, false, "the capture is one flat colour: nothing was drawn");
        }
        if (ink < MinimumInkFraction)
        {
            return new Result(width, height, counts.Count, ink, false,
                $"only {ink:P2} of the capture differs from its background, under the {MinimumInkFraction:P2} a drawn render needs");
        }
        return new Result(width, height, counts.Count, ink, true, null);
    }
}
