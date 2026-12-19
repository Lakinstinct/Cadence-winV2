using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Mark;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using Windows.Foundation;

namespace Cadence.UI.DesignSystem;

/// <summary>
/// Draws one frame of the mark from <see cref="MarkDrawing"/>, the same model the tray rasteriser reads. The drawing is
/// in the 18 pt status-item space and the view scales it to whatever size it is given, so the tray icon, the on-screen
/// overlay and a 4x capture all come from one set of numbers.
/// </summary>
public sealed class MarkView : Grid
{
    private readonly Canvas _canvas = new();
    private double _pixelSize = CadenceMarkTokens.Side;

    public MarkView()
    {
        _canvas.IsHitTestVisible = false;
        Children.Add(_canvas);
        Width = _pixelSize;
        Height = _pixelSize;
    }

    /// <summary>The drawing currently shown. Null draws nothing, which is what a hidden mark looks like.</summary>
    public MarkDrawing? Drawing { get; private set; }

    /// <summary>The side of the square the mark is drawn in, in device-independent pixels.</summary>
    public double PixelSize
    {
        get => _pixelSize;
        set
        {
            _pixelSize = value;
            Width = value;
            Height = value;
            Show(Drawing);
        }
    }

    public void Show(MarkDrawing? drawing)
    {
        Drawing = drawing;
        _canvas.Children.Clear();
        if (drawing is null) return;

        _canvas.Width = CadenceMarkTokens.Side;
        _canvas.Height = CadenceMarkTokens.Side;
        var scale = _pixelSize / CadenceMarkTokens.Side;
        _canvas.RenderTransform = new ScaleTransform { ScaleX = scale, ScaleY = scale };

        // The order the Mac draws in: water, ring, accents, disc, centre.
        if (drawing.WaterPart is { } water) _canvas.Children.Add(Water(water, drawing.Lift));
        if (drawing.RingPart is { } ring) _canvas.Children.Add(ArcPath(ring));
        foreach (var accent in drawing.Accents) _canvas.Children.Add(ArcPath(accent));
        foreach (var disc in drawing.Discs) _canvas.Children.Add(Disc(disc));
        if (drawing.CentrePart is { } centre) _canvas.Children.Add(ArcPath(centre));
    }

    private static Path ArcPath(MarkDrawing.Ring ring)
    {
        var arc = MarkGeometry.ArcFor(ring.CentreX, ring.CentreY, ring.Radius, ring.FromDegrees, ring.ToDegrees);
        var figure = new PathFigure { StartPoint = ToPoint(arc.Start), IsClosed = arc.IsFullCircle, IsFilled = false };
        if (arc.IsFullCircle)
        {
            // Two half turns, because one arc that ends where it started draws nothing.
            figure.Segments.Add(HalfTurn(ring, 180));
            figure.Segments.Add(HalfTurn(ring, 360));
        }
        else
        {
            figure.Segments.Add(new ArcSegment
            {
                Size = new Size(ring.Radius, ring.Radius),
                SweepDirection = SweepDirection.Clockwise,
                IsLargeArc = arc.IsLargeArc,
                Point = ToPoint(arc.End),
            });
        }

        var path = new Path
        {
            Data = new PathGeometry { Figures = { figure } },
            Stroke = new SolidColorBrush(CadenceTheme.ToColour(ring.Colour)),
            StrokeThickness = ring.Width,
            StrokeLineJoin = PenLineJoin.Round,
            // A solid ring has round ends; a dashed one has square ends, so a dash never grows a bump on its end.
            StrokeStartLineCap = ring.Dash is null ? PenLineCap.Round : PenLineCap.Flat,
            StrokeEndLineCap = ring.Dash is null ? PenLineCap.Round : PenLineCap.Flat,
            StrokeDashCap = PenLineCap.Round,
            Opacity = Math.Clamp(ring.Opacity, 0, 1),
            Fill = null,
            Width = CadenceMarkTokens.Side,
            Height = CadenceMarkTokens.Side,
            Stretch = Stretch.None,
        };
        return path.WithDashes(ring.Dash, ring.Width);
    }

    private static ArcSegment HalfTurn(MarkDrawing.Ring ring, double toDegrees) => new()
    {
        Size = new Size(ring.Radius, ring.Radius),
        SweepDirection = SweepDirection.Clockwise,
        IsLargeArc = true,
        Point = ToPoint(MarkGeometry.OnCircle(ring.CentreX, ring.CentreY, ring.Radius, toDegrees)),
    };

