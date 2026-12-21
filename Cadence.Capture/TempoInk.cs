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

    /// <summary>
    /// The same ink turned by this many degrees about a point in drawing units, which is the Mac's
    /// <c>rotated(_:about:)</c>. A point q becomes R(q - p) + p.
    /// </summary>
    public TempoInk Rotated(double degrees, (double X, double Y) about) =>
        Around(about, inner => inner.RotatedAbout(degrees));

    /// <summary>The same ink scaled about a point in drawing units.</summary>
    public TempoInk Scaled(double sx, double sy, (double X, double Y) about) =>
        Around(about, inner => inner.ScaledAbout(sx, sy));

    /// <summary>
    /// The same ink turned about the origin of its own frame. This is what a change inside <see cref="Around"/> turns
    /// about, the way a rotation inside the Mac's <c>around(_:_:)</c> turns about the point that frame was moved to.
    /// </summary>
    public TempoInk RotatedAbout(double degrees)
    {
        if (degrees == 0) return this;
        var radians = degrees * Math.PI / 180;
        var (cos, sin) = (Math.Cos(radians), Math.Sin(radians));
        // The drawing's y runs down, as the view box's does, so a positive turn is clockwise on the screen.
        return Composed(new TempoInk(_canvas, cos, sin, -sin, cos, 0, 0));
    }

    /// <summary>The same ink scaled about the origin of its own frame.</summary>
    public TempoInk ScaledAbout(double sx, double sy) =>
        Composed(new TempoInk(_canvas, sx, 0, 0, sy, 0, 0));

    /// <summary>
    /// A change of transform whose own frame has its origin at a point, the way a CSS transform-origin works and the way
    /// the Mac's <c>around(_:_:)</c> does: the change is built in that frame and then composed onto this ink, so
    /// <c>Around(p, i =&gt; i.RotatedAbout(6))</c> turns this ink by six degrees about p.
    ///
    /// The change is built on a plain ink and the frame's own translation is undone inside it. Building it on this ink and
    /// undoing the translation afterwards leaves the turn rotating about the drawing's origin instead of about the point,
    /// which is the mistake this type made until a tilted pose was measured.
    /// </summary>
    public TempoInk Around((double X, double Y) point, Func<TempoInk, TempoInk> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var framed = new TempoInk(_canvas).Translated(point.X, point.Y)
            .Composed(change(new TempoInk(_canvas)))
            .Translated(-point.X, -point.Y);
        return Composed(framed);
    }

    /// <summary>This ink with another mapping applied first: a point goes through the other one, then through this one.</summary>
    private TempoInk Composed(TempoInk first) => new(
        _canvas,
        (_a * first._a) + (_c * first._b),
        (_b * first._a) + (_d * first._b),
        (_a * first._c) + (_c * first._d),
        (_b * first._c) + (_d * first._d),
        (_a * first._e) + (_c * first._f) + _e,
        (_b * first._e) + (_d * first._f) + _f);

    /// <summary>Fills SVG path data in one colour, one subpath at a time.</summary>
    public void Fill(string path, Rgba colour)
    {
        foreach (var subpath in TransformPaths(TempoPath.Parse(path)))
        {
            _canvas.FillPoints(subpath, colour);
        }
    }

    /// <summary>Fills SVG path data clipped to a convex polygon, as the water is clipped to the inside of the glass.</summary>
    public void FillClipped(string path, IReadOnlyList<(double X, double Y)> clip, Rgba colour)
    {
        ArgumentNullException.ThrowIfNull(clip);
        var mapped = clip.Select(p => Map(p.X, p.Y)).ToList();
        foreach (var subpath in TransformPaths(TempoPath.Parse(path)))
        {
            _canvas.FillConvexClipped(subpath, mapped, colour);
        }
    }

    /// <summary>
    /// Strokes SVG path data: round dots along the path, which is a round cap and a round join. A clip keeps the stroke
    /// inside a convex polygon the way the Mac draws the water's surface on ink clipped to the glass, and a dash pattern
    /// leaves gaps the way the Mac's dotted surface does, both measured in drawing units like the path itself.
    /// </summary>
    public void Stroke(
        string path, Rgba colour, double width, bool round = false, bool join = false,
        IReadOnlyList<(double X, double Y)>? clip = null, double dashOn = 0, double dashOff = 0)
    {
        // The clip arrives in drawing units, the way the path does, so it goes through the same transform: a clip that
        // stayed in drawing units against dots in canvas pixels would clip in the wrong space entirely.
        var mapped = clip is null ? null : clip.Select(p => Map(p.X, p.Y)).ToList();
        // One stroke per subpath. A path with two "M" commands is two marks - two closed eyes, two stripes on a hat, two
        // lines of stitching - and stroking them as one run joins the end of the first to the start of the second, which
        // draws a mark the Mac never draws.
        foreach (var subpath in TransformPaths(TempoPath.Parse(path)))
        {
            StrokePoints(subpath, colour, width, mapped, dashOn, dashOff);
        }
    }

    /// <summary>Strokes a run of points already in canvas pixels.</summary>
    public void StrokePoints(
        IReadOnlyList<(double X, double Y)> points, Rgba colour, double width,
        IReadOnlyList<(double X, double Y)>? clip = null, double dashOn = 0, double dashOff = 0)
    {
        if (points.Count == 0) return;
        var radius = Math.Max(0.35, width * _canvas.UnitsToPixels / 2);
        // Dots closer together than half a radius read as a line; further apart and the stroke looks beaded.
        var spacing = Math.Max(0.4, radius / 2);
        // A dash pattern is in drawing units and the points are already in canvas pixels, so it scales with the drawing.
        var on = dashOn * _canvas.UnitsToPixels;
        var period = (dashOn + dashOff) * _canvas.UnitsToPixels;
        var dashed = on > 0 && period > on;
        var travelled = 0.0;
        // The whole stroke is one mark. Its dots are collected and filled together, because compositing each dot on its
        // own makes a translucent stroke come out at the strength of the dots that overlap rather than the strength the
        // colour names - white at 0.7 four dots deep is 0.99, ink at 0.2 four deep is 0.59.
        var dots = new List<(double X, double Y, double R)>();
        for (var i = 0; i < points.Count - 1; i++)
        {
            var (x0, y0) = points[i];
            var (x1, y1) = points[i + 1];
            var distance = Math.Sqrt(((x1 - x0) * (x1 - x0)) + ((y1 - y0) * (y1 - y0)));
            var steps = Math.Max(1, (int)Math.Ceiling(distance / spacing));
            for (var s = 0; s <= steps; s++)
            {
                var t = s / (double)steps;
                if (dashed && (travelled + (t * distance)) % period >= on) continue;
                dots.Add((x0 + (t * (x1 - x0)), y0 + (t * (y1 - y0)), radius));
            }
            travelled += distance;
        }
        if (points.Count == 1) dots.Add((points[0].X, points[0].Y, radius));
        _canvas.FillDots(dots, clip, colour);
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

    private void Dot(double x, double y, double radius, Rgba colour, IReadOnlyList<(double X, double Y)>? clip = null)
    {
        var points = new List<(double, double)>();
        for (var i = 0; i < 16; i++)
        {
            var angle = i * Math.PI * 2 / 16;
            points.Add((x + (radius * Math.Cos(angle)), y + (radius * Math.Sin(angle))));
        }
        if (clip is null)
        {
            _canvas.FillPoints(points, colour);
            return;
        }
        _canvas.FillConvexClipped(points, clip, colour);
    }

    /// <summary>
    /// The path as one polyline per subpath, in canvas pixels: every "M" starts a new one. Filling and stroking need this
    /// because a subpath is a separate mark, and joining them draws lines between marks that were never there.
    /// </summary>
    private List<List<(double X, double Y)>> TransformPaths(IReadOnlyList<TempoSegment> segments)
    {
        var paths = new List<List<(double X, double Y)>>();
        List<(double X, double Y)>? points = null;
        var (currentX, currentY) = (0.0, 0.0);
        var (startX, startY) = (0.0, 0.0);

        void Add(double x, double y) => points?.Add(Map(x, y));

        foreach (var segment in segments)
        {
            switch (segment)
            {
                case TempoSegment.Move m:
                    if (points is { Count: > 0 }) paths.Add(points);
                    points = [];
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
                        Add((u * u * u * currentX) + (3 * u * u * t * c.X1) + (3 * u * t * t * c.X2) + (t * t * t * c.X),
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
                        Add((u * u * currentX) + (2 * u * t * q.X1) + (t * t * q.X),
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
        if (points is { Count: > 0 }) paths.Add(points);
        return paths;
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
