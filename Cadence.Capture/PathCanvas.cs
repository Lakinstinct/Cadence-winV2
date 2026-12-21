using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Tempo;

namespace Cadence.Capture;

/// <summary>
/// Draws filled paths into pixels, so a Tempo pose can be rendered and compared with the Mac's own reference image on a
/// machine that cannot run WinUI.
///
/// Coverage is computed rather than sampled: four sub-scanlines per pixel row, exact crossings on each, and a fractional
/// share of each pixel at the ends of a span. That is enough to match a renderer that antialiases, and it stays fast
/// because a shape costs its edge crossings per row rather than sixteen point tests per pixel.
///
/// The transform is the pose sheet's own: the drawing is 96 points wide with 24 points of margin all round, and its box is
/// the prototype's (0, -12, 100, 124), so a point in the drawing maps to a point on the canvas exactly as it does on the
/// Mac.
/// </summary>
public sealed class PathCanvas
{
    private const int SubRows = 4;

    private readonly int _width;
    private readonly int _height;
    private readonly double[] _coverage;
    private readonly byte[] _pixels;

    /// <param name="width">Canvas width in pixels.</param>
    /// <param name="height">Canvas height in pixels.</param>
    /// <param name="background">What the canvas is filled with before anything is drawn.</param>
    /// <param name="drawingWidth">The drawing's own width in points.</param>
    /// <param name="margin">The margin left round the drawing, in points.</param>
    public PathCanvas(int width, int height, Rgba background, double drawingWidth = 96, double margin = 24)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        _width = width;
        _height = height;
        _coverage = new double[width * height];
        _pixels = new byte[width * height * 4];
        for (var i = 0; i < width * height; i++)
        {
            _pixels[(i * 4) + 0] = background.B;
            _pixels[(i * 4) + 1] = background.G;
            _pixels[(i * 4) + 2] = background.R;
            _pixels[(i * 4) + 3] = background.A;
        }

