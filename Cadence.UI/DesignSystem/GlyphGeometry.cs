using Cadence.DesignSystem.Icons;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Cadence.UI.DesignSystem;

/// <summary>
/// Turns the icon set's path strings into native geometry. The strings are parsed once, in Cadence.DesignSystem, and
/// tested there; this file only walks the parsed commands into WinUI figures, so there is no second path parser and no
/// second copy of any shape.
/// </summary>
public static class GlyphGeometry
{
    /// <summary>One geometry holding every path of a glyph, ready for a filled or stroked <see cref="Microsoft.UI.Xaml.Shapes.Path"/>.</summary>
    public static PathGeometry ToGeometry(IEnumerable<string> paths)
    {
        var geometry = new PathGeometry();
        foreach (var data in paths)
        {
            foreach (var figure in ToFigures(SvgPath.Parse(data)))
            {
                geometry.Figures.Add(figure);
            }
        }
        return geometry;
    }

    public static IEnumerable<PathFigure> ToFigures(IReadOnlyList<PathCommand> commands)
    {
        PathFigure? figure = null;
        foreach (var command in commands)
        {
            switch (command)
            {
                case PathCommand.MoveTo move:
                    if (figure is not null) yield return figure;
                    figure = new PathFigure { StartPoint = new Point(move.X, move.Y), IsClosed = false, IsFilled = false };
                    break;
                case PathCommand.LineTo line:
                    figure?.Segments.Add(new LineSegment { Point = new Point(line.X, line.Y) });
                    break;
                case PathCommand.HorizontalTo horizontal:
                    figure?.Segments.Add(new LineSegment { Point = new Point(horizontal.X, figure!.StartPoint.Y) });
                    break;
                case PathCommand.VerticalTo vertical:
                    figure?.Segments.Add(new LineSegment { Point = new Point(figure!.StartPoint.X, vertical.Y) });
                    break;
                case PathCommand.CubicTo cubic:
                    figure?.Segments.Add(new BezierSegment
                    {
                        Point1 = new Point(cubic.X1, cubic.Y1),
                        Point2 = new Point(cubic.X2, cubic.Y2),
                        Point3 = new Point(cubic.X, cubic.Y),
                    });
                    break;
                case PathCommand.ArcTo arc:
                    figure?.Segments.Add(new ArcSegment
                    {
                        Size = new Size(arc.RadiusX, arc.RadiusY),
                        RotationAngle = arc.Rotation,
                        IsLargeArc = arc.LargeArc,
                        SweepDirection = arc.Sweep ? SweepDirection.Clockwise : SweepDirection.Counterclockwise,
                        Point = new Point(arc.X, arc.Y),
                    });
                    break;
                case PathCommand.Close:
                    if (figure is not null) figure.IsClosed = true;
                    break;
            }
        }
        if (figure is not null) yield return figure;
    }
}
