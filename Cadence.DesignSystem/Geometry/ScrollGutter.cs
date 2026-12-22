namespace Cadence.DesignSystem.Geometry;

/// <summary>
/// The scroll bar's width, reserved in every section whether it scrolls or not, so switching sections never moves the content
/// edge (the Mac's <c>Window/WindowRoot.swift</c> lines 147-155, docs/SPEC.md, Geometry).
///
/// The Mac asks AppKit whether scroll bars always show and reserves their width when they do, because an overlay bar takes no
/// room. Windows has the same split: with "Automatically hide scroll bars" on, the bar floats over the content; with it off, it
/// takes a column, and a section that scrolls would then be narrower than one that does not.
/// </summary>
public static class ScrollGutter
{
    /// <summary>The column a scroll bar takes at 100% scale when it is not auto-hidden.</summary>
    public const double SystemWidth = 17;

    /// <summary>
    /// How much width a section must keep free. Zero while scroll bars are auto-hidden; the bar's own width once they are not,
    /// scaled to the display the window is on.
    /// </summary>
    public static double Width(bool autoHideScrollBars, double rasterizationScale)
        => autoHideScrollBars ? 0 : SystemWidth * (rasterizationScale > 0 ? rasterizationScale : 1);
}
