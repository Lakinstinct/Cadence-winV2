using System.Globalization;

namespace Cadence.DesignSystem.Tempo;

/// <summary>One piece of a parsed SVG path, in the prototype's own viewBox units.</summary>
public abstract record TempoSegment
{
    public sealed record Move(double X, double Y) : TempoSegment;
    public sealed record Line(double X, double Y) : TempoSegment;
    public sealed record Cubic(double X1, double Y1, double X2, double Y2, double X, double Y) : TempoSegment;
    public sealed record Quad(double X1, double Y1, double X, double Y) : TempoSegment;
    public sealed record Close : TempoSegment;
}

/// <summary>
/// SVG path data to segments (the Mac's <c>Tempo/TempoPath.swift</c>), so Tempo is drawn from the prototype's own path
/// strings rather than a retracing. Covers what the prototype uses: M L H V C S Q T A Z, absolute and relative, with
/// packed numbers and arc flags.
///
/// This lives in the design system as data, not as a WinUI geometry, so the parse can be tested here and the renderer can
/// turn segments into whatever it draws with.
/// </summary>
public static class TempoPath
{
    /// <summary>Parses SVG path data. Unknown commands end the path where they stand.</summary>
    public static IReadOnlyList<TempoSegment> Parse(string data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var scanner = new Scanner(data);
        var segments = new List<TempoSegment>();
        var current = (X: 0.0, Y: 0.0);
        var start = (X: 0.0, Y: 0.0);
        (double X, double Y)? lastControl = null;
        (double X, double Y)? lastQuad = null;
        var command = '\0';

        while (true)
        {
            scanner.SkipSeparators();
            if (scanner.Peek() is not { } peeked) break;
            if (Scanner.IsCommand(peeked))
            {
                // The case is the whole difference between absolute and relative, so it is kept.
                command = peeked;
                scanner.Advance();
            }
            else if (command == '\0')
            {
                break;
            }

            var relative = char.IsLower(command);
            var originX = relative ? current.X : 0;
            var originY = relative ? current.Y : 0;

            (double X, double Y)? Point()
            {
                if (scanner.Number() is not { } x || scanner.Number() is not { } y) return null;
                return (originX + x, originY + y);
            }

            (double X, double Y)? control = null;
            (double X, double Y)? quad = null;

            switch (char.ToLowerInvariant(command))
            {
                case 'm':
                {
                    if (Point() is not { } p) return segments;
                    segments.Add(new TempoSegment.Move(p.X, p.Y));
                    current = p;
                    start = p;
                    // Further pairs after a move are lines.
                    command = relative ? 'l' : 'L';
                    break;
                }
                case 'l':
                {
                    if (Point() is not { } p) return segments;
                    segments.Add(new TempoSegment.Line(p.X, p.Y));
                    current = p;
                    break;
                }
                case 'h':
                {
                    if (scanner.Number() is not { } x) return segments;
                    current = ((relative ? current.X : 0) + x, current.Y);
                    segments.Add(new TempoSegment.Line(current.X, current.Y));
                    break;
                }
                case 'v':
                {
                    if (scanner.Number() is not { } y) return segments;
                    current = (current.X, (relative ? current.Y : 0) + y);
                    segments.Add(new TempoSegment.Line(current.X, current.Y));
                    break;
                }
                case 'c':
                {
                    if (Point() is not { } c1 || Point() is not { } c2 || Point() is not { } p) return segments;
                    segments.Add(new TempoSegment.Cubic(c1.X, c1.Y, c2.X, c2.Y, p.X, p.Y));
                    control = c2;
                    current = p;
                    break;
                }
                case 's':
                {
                    var c1 = lastControl is { } last
                        ? (2 * current.X - last.X, 2 * current.Y - last.Y)
                        : current;
                    if (Point() is not { } c2 || Point() is not { } p) return segments;
                    segments.Add(new TempoSegment.Cubic(c1.Item1, c1.Item2, c2.X, c2.Y, p.X, p.Y));
                    control = c2;
                    current = p;
                    break;
                }
                case 'q':
                {
                    if (Point() is not { } c || Point() is not { } p) return segments;
                    segments.Add(new TempoSegment.Quad(c.X, c.Y, p.X, p.Y));
                    quad = c;
                    current = p;
                    break;
                }
                case 't':
                {
                    var c = lastQuad is { } last
                        ? (2 * current.X - last.X, 2 * current.Y - last.Y)
                        : current;
                    if (Point() is not { } p) return segments;
                    segments.Add(new TempoSegment.Quad(c.Item1, c.Item2, p.X, p.Y));
                    quad = c;
                    current = p;
                    break;
                }
                case 'a':
                {
                    if (scanner.Number() is not { } rx || scanner.Number() is not { } ry
                        || scanner.Number() is not { } rotation || scanner.Flag() is not { } large
                        || scanner.Flag() is not { } sweep || Point() is not { } p)
                    {
                        return segments;
                    }
                    AddArc(segments, current, p, rx, ry, rotation, large, sweep);
                    current = p;
                    break;
                }
                case 'z':
                {
                    segments.Add(new TempoSegment.Close());
                    current = start;
                    command = '\0';
                    break;
                }
                default:
                    return segments;
            }

            lastControl = control;
            lastQuad = quad;
        }

        return segments;
    }

