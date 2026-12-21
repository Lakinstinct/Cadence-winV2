using Cadence.DesignSystem.Geometry;

namespace Cadence.DesignSystem.Panel;

/// <summary>Which edge of the screen the taskbar is on, which is the edge the tray icon sits against.</summary>
public enum TaskbarEdge
{
    Bottom,
    Top,
    Left,
    Right,
}

/// <summary>A rectangle in screen pixels, with the origin at the top left of the virtual screen.</summary>
public readonly record struct ScreenRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;
    public double Bottom => Y + Height;
}

/// <summary>
/// Where the panel opens, given the tray icon it hangs off and the screen it must stay on. The Mac anchors its panel to
/// the menu-bar item: the panel's right edge on the item's right edge, a small gap below the bar. This is the same rule
/// turned to whichever edge the taskbar is on, and then clamped into the work area so the panel is never off-screen.
/// Pure arithmetic, so every edge and every clamp is tested without a window.
/// </summary>
public static class PanelPlacement
{
    /// <summary>The gap between the tray icon and the panel, the space the Mac leaves under its menu bar.</summary>
    public const double Gap = CadenceSpace.S4;

    /// <summary>
    /// The panel's rectangle. <paramref name="anchor"/> is the tray icon, <paramref name="workArea"/> the screen minus the
    /// taskbar. The panel hangs above a bottom taskbar and below a top one, and to the side of a vertical one; along the
    /// taskbar's edge it is aligned by its trailing edge, as the Mac aligns to the right edge of its status item.
    /// </summary>
    public static ScreenRect Place(ScreenRect anchor, ScreenRect workArea, double width, double height, TaskbarEdge edge)
    {
        var x = edge switch
        {
            TaskbarEdge.Bottom or TaskbarEdge.Top => anchor.Right - width,
            TaskbarEdge.Left => anchor.Right + Gap,
            TaskbarEdge.Right => anchor.X - Gap - width,
            _ => throw new ArgumentOutOfRangeException(nameof(edge)),
        };

        var y = edge switch
        {
            TaskbarEdge.Bottom => anchor.Y - Gap - height,
            TaskbarEdge.Top => anchor.Bottom + Gap,
            TaskbarEdge.Left or TaskbarEdge.Right => anchor.Y,
            _ => throw new ArgumentOutOfRangeException(nameof(edge)),
        };

        return new ScreenRect(Clamp(x, workArea.X, workArea.Right - width), Clamp(y, workArea.Y, workArea.Bottom - height), width, height);
    }

    /// <summary>
    /// The clamp. A panel wider or taller than the work area cannot be both inside it and the size it is, so it is put at
    /// the work area's own edge rather than pushed off it - the size is the panel's, the position is the screen's.
    /// </summary>
    private static double Clamp(double value, double low, double high) => high < low ? low : Math.Clamp(value, low, high);
}
