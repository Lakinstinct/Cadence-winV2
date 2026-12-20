using System.Globalization;

namespace Cadence.DesignSystem.Icons;

/// <summary>One drawing instruction, with every coordinate absolute.</summary>
public abstract record PathCommand
{
    public sealed record MoveTo(double X, double Y) : PathCommand;
    public sealed record LineTo(double X, double Y) : PathCommand;
    public sealed record HorizontalTo(double X) : PathCommand;
    public sealed record VerticalTo(double Y) : PathCommand;
    public sealed record CubicTo(double X1, double Y1, double X2, double Y2, double X, double Y) : PathCommand;
    public sealed record ArcTo(double RadiusX, double RadiusY, double Rotation, bool LargeArc, bool Sweep, double X, double Y) : PathCommand;
    public sealed record Close : PathCommand;
}

/// <summary>
/// Reads the path mini-language the icon set is drawn in, and nothing more: M, L, H, V, C, A and Z, absolute or relative.
/// It exists so the glyphs can be drawn as SVG, reviewed as pictures, and still become native geometry without a second
/// hand-written copy of the shapes. Anything outside that subset throws, so a future icon that needs more syntax is
/// noticed rather than silently half drawn.
/// </summary>
public static class SvgPath
{
    public static IReadOnlyList<PathCommand> Parse(string data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var commands = new List<PathCommand>();
        var i = 0;
        double x = 0, y = 0, startX = 0, startY = 0;
        double controlX = 0, controlY = 0;
        var previous = ' ';
        var command = ' ';

        while (i < data.Length)
        {
            SkipSeparators(data, ref i);
            if (i >= data.Length) break;

            if (char.IsLetter(data[i]))
            {
                command = data[i];
                i++;
                if (command is 'Z' or 'z')
                {
                    commands.Add(new PathCommand.Close());
                    x = startX;
                    y = startY;
                    previous = 'Z';
                    continue;
                }
            }

            var relative = char.IsLower(command);
            var absolute = char.ToUpperInvariant(command);
            previous = absolute;
            switch (absolute)
            {
                case 'M':
                {
                    var (nx, ny) = Pair(data, ref i);
                    x = relative ? x + nx : nx;
                    y = relative ? y + ny : ny;
                    startX = x;
                    startY = y;
                    commands.Add(new PathCommand.MoveTo(x, y));
                    // A moveto's following pairs are implicit linetos, which the set does not use but the syntax allows.
                    command = relative ? 'l' : 'L';
                    break;
                }
                case 'L':
                {
                    var (nx, ny) = Pair(data, ref i);
                    x = relative ? x + nx : nx;
                    y = relative ? y + ny : ny;
                    commands.Add(new PathCommand.LineTo(x, y));
                    break;
                }
                case 'H':
                {
                    var nx = Number(data, ref i);
                    x = relative ? x + nx : nx;
                    commands.Add(new PathCommand.HorizontalTo(x));
                    break;
                }
                case 'V':
                {
                    var ny = Number(data, ref i);
                    y = relative ? y + ny : ny;
                    commands.Add(new PathCommand.VerticalTo(y));
                    break;
                }
                case 'C':
                {
                    var (x1, y1) = Pair(data, ref i);
                    var (x2, y2) = Pair(data, ref i);
                    var (nx, ny) = Pair(data, ref i);
                    if (relative)
                    {
                        x1 += x; y1 += y; x2 += x; y2 += y; nx += x; ny += y;
                    }
                    x = nx; y = ny;
                    controlX = x2; controlY = y2;
                    commands.Add(new PathCommand.CubicTo(x1, y1, x2, y2, x, y));
                    break;
                }
                case 'S':
                {
                    // The first control point is the previous curve's second control point, mirrored through the current point.
                    var reflectedX = previous is 'C' or 'S' ? (2 * x) - controlX : x;
                    var reflectedY = previous is 'C' or 'S' ? (2 * y) - controlY : y;
                    var (x2, y2) = Pair(data, ref i);
                    var (nx, ny) = Pair(data, ref i);
                    if (relative) { x2 += x; y2 += y; nx += x; ny += y; }
                    x = nx; y = ny;
                    controlX = x2; controlY = y2;
                    // A smooth curve is a cubic whose first control point is the mirrored one, so it is stored as that
                    // cubic: the renderers never have to carry curve history.
                    commands.Add(new PathCommand.CubicTo(reflectedX, reflectedY, x2, y2, x, y));
                    break;
                }
                case 'A':
                {
                    var (rx, ry) = Pair(data, ref i);
                    var rotation = Number(data, ref i);
                    var large = Number(data, ref i);
                    var sweep = Number(data, ref i);
                    var (nx, ny) = Pair(data, ref i);
                    x = relative ? x + nx : nx;
                    y = relative ? y + ny : ny;
                    commands.Add(new PathCommand.ArcTo(rx, ry, rotation, large != 0, sweep != 0, x, y));
                    break;
                }
                default:
                    throw new FormatException($"Unsupported path command '{command}' in \"{data}\".");
            }
        }
        return commands;
    }

    private static void SkipSeparators(string data, ref int i)
    {
        while (i < data.Length && (char.IsWhiteSpace(data[i]) || data[i] == ',')) i++;
    }

    private static (double X, double Y) Pair(string data, ref int i)
    {
        var x = Number(data, ref i);
        var y = Number(data, ref i);
        return (x, y);
    }

    private static double Number(string data, ref int i)
    {
        SkipSeparators(data, ref i);
        var start = i;
        if (i < data.Length && (data[i] == '-' || data[i] == '+')) i++;
        while (i < data.Length && (char.IsDigit(data[i]) || data[i] == '.')) i++;
        if (i < data.Length && (data[i] == 'e' || data[i] == 'E'))
        {
            i++;
            if (i < data.Length && (data[i] == '-' || data[i] == '+')) i++;
            while (i < data.Length && char.IsDigit(data[i])) i++;
        }
        if (i == start) throw new FormatException($"Expected a number at {start} in \"{data}\".");
        var text = data[start..i];
        return double.Parse(text, CultureInfo.InvariantCulture);
    }
}