    /// <summary>
    /// An SVG elliptical arc as cubic curves, from the endpoint form (SVG 1.1 implementation notes, F.6.5 and F.6.6). The
    /// arithmetic is the Mac's, line for line, because the shapes have to land in the same place.
    /// </summary>
    private static void AddArc(
        List<TempoSegment> segments, (double X, double Y) p0, (double X, double Y) p1,
        double rx, double ry, double rotation, bool large, bool sweep)
    {
        rx = Math.Abs(rx);
        ry = Math.Abs(ry);
        if (rx <= 0 || ry <= 0 || (p0.X == p1.X && p0.Y == p1.Y))
        {
            segments.Add(new TempoSegment.Line(p1.X, p1.Y));
            return;
        }

        var phi = rotation * Math.PI / 180;
        var (cosPhi, sinPhi) = (Math.Cos(phi), Math.Sin(phi));
        var dx = (p0.X - p1.X) / 2;
        var dy = (p0.Y - p1.Y) / 2;
        var x1 = cosPhi * dx + sinPhi * dy;
        var y1 = -sinPhi * dx + cosPhi * dy;
        var lambda = (x1 * x1) / (rx * rx) + (y1 * y1) / (ry * ry);
        if (lambda > 1)
        {
            rx *= Math.Sqrt(lambda);
            ry *= Math.Sqrt(lambda);
        }

        var numerator = (rx * rx * ry * ry) - (rx * rx * y1 * y1) - (ry * ry * x1 * x1);
        var denominator = (rx * rx * y1 * y1) + (ry * ry * x1 * x1);
        var factor = Math.Sqrt(Math.Max(0, numerator) / denominator);
        if (large == sweep) factor = -factor;

        var cx1 = factor * rx * y1 / ry;
        var cy1 = -factor * ry * x1 / rx;
        var centerX = cosPhi * cx1 - sinPhi * cy1 + (p0.X + p1.X) / 2;
        var centerY = sinPhi * cx1 + cosPhi * cy1 + (p0.Y + p1.Y) / 2;

        static double Angle(double ux, double uy, double vx, double vy) => Math.Atan2(ux * vy - uy * vx, ux * vx + uy * vy);

        var theta1 = Angle(1, 0, (x1 - cx1) / rx, (y1 - cy1) / ry);
        var delta = Angle((x1 - cx1) / rx, (y1 - cy1) / ry, (-x1 - cx1) / rx, (-y1 - cy1) / ry);
        if (!sweep && delta > 0) delta -= 2 * Math.PI;
        if (sweep && delta < 0) delta += 2 * Math.PI;

        var count = Math.Max(1, (int)Math.Ceiling(Math.Abs(delta) / (Math.PI / 2)));
        var step = delta / count;
        var k = 4.0 / 3 * Math.Tan(step / 4);

        (double X, double Y) On(double t)
        {
            var (x, y) = (rx * Math.Cos(t), ry * Math.Sin(t));
            return (centerX + cosPhi * x - sinPhi * y, centerY + sinPhi * x + cosPhi * y);
        }

        (double X, double Y) Tangent(double t)
        {
            var (x, y) = (-rx * Math.Sin(t), ry * Math.Cos(t));
            return (cosPhi * x - sinPhi * y, sinPhi * x + cosPhi * y);
        }

        var at = theta1;
        for (var index = 0; index < count; index++)
        {
            var a = On(at);
            var b = index == count - 1 ? p1 : On(at + step);
            var da = Tangent(at);
            var db = Tangent(at + step);
            segments.Add(new TempoSegment.Cubic(
                a.X + (k * da.X), a.Y + (k * da.Y), b.X - (k * db.X), b.Y - (k * db.Y), b.X, b.Y));
            at += step;
        }
    }

    /// <summary>Reads numbers the way SVG writes them: "5.6.6" is two numbers and "4-5.5" is two more.</summary>
    private struct Scanner
    {
        private readonly string _text;
        private int _index;

        public Scanner(string text)
        {
            _text = text;
            _index = 0;
        }

        public char? Peek() => _index < _text.Length ? _text[_index] : null;

        public void Advance() => _index++;

        public static bool IsCommand(char c) => char.ToLowerInvariant(c) is 'm' or 'l' or 'h' or 'v' or 'c' or 's' or 'q' or 't' or 'a' or 'z';

        public void SkipSeparators()
        {
            while (Peek() is { } b && (b == ' ' || b == ',' || b == '\n' || b == '\t' || b == '\r')) Advance();
        }

        public bool? Flag()
        {
            SkipSeparators();
            if (Peek() is not { } b || (b != '0' && b != '1')) return null;
            Advance();
            return b == '1';
        }

        public double? Number()
        {
            SkipSeparators();
            var begin = _index;
            if (Peek() is { } sign && (sign == '-' || sign == '+')) Advance();
            var digits = false;
            var dot = false;
            while (Peek() is { } b)
            {
                if (b is >= '0' and <= '9')
                {
                    digits = true;
                }
                else if (b == '.' && !dot)
                {
                    dot = true;
                }
                else
                {
                    break;
                }
                Advance();
            }

            if (digits && Peek() is { } e && (e == 'e' || e == 'E'))
            {
                Advance();
                if (Peek() is { } s && (s == '-' || s == '+')) Advance();
                while (Peek() is { } d && d is >= '0' and <= '9') Advance();
            }

            if (digits && double.TryParse(
                    _text[begin.._index], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                return value;
            }

            _index = begin;
            return null;
        }
    }
}