    private static Path Water(MarkDrawing.Water water, double lift)
    {
        var colour = lift == 1 ? water.Colour : water.Colour.Lifted(lift);
        var top = Math.Clamp(water.TopY, 0, CadenceMarkTokens.Side);
        return new Path
        {
            Data = new EllipseGeometry
            {
                Center = new Point(water.CentreX, water.CentreY),
                RadiusX = water.Radius,
                RadiusY = water.Radius,
            },
            Fill = new SolidColorBrush(CadenceTheme.ToColour(colour)),
            Opacity = Math.Clamp(water.Opacity, 0, 1),
            // The Mac clips the water circle at the level's line; a rectangle clip does the same thing here.
            Clip = new RectangleGeometry { Rect = new Rect(0, top, CadenceMarkTokens.Side, CadenceMarkTokens.Side - top) },
            Width = CadenceMarkTokens.Side,
            Height = CadenceMarkTokens.Side,
            Stretch = Stretch.None,
        };
    }

    private static Path Disc(MarkDrawing.Disc disc)
    {
        // Even-odd fill turns the cut shapes into holes, so the disc shows the bar through them instead of painting a
        // guessed background colour over it.
        var group = new GeometryGroup { FillRule = FillRule.EvenOdd };
        group.Children.Add(new EllipseGeometry
        {
            Center = new Point(disc.CentreX, disc.CentreY),
            RadiusX = disc.Radius,
            RadiusY = disc.Radius,
        });

        switch (disc.Cut)
        {
            case MarkForm.SolidCut.Hollow:
            {
                // A hollow cut is the cut ring itself: remove an annulus and the disc keeps its centre.
                var outer = CadenceMarkTokens.HollowCutRadius + (CadenceMarkTokens.HollowCutStroke / 2);
                var inner = CadenceMarkTokens.HollowCutRadius - (CadenceMarkTokens.HollowCutStroke / 2);
                group.Children.Add(new EllipseGeometry { Center = new Point(disc.CentreX, disc.CentreY), RadiusX = outer, RadiusY = outer });
                group.Children.Add(new EllipseGeometry { Center = new Point(disc.CentreX, disc.CentreY), RadiusX = inner, RadiusY = inner });
                break;
            }
            case MarkForm.SolidCut.Bang:
            {
                var (x, y, width, height) = CadenceMarkTokens.BangBar;
                group.Children.Add(RoundedBar(x, y, width, height, CadenceMarkTokens.BangBarCorner));
                var (dotX, dotY) = CadenceMarkTokens.BangDot;
                group.Children.Add(new EllipseGeometry
                {
                    Center = new Point(dotX, dotY),
                    RadiusX = CadenceMarkTokens.BangDotRadius,
                    RadiusY = CadenceMarkTokens.BangDotRadius,
                });
                break;
            }
        }

        return new Path
        {
            Data = group,
            Fill = new SolidColorBrush(CadenceTheme.ToColour(disc.Colour)),
            Width = CadenceMarkTokens.Side,
            Height = CadenceMarkTokens.Side,
            Stretch = Stretch.None,
        };
    }

    /// <summary>The "!" bar, built from the corner points the tested maths returns, so no rounded-rectangle geometry type is needed.</summary>
    private static PathGeometry RoundedBar(double x, double y, double width, double height, double corner)
    {
        var points = MarkGeometry.RoundedRectangle(x, y, width, height, corner);
        var radius = Math.Min(corner, Math.Min(width, height) / 2);
        var figure = new PathFigure { StartPoint = ToPoint(points[0]), IsClosed = true, IsFilled = true };
        for (var i = 1; i < points.Count; i++)
        {
            figure.Segments.Add(new ArcSegment
            {
                Size = new Size(radius, radius),
                SweepDirection = SweepDirection.Clockwise,
                IsLargeArc = false,
                Point = ToPoint(points[i]),
            });
        }
        return new PathGeometry { Figures = { figure } };
    }

    private static Point ToPoint(MarkGeometry.Point point) => new(point.X, point.Y);
}

internal static class RingPathExtensions
{
    /// <summary>
    /// WinUI measures dash lengths in multiples of the stroke width, while the tokens are in points, so the pattern is
    /// divided by the width here. This is the only place the two units meet.
    /// </summary>
    public static Path WithDashes(this Path path, IReadOnlyList<double>? dash, double width)
    {
        if (dash is not { Count: >= 2 } || width <= 0) return path;
        var collection = new DoubleCollection();
        foreach (var length in dash) collection.Add(length / width);
        path.StrokeDashArray = collection;
        return path;
    }
}
