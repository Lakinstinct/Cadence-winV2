using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Mark;

namespace Cadence.Capture;

/// <summary>
/// Draws a <see cref="MarkDrawing"/> into pixels. The tray needs a bitmap where the screen needs geometry, and a bitmap
/// that disagrees with the on-screen mark would be a second design, so this reads the same model the view reads.
///
/// Coverage is sampled rather than outlined: four by four subsamples per pixel against the same circle and arc maths the
/// view uses. That keeps small tray sizes legible at 100 to 200 percent scaling without a second, hand-tuned drawing.
/// </summary>
public static class MarkRasteriser
{
    private const int Subsamples = 4;

    /// <summary>Premultiplied BGRA, the layout an HICON and a WinUI render target both want.</summary>
    public static byte[] ToBgra(MarkDrawing drawing, int pixelSize)
    {
        if (pixelSize <= 0) throw new ArgumentOutOfRangeException(nameof(pixelSize));
        var scale = pixelSize / CadenceMarkTokens.Side;
        var pixels = new byte[pixelSize * pixelSize * 4];

        for (var y = 0; y < pixelSize; y++)
        {
            for (var x = 0; x < pixelSize; x++)
            {
                var covered = 0;
                Rgba colour = default;
                for (var sy = 0; sy < Subsamples; sy++)
                {
                    for (var sx = 0; sx < Subsamples; sx++)
                    {
                        var px = (x + (sx + 0.5) / Subsamples) / scale;
                        var py = (y + (sy + 0.5) / Subsamples) / scale;
                        if (!Sample(drawing, px, py, out var sample)) continue;
                        colour = sample;
                        covered++;
                    }
                }

                if (covered == 0) continue;
                var alpha = colour.A / 255.0 * covered / (Subsamples * Subsamples);
                var i = ((y * pixelSize) + x) * 4;
                pixels[i] = (byte)Math.Round(colour.B * alpha);
                pixels[i + 1] = (byte)Math.Round(colour.G * alpha);
                pixels[i + 2] = (byte)Math.Round(colour.R * alpha);
                pixels[i + 3] = (byte)Math.Round(alpha * 255);
            }
        }
        return pixels;
    }

    /// <summary>The topmost part that covers a point, in the order the view draws them.</summary>
    private static bool Sample(MarkDrawing drawing, double x, double y, out Rgba colour)
    {
        colour = default;

        // The disc, with its cut, is drawn over everything in a solid state.
        foreach (var disc in drawing.Discs)
        {
            if (Distance(disc.CentreX, disc.CentreY, x, y) > disc.Radius) continue;
            if (InCut(disc, x, y)) continue;
            colour = disc.Colour;
            return true;
        }

        if (drawing.WaterPart is { } water && Distance(water.CentreX, water.CentreY, x, y) <= water.Radius && y >= water.TopY)
        {
            colour = (drawing.Lift == 1 ? water.Colour : water.Colour.Lifted(drawing.Lift)).WithAlpha(water.Colour.A / 255.0 * water.Opacity);
            return true;
        }

        if (drawing.RingPart is { } ring && InRing(ring, x, y)) { colour = ring.Colour.WithAlpha(ring.Colour.A / 255.0 * ring.Opacity); return true; }
        foreach (var accent in drawing.Accents)
        {
            if (InRing(accent, x, y)) { colour = accent.Colour.WithAlpha(accent.Colour.A / 255.0 * accent.Opacity); return true; }
        }
        if (drawing.CentrePart is { } centre && InRing(centre, x, y))
        {
            colour = centre.Colour.WithAlpha(centre.Colour.A / 255.0 * centre.Opacity);
            return true;
        }
        return false;
    }

    private static bool InCut(MarkDrawing.Disc disc, double x, double y) => disc.Cut switch
    {
        MarkForm.SolidCut.Hollow => Math.Abs(Distance(disc.CentreX, disc.CentreY, x, y) - CadenceMarkTokens.HollowCutRadius)
                                    <= CadenceMarkTokens.HollowCutStroke / 2,
        MarkForm.SolidCut.Bang => InBang(x, y),
        _ => false,
    };

    private static bool InBang(double x, double y)
    {
        var (bx, by, bw, bh) = CadenceMarkTokens.BangBar;
        if (x >= bx && x <= bx + bw && y >= by && y <= by + bh) return true;
        var (dx, dy) = CadenceMarkTokens.BangDot;
        return Distance(dx, dy, x, y) <= CadenceMarkTokens.BangDotRadius;
    }

    /// <summary>A stroked arc: inside the outer radius, outside the inner one, and within the arc's angles.</summary>
    private static bool InRing(MarkDrawing.Ring ring, double x, double y)
    {
        var distance = Distance(ring.CentreX, ring.CentreY, x, y);
        var half = ring.Width / 2;
        if (distance > ring.Radius + half || distance < ring.Radius - half) return false;

        var full = ring.FromDegrees == 0 && ring.ToDegrees >= 360;
        if (full) return true;

        // Degrees clockwise from twelve o'clock, y down, as the tokens are written.
        var angle = Math.Atan2(x - ring.CentreX, ring.CentreY - y) * 180 / Math.PI;
        if (angle < 0) angle += 360;
        var from = ((ring.FromDegrees % 360) + 360) % 360;
        var span = ring.ToDegrees - ring.FromDegrees;
        var offset = ((angle - from) % 360 + 360) % 360;
        if (offset > span) return false;

        // A dashed ring keeps the same pattern the view draws, measured along the arc in points.
        if (ring.Dash is { Count: >= 2 } dash)
        {
            var period = dash[0] + dash[1];
            var along = Math.Abs(offset) / 360 * 2 * Math.PI * ring.Radius;
            if (period <= 0 || along % period > dash[0]) return false;
        }
        return true;
    }

    private static double Distance(double cx, double cy, double x, double y) => Math.Sqrt(((x - cx) * (x - cx)) + ((y - cy) * (y - cy)));
}