        // The drawing sits centred in the canvas, its own box mapped to the drawing's width in points.
        Scale = width / (drawingWidth + (2 * margin));
        OffsetX = margin * Scale;
        OffsetY = margin * Scale;
        DrawingScale = drawingWidth / CadenceTempoTokens.ViewBoxWidth;
    }

    /// <summary>The canvas's own size in pixels, so a caller can save it without repeating the frame maths.</summary>
    public int Width => _width;

    /// <summary>The canvas's own height in pixels.</summary>
    public int Height => _height;

    /// <summary>Pixels per point of the sheet, which is the scale factor the reference image was rendered at.</summary>
    public double Scale { get; }

    private double OffsetX { get; }
    private double OffsetY { get; }

    /// <summary>Points per unit of the prototype's view box.</summary>
    private double DrawingScale { get; }

    /// <summary>Where a point in the drawing lands, in canvas pixels.</summary>
    public (double X, double Y) Map(double x, double y) =>
        (OffsetX + (x * DrawingScale * Scale), OffsetY + ((y - CadenceTempoTokens.ViewBoxY) * DrawingScale * Scale));

    /// <summary>Fills a path in one flat colour. The path is filled by the nonzero rule, as the prototype's SVG is.</summary>
    public void Fill(IReadOnlyList<TempoSegment> segments, Rgba colour) => Fill(Flatten(segments), colour);

    /// <summary>Fills a closed polygon given in drawing units.</summary>
    public void FillPolygon(IReadOnlyList<(double X, double Y)> points, Rgba colour)
    {
        ArgumentNullException.ThrowIfNull(points);
        var mapped = points.Select(p => Map(p.X, p.Y)).ToList();
        Fill(mapped, colour);
    }

    /// <summary>Fills a polygon given already in canvas pixels, which is what a transformed shape is.</summary>
    public void FillPoints(IReadOnlyList<(double X, double Y)> canvasPoints, Rgba colour) => Fill([.. canvasPoints], colour);

    /// <summary>Pixels per unit of the drawing, which a stroke width has to be scaled by.</summary>
    public double UnitsToPixels => DrawingScale * Scale;

    /// <summary>Fills a circle given in drawing units.</summary>
    public void FillCircle(double cx, double cy, double r, Rgba colour)
    {
        var points = new List<(double, double)>();
        for (var i = 0; i < 96; i++)
        {
            var angle = i * Math.PI * 2 / 96;
            points.Add((cx + (r * Math.Cos(angle)), cy + (r * Math.Sin(angle))));
        }
        FillPolygon(points, colour);
    }

    /// <summary>Fills an ellipse given in drawing units.</summary>
    public void FillEllipse(double cx, double cy, double rx, double ry, Rgba colour)
    {
        var points = new List<(double, double)>();
        for (var i = 0; i < 96; i++)
        {
            var angle = i * Math.PI * 2 / 96;
            points.Add((cx + (rx * Math.Cos(angle)), cy + (ry * Math.Sin(angle))));
        }
        FillPolygon(points, colour);
    }

    /// <summary>Fills a rectangle given in drawing units.</summary>
    public void FillRect(double x, double y, double width, double height, Rgba colour) =>
        FillPolygon([(x, y), (x + width, y), (x + width, y + height), (x, y + height)], colour);

    /// <summary>Premultiplied BGRA, the layout a PNG writer and a WinUI surface both want.</summary>
    public byte[] ToBgra() => _pixels;

    /// <summary>Turns the drawing's path into polygons in canvas pixels, closing every subpath.</summary>
    private List<(double X, double Y)> Flatten(IReadOnlyList<TempoSegment> segments)
    {
        var points = new List<(double X, double Y)>();
        var (currentX, currentY) = (0.0, 0.0);
        var (startX, startY) = (0.0, 0.0);

        void Add(double x, double y) => points.Add(Map(x, y));

        foreach (var segment in segments)
        {
            switch (segment)
            {
                case TempoSegment.Move m:
                    currentX = m.X;
                    currentY = m.Y;
                    startX = m.X;
                    startY = m.Y;
                    Add(m.X, m.Y);
                    break;
                case TempoSegment.Line l:
                    currentX = l.X;
                    currentY = l.Y;
                    Add(l.X, l.Y);
                    break;
                case TempoSegment.Cubic c:
                {
                    // Sixteen steps per curve: finer than a pixel at the sheet's own size, and the reference is compared at
                    // 1x and 2x, where the curve is a couple of hundred pixels long at most.
                    const int steps = 16;
                    for (var i = 1; i <= steps; i++)
                    {
                        var t = i / (double)steps;
                        var u = 1 - t;
                        var x = (u * u * u * currentX) + (3 * u * u * t * c.X1) + (3 * u * t * t * c.X2) + (t * t * t * c.X);
                        var y = (u * u * u * currentY) + (3 * u * u * t * c.Y1) + (3 * u * t * t * c.Y2) + (t * t * t * c.Y);
                        Add(x, y);
                    }
                    currentX = c.X;
                    currentY = c.Y;
                    break;
                }
                case TempoSegment.Quad q:
                {
                    const int steps = 12;
                    for (var i = 1; i <= steps; i++)
                    {
                        var t = i / (double)steps;
                        var u = 1 - t;
                        var x = (u * u * currentX) + (2 * u * t * q.X1) + (t * t * q.X);
                        var y = (u * u * currentY) + (2 * u * t * q.Y1) + (t * t * q.Y);
                        Add(x, y);
                    }
                    currentX = q.X;
                    currentY = q.Y;
                    break;
                }
                case TempoSegment.Close:
                    Add(startX, startY);
                    currentX = startX;
                    currentY = startY;
                    break;
            }
        }

        return points;
    }

    /// <summary>Fills one polygon, in canvas pixels, by the nonzero rule, and composites it over what is there.</summary>
    private void Fill(List<(double X, double Y)> points, Rgba colour)
    {
        if (points.Count < 3) return;

        var minY = points.Min(p => p.Y);
        var maxY = points.Max(p => p.Y);
        var firstRow = Math.Max(0, (int)Math.Floor(minY));
        var lastRow = Math.Min(_height - 1, (int)Math.Ceiling(maxY));
        // Only the rows this shape can touch are cleared and composited: a stroke is hundreds of small shapes, and
        // clearing the whole sheet for each one would make a pose cost seconds rather than a moment.
        Array.Clear(_coverage, firstRow * _width, Math.Max(0, ((lastRow - firstRow) + 1) * _width));
        AddCoverage(points, firstRow, lastRow);
        Composite(colour, firstRow, lastRow);
    }

    /// <summary>
    /// Fills a run of overlapping dots as one mark. A stroke is drawn as dots, and compositing each dot on its own
    /// makes a translucent stroke come out at the strength of the dots that overlap there rather than the strength its
    /// colour names: white at 0.7 four dots deep lands at 0.99, and ink at 0.2 four deep lands at 0.59. Their coverage
    /// is added up here and composited once, so the mark is as strong as it says. An opaque stroke is unchanged, since
    /// compositing 1.0 four times is still 1.0.
    /// </summary>
    public void FillDots(
        IReadOnlyList<(double X, double Y, double R)> dots, IReadOnlyList<(double X, double Y)>? clip, Rgba colour)
    {
        if (dots.Count == 0) return;
        var firstRow = Math.Max(0, (int)Math.Floor(dots.Min(d => d.Y - d.R)));
        var lastRow = Math.Min(_height - 1, (int)Math.Ceiling(dots.Max(d => d.Y + d.R)));
        if (lastRow < firstRow) return;
        Array.Clear(_coverage, firstRow * _width, ((lastRow - firstRow) + 1) * _width);

        // A stroke is one mark, so its dots are a union rather than a pile of shapes. A pixel takes the strongest dot at
        // each sub-row instead of their sum, which is what stops a thin stroke's edge coming out as heavy as the number
        // of dots that reach it. The sub-rows are kept: coverage is measured on them, and dropping them to take a
        // single strongest value per pixel was measured far worse, because a dot's own four sub-rows are how its
        // coverage is built in the first place.
        var shapes = new List<List<(double X, double Y)>>(dots.Count);
        foreach (var (x, y, r) in dots)
        {
            var polygon = DotPolygon(x, y, r);
            shapes.Add(clip is null ? polygon : ClipToConvex(polygon, [.. clip]));
        }

        var strongest = new double[SubRows * _width];
        for (var row = firstRow; row <= lastRow; row++)
        {
            Array.Clear(strongest);
            foreach (var shape in shapes) AddStrongest(shape, row, strongest);
            for (var x = 0; x < _width; x++)
            {
                var total = 0.0;
                for (var sub = 0; sub < SubRows; sub++) total += strongest[(sub * _width) + x];
                _coverage[(row * _width) + x] = total / SubRows;
            }
        }

        Composite(colour, firstRow, lastRow);
    }

    /// <summary>Keeps, for one row, the strongest coverage each sub-row gives a pixel across the shapes seen so far.</summary>
    private void AddStrongest(List<(double X, double Y)> points, int row, double[] strongest)
    {
        if (points.Count < 3) return;
        var crossings = new List<(double X, int Direction)>();
        for (var sub = 0; sub < SubRows; sub++)
        {
            var sampleY = row + ((sub + 0.5) / SubRows);
            crossings.Clear();
            for (var i = 0; i < points.Count; i++)
            {
                var a = points[i];
                var b = points[(i + 1) % points.Count];
                if (a.Y == b.Y) continue;
                var (top, bottom) = a.Y < b.Y ? (a, b) : (b, a);
                if (sampleY < top.Y || sampleY >= bottom.Y) continue;
                var t = (sampleY - top.Y) / (bottom.Y - top.Y);
                crossings.Add((top.X + (t * (bottom.X - top.X)), a.Y < b.Y ? 1 : -1));
            }
            if (crossings.Count < 2) continue;
            crossings.Sort((left, right) => left.X.CompareTo(right.X));
            var winding = 0;
            for (var i = 0; i < crossings.Count - 1; i++)
            {
                winding += crossings[i].Direction;
                if (winding == 0) continue;
                AddStrongestSpan(strongest, sub * _width, crossings[i].X, crossings[i + 1].X);
            }
        }
    }

    /// <summary>Raises one sub-row's coverage where a span covers more of a pixel than anything before it.</summary>
    private void AddStrongestSpan(double[] strongest, int offset, double from, double to)
    {
        if (to <= from) return;
        var left = Math.Max(0, from);
        var right = Math.Min(_width, to);
        if (right <= left) return;
        var first = (int)Math.Floor(left);
        var last = (int)Math.Ceiling(right) - 1;
        for (var x = first; x <= last && x < _width; x++)
        {
            if (x < 0) continue;
            var overlap = Math.Min(right, x + 1) - Math.Max(left, x);
            if (overlap <= 0) continue;
            var at = offset + x;
            if (overlap > strongest[at]) strongest[at] = overlap;
        }
    }

    /// <summary>The sixteen-sided polygon a stroke's dot is made of, in canvas pixels.</summary>
    public static List<(double X, double Y)> DotPolygon(double x, double y, double radius)
    {
        var points = new List<(double, double)>();
        for (var i = 0; i < 16; i++)
        {
            var angle = i * Math.PI * 2 / 16;
            points.Add((x + (radius * Math.Cos(angle)), y + (radius * Math.Sin(angle))));
        }
        return points;
    }

    /// <summary>Adds a polygon's coverage to the rows it can touch, without clearing or compositing.</summary>
    private void AddCoverage(List<(double X, double Y)> points, int firstRow, int lastRow)
    {
        if (points.Count < 3) return;
        var crossings = new List<(double X, int Direction)>();

        for (var row = firstRow; row <= lastRow; row++)
        {
            for (var sub = 0; sub < SubRows; sub++)
            {
                var sampleY = row + ((sub + 0.5) / SubRows);
                crossings.Clear();
                for (var i = 0; i < points.Count; i++)
                {
                    var a = points[i];
                    var b = points[(i + 1) % points.Count];
                    if (a.Y == b.Y) continue;
                    var (top, bottom) = a.Y < b.Y ? (a, b) : (b, a);
                    if (sampleY < top.Y || sampleY >= bottom.Y) continue;
                    var t = (sampleY - top.Y) / (bottom.Y - top.Y);
                    crossings.Add((top.X + (t * (bottom.X - top.X)), a.Y < b.Y ? 1 : -1));
                }
                if (crossings.Count < 2) continue;
                crossings.Sort((left, right) => left.X.CompareTo(right.X));

                var winding = 0;
                for (var i = 0; i < crossings.Count - 1; i++)
                {
                    winding += crossings[i].Direction;
                    if (winding == 0) continue;
                    AddSpan(row, crossings[i].X, crossings[i + 1].X);
                }
            }
        }
    }

    /// <summary>Fills a polygon clipped to a convex polygon, both already in canvas pixels.</summary>
    public void FillConvexClipped(
        IReadOnlyList<(double X, double Y)> subject, IReadOnlyList<(double X, double Y)> clip, Rgba colour)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(clip);
        Fill(ClipToConvex([.. subject], [.. clip]), colour);
    }

    /// <summary>Fills a path clipped to a convex polygon given in drawing units, as the water is clipped to the glass.</summary>
    public void FillClipped(IReadOnlyList<TempoSegment> segments, IReadOnlyList<(double X, double Y)> clip, Rgba colour)
    {
        ArgumentNullException.ThrowIfNull(clip);
        var subject = Flatten(segments);
        var boundary = clip.Select(p => Map(p.X, p.Y)).ToList();
        Fill(ClipToConvex(subject, boundary), colour);
    }

    /// <summary>Sutherland-Hodgman against a convex boundary, which is all a circle approximated by a polygon needs.</summary>
    private static List<(double X, double Y)> ClipToConvex(List<(double X, double Y)> subject, List<(double X, double Y)> clip)
    {
        var output = subject;
        for (var i = 0; i < clip.Count && output.Count > 0; i++)
        {
            var a = clip[i];
            var b = clip[(i + 1) % clip.Count];
            var input = output;
            output = [];
            for (var j = 0; j < input.Count; j++)
            {
                var current = input[j];
                var previous = input[(j + input.Count - 1) % input.Count];
                var currentInside = Side(a, b, current) >= 0;
                var previousInside = Side(a, b, previous) >= 0;
                if (currentInside)
                {
                    if (!previousInside) output.Add(Intersect(previous, current, a, b));
                    output.Add(current);
                }
                else if (previousInside)
                {
                    output.Add(Intersect(previous, current, a, b));
                }
            }
        }
        return output;
    }

    private static double Side((double X, double Y) a, (double X, double Y) b, (double X, double Y) p) =>
        ((b.X - a.X) * (p.Y - a.Y)) - ((b.Y - a.Y) * (p.X - a.X));

    private static (double X, double Y) Intersect(
        (double X, double Y) p1, (double X, double Y) p2, (double X, double Y) a, (double X, double Y) b)
    {
        var (x1, y1, x2, y2) = (p1.X, p1.Y, p2.X, p2.Y);
        var (x3, y3, x4, y4) = (a.X, a.Y, b.X, b.Y);
        var denominator = ((x1 - x2) * (y3 - y4)) - ((y1 - y2) * (x3 - x4));
        if (Math.Abs(denominator) < 1e-12) return p2;
        var t = (((x1 - x3) * (y3 - y4)) - ((y1 - y3) * (x3 - x4))) / denominator;
        return (x1 + (t * (x2 - x1)), y1 + (t * (y2 - y1)));
    }

    /// <summary>Adds one horizontal span's coverage to a row, with a fractional share at each end.</summary>
    private void AddSpan(int row, double from, double to)
    {
        if (to <= from) return;
        var left = Math.Max(0, from);
        var right = Math.Min(_width, to);
        if (right <= left) return;

        var weight = 1.0 / SubRows;
        var first = (int)Math.Floor(left);
        var last = (int)Math.Ceiling(right) - 1;
        for (var x = first; x <= last && x < _width; x++)
        {
            if (x < 0) continue;
            var overlap = Math.Min(right, x + 1) - Math.Max(left, x);
            if (overlap <= 0) continue;
            _coverage[(row * _width) + x] += overlap * weight;
        }
    }

    /// <summary>Composites the accumulated coverage over the pixels, premultiplied.</summary>
    private void Composite(Rgba colour, int firstRow, int lastRow)
    {
        var sourceAlpha = colour.A / 255.0;
        for (var i = firstRow * _width; i < Math.Min(_coverage.Length, ((lastRow + 1) * _width)); i++)
        {
            var coverage = Math.Min(1, _coverage[i]);
            if (coverage <= 0) continue;
            var alpha = coverage * sourceAlpha;
            var at = i * 4;
            var destinationAlpha = _pixels[at + 3] / 255.0;
            var outAlpha = alpha + (destinationAlpha * (1 - alpha));
            if (outAlpha <= 0) continue;
            _pixels[at + 0] = Blend(_pixels[at + 0], colour.B, alpha, outAlpha);
            _pixels[at + 1] = Blend(_pixels[at + 1], colour.G, alpha, outAlpha);
            _pixels[at + 2] = Blend(_pixels[at + 2], colour.R, alpha, outAlpha);
            _pixels[at + 3] = (byte)Math.Round(Math.Min(1, outAlpha) * 255);
        }

        // Premultiplied, which is what a PNG writer and a WinUI surface both read: the source is already multiplied by its
        // own alpha, and the destination keeps its own, so nothing is divided back out.
        static byte Blend(byte destination, byte source, double alpha, double outAlpha) =>
            (byte)Math.Clamp(Math.Round((source * alpha) + (destination * (1 - alpha))), 0, 255);
    }
}
