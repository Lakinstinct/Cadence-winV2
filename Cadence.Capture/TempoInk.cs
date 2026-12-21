using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Tempo;

namespace Cadence.Capture;

/// <summary>
/// The drawing surface Tempo's renderer talks to, shaped like the Mac's <c>Ink</c>: a transform that can be nested, then
/// fills, strokes, circles, ellipses and rounded rectangles in the prototype's own units.
///
/// A stroke is drawn as a run of round dots along the path, which is what a round cap and a round join look like and needs
/// no outlining. Text is the one thing this cannot do - a glyph needs the same font the Mac rendered with - so
/// <see cref="Text"/> draws nothing and says so; the poses whose props carry letters are named as not comparable.
/// </summary>
public sealed class TempoInk
{
    private readonly PathCanvas _canvas;
    private readonly double _a, _b, _c, _d, _e, _f;

    public TempoInk(PathCanvas canvas)
        : this(canvas, 1, 0, 0, 1, 0, 0)
    {
    }

    private TempoInk(PathCanvas canvas, double a, double b, double c, double d, double e, double f)
    {
        _canvas = canvas;
        _a = a;
        _b = b;
        _c = c;
        _d = d;
        _e = e;
        _f = f;
    }

    /// <summary>The same ink moved by this much, in drawing units.</summary>
    public TempoInk Translated(double dx, double dy) =>
        new(_canvas, _a, _b, _c, _d, _e + (_a * dx) + (_c * dy), _f + (_b * dx) + (_d * dy));

    /// <summary>The same ink turned by this many degrees about a point in drawing units.</summary>
    public TempoInk Rotated(double degrees, (double X, double Y) about)
    {
        var radians = degrees * Math.PI / 180;
        var (cos, sin) = (Math.Cos(radians), Math.Sin(radians));
        // Translate to the origin, rotate, translate back, then compose with what this ink already carries.
        return Around(about, inner =>
        {
            var (a, b, c, d) = ((inner._a * cos) + (inner._c * sin), (inner._b * cos) + (inner._d * sin),
                                (inner._c * cos) - (inner._a * sin), (inner._d * cos) - (inner._b * sin));
            return new TempoInk(inner._canvas, a, b, c, d, inner._e, inner._f);
        });
    }

    /// <summary>The same ink scaled about a point in drawing units.</summary>
    public TempoInk Scaled(double sx, double sy, (double X, double Y) about) =>
        Around(about, inner => new TempoInk(
            inner._canvas, inner._a * sx, inner._b * sx, inner._c * sy, inner._d * sy, inner._e, inner._f));

    /// <summary>Runs a change of transform about a point, then puts the point back.</summary>
    public TempoInk Around((double X, double Y) point, Func<TempoInk, TempoInk> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var local = Translated(-point.X, -point.Y);
        var changed = change(local);
        return changed.Translated(point.X, point.Y);
    }

    /// <summary>Fills SVG path data in one colour.</summary>
    public void Fill(string path, Rgba colour) => _canvas.FillPoints(Transform(TempoPath.Parse(path)), colour);

    /// <summary>Fills SVG path data clipped to a convex polygon, as the water is clipped to the inside of the glass.</summary>
    public void FillClipped(string path, IReadOnlyList<(double X, double Y)> clip, Rgba colour)
    {
        ArgumentNullException.ThrowIfNull(clip);
        _canvas.FillConvexClipped(Transform(TempoPath.Parse(path)), [.. clip.Select(p => Map(p.X, p.Y))], colour);
    }

    /// <summary>Strokes SVG path data: round dots along the path, which is a round cap and a round join.</summary>
    public void Stroke(string path, Rgba colour, double width, bool round = false, bool join = false)
    {
        var points = Transform(TempoPath.Parse(path));
        StrokePoints(points, colour, width);
    }

    /// <summary>Strokes a run of points already in canvas pixels.</summary>
    public void StrokePoints(IReadOnlyList<(double X, double Y)> points, Rgba colour, double width)
    {
        if (points.Count == 0) return;
        var radius = Math.Max(0.35, width * _canvas.UnitsToPixels / 2);
        // Dots closer together than half a radius read as a line; further apart and the stroke looks beaded.
        var spacing = Math.Max(0.4, radius / 2);
        for (var i = 0; i < points.Count - 1; i++)
        {
            var (x0, y0) = points[i];
            var (x1, y1) = points[i + 1];
            var distance = Math.Sqrt(((x1 - x0) * (x1 - x0)) + ((y1 - y0) * (y1 - y0)));
            var steps = Math.Max(1, (int)Math.Ceiling(distance / spacing));
            for (var s = 0; s <= steps; s++)
            {
                var t = s / (double)steps;
                Dot(x0 + (t * (x1 - x0)), y0 + (t * (y1 - y0)), radius, colour);
            }
        }
        if (points.Count == 1) Dot(points[0].X, points[0].Y, radius, colour);
    }

    /// <summary>A filled circle in drawing units.</summary>
    public void Circle(double cx, double cy, double r, Rgba colour)
    {
        var (x, y) = Map(cx, cy);
        Dot(x, y, r * _canvas.UnitsToPixels, colour);
    }

