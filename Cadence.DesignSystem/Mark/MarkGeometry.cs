namespace Cadence.DesignSystem.Mark;

/// <summary>
/// The arc maths both renderers share: a point on a circle for an angle in degrees clockwise from twelve o'clock, y
/// down, which is how the mark's tokens are written. It lives here, in the tested project, so the tray rasteriser and
/// the on-screen view cannot disagree about where an arc starts or whether it is the long way round.
/// </summary>
public static class MarkGeometry
{
    public readonly record struct Point(double X, double Y);

    /// <summary>One arc, as the numbers a renderer needs: where it starts, where it ends, and how it gets there.</summary>
    public readonly record struct Arc(Point Start, Point End, double Radius, bool IsLargeArc, bool IsClockwise, bool IsFullCircle);

    public static Point OnCircle(double centreX, double centreY, double radius, double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return new Point(centreX + radius * Math.Sin(radians), centreY - radius * Math.Cos(radians));
    }

    public static Arc ArcFor(double centreX, double centreY, double radius, double fromDegrees, double toDegrees)
    {
        // A ring whose ends meet is a circle: an arc that returns to its own start draws nothing, so renderers draw a
        // closed circle instead, and this says which case they are in.
        var full = fromDegrees == 0 && toDegrees >= 360;
        var span = toDegrees - fromDegrees;
        return new Arc(
            OnCircle(centreX, centreY, radius, fromDegrees),
            OnCircle(centreX, centreY, radius, toDegrees),
            radius,
            IsLargeArc: !full && span > 180,
            IsClockwise: true,
            IsFullCircle: full);
    }

    /// <summary>A rounded rectangle as corner points, clockwise from the top-left corner's end.</summary>
    public static IReadOnlyList<Point> RoundedRectangle(double x, double y, double width, double height, double corner)
    {
        var r = Math.Min(corner, Math.Min(width, height) / 2);
        return
        [
            new Point(x + r, y),
            new Point(x + width - r, y),
            new Point(x + width, y + r),
            new Point(x + width, y + height - r),
            new Point(x + width - r, y + height),
            new Point(x + r, y + height),
            new Point(x, y + height - r),
            new Point(x, y + r),
        ];
    }
}