    /// <summary>A ring in drawing units.</summary>
    public void StrokeCircle(double cx, double cy, double r, Rgba colour, double width)
    {
        var points = new List<(double, double)>();
        for (var i = 0; i <= 96; i++)
        {
            var angle = i * Math.PI * 2 / 96;
            points.Add(Map(cx + (r * Math.Cos(angle)), cy + (r * Math.Sin(angle))));
        }
        StrokePoints(points, colour, width);
    }

    /// <summary>A filled ellipse in drawing units, optionally turned about a point.</summary>
    public void Ellipse(double cx, double cy, double rx, double ry, Rgba colour, double rotation = 0, (double X, double Y)? about = null)
    {
        var centre = about ?? (cx, cy);
        var radians = rotation * Math.PI / 180;
        var (cos, sin) = (Math.Cos(radians), Math.Sin(radians));
        var points = new List<(double, double)>();
        for (var i = 0; i < 96; i++)
        {
            var angle = i * Math.PI * 2 / 96;
            // The ellipse is drawn about its own centre and then turned about the point the caller named.
            var x = (cx + (rx * Math.Cos(angle))) - centre.X;
            var y = (cy + (ry * Math.Sin(angle))) - centre.Y;
            var turnedX = (x * cos) - (y * sin);
            var turnedY = (x * sin) + (y * cos);
            points.Add(Map(centre.X + turnedX, centre.Y + turnedY));
        }
        _canvas.FillPoints(points, colour);
    }

    /// <summary>A rounded rectangle in drawing units. A zero radius is a plain rectangle.</summary>
    public void Rect(double x, double y, double width, double height, double radius, Rgba colour)
    {
        var r = Math.Max(0, Math.Min(radius, Math.Min(width, height) / 2));
        if (r <= 0)
        {
            _canvas.FillPoints(Transform(TempoPath.Parse(
                $"M{x} {y}h{width}v{height}h{-width}z")), colour);
            return;
        }
        var points = new List<(double, double)>();
        void Corner(double cx, double cy, double from)
        {
            for (var i = 0; i <= 8; i++)
            {
                var angle = (from + (i * 90.0 / 8)) * Math.PI / 180;
                points.Add(Map(cx + (r * Math.Cos(angle)), cy + (r * Math.Sin(angle))));
            }
        }
        Corner(x + width - r, y + r, -90);
        Corner(x + width - r, y + height - r, 0);
        Corner(x + r, y + height - r, 90);
        Corner(x + r, y + r, 180);
        _canvas.FillPoints(points, colour);
    }

    /// <summary>
    /// Text. This rasteriser has no font, and a glyph drawn from a different font would be a false match rather than a
    /// measurement, so it draws nothing and the poses that carry letters are reported as not comparable.
    /// </summary>
    public void Text(string text, double x, double y, double size, Rgba colour)
    {
        // Deliberately empty; see the type's remarks.
    }

    /// <summary>Where a point in drawing units lands in canvas pixels.</summary>
    public (double X, double Y) Map(double x, double y) =>
        _canvas.Map((_a * x) + (_c * y) + _e, (_b * x) + (_d * y) + _f);

    private void Dot(double x, double y, double radius, Rgba colour)
    {
        var points = new List<(double, double)>();
        for (var i = 0; i < 16; i++)
        {
            var angle = i * Math.PI * 2 / 16;
            points.Add((x + (radius * Math.Cos(angle)), y + (radius * Math.Sin(angle))));
        }
        _canvas.FillPoints(points, colour);
    }

    private List<(double X, double Y)> Transform(IReadOnlyList<TempoSegment> segments)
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
                    (currentX, currentY) = (m.X, m.Y);
                    (startX, startY) = (m.X, m.Y);
                    Add(m.X, m.Y);
                    break;
                case TempoSegment.Line l:
                    (currentX, currentY) = (l.X, l.Y);
                    Add(l.X, l.Y);
                    break;
                case TempoSegment.Cubic c:
                {
                    const int steps = 16;
                    for (var i = 1; i <= steps; i++)
                    {
                        var t = i / (double)steps;
                        var u = 1 - t;
                        Add(
                            (u * u * u * currentX) + (3 * u * u * t * c.X1) + (3 * u * t * t * c.X2) + (t * t * t * c.X),
                            (u * u * u * currentY) + (3 * u * u * t * c.Y1) + (3 * u * t * t * c.Y2) + (t * t * t * c.Y));
                    }
                    (currentX, currentY) = (c.X, c.Y);
                    break;
                }
                case TempoSegment.Quad q:
                {
                    const int steps = 12;
                    for (var i = 1; i <= steps; i++)
                    {
                        var t = i / (double)steps;
                        var u = 1 - t;
                        Add(
                            (u * u * currentX) + (2 * u * t * q.X1) + (t * t * q.X),
                            (u * u * currentY) + (2 * u * t * q.Y1) + (t * t * q.Y));
                    }
                    (currentX, currentY) = (q.X, q.Y);
                    break;
                }
                case TempoSegment.Close:
                    Add(startX, startY);
                    (currentX, currentY) = (startX, startY);
                    break;
            }
        }

        return points;
    }
}
