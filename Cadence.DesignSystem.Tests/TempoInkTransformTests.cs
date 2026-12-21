using Cadence.Capture;
using Cadence.DesignSystem.Colour;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Pins the transforms <see cref="TempoInk"/> puts on the canvas, because they are what places a turned pose.
///
/// These exist because a turn was composed the wrong way round and rotated every tilted pose about the drawing's origin
/// instead of about its feet. The comparison against the Mac's references caught it - all six measured poses with a tilt
/// were among the seven that differed most - but a check that names the invariant would have caught it before a run.
/// </summary>
public class TempoInkTransformTests
{
    private static TempoInk Ink() => new(new PathCanvas(144, 168, new Rgba(0, 0, 0, 0)));

    private static void Same((double X, double Y) expected, (double X, double Y) actual)
    {
        Assert.Equal(expected.X, actual.X, 6);
        Assert.Equal(expected.Y, actual.Y, 6);
    }

    [Fact]
    public void A_turn_leaves_the_point_it_turns_about_where_it_was()
    {
        var ink = Ink();
        var pivot = (X: 50.0, Y: 100.0);
        Same(ink.Map(pivot.X, pivot.Y), ink.Rotated(7, pivot).Map(pivot.X, pivot.Y));
        Same(ink.Map(pivot.X, pivot.Y), ink.Rotated(-9, pivot).Map(pivot.X, pivot.Y));
    }

    [Fact]
    public void A_turn_takes_a_point_ten_units_right_of_its_origin_ten_units_down()
    {
        // The drawing's y runs down, so a quarter turn clockwise takes (right) to (down).
        var ink = Ink();
        var pivot = (X: 50.0, Y: 50.0);
        var turned = ink.Rotated(90, pivot).Map(pivot.X + 10, pivot.Y);
        Same(ink.Map(pivot.X, pivot.Y + 10), turned);
    }

    [Fact]
    public void A_turn_composes_with_a_turn_already_carried()
    {
        // Two quarter turns are a half turn, whatever the ink was already carrying.
        var ink = Ink().Translated(12, -7);
        var twice = ink.Rotated(90, (50, 50)).Rotated(90, (50, 50));
        var half = ink.Rotated(180, (50, 50));
        Same(half.Map(80, 20), twice.Map(80, 20));
    }

    [Fact]
    public void A_scale_leaves_the_point_it_scales_about_where_it_was()
    {
        var ink = Ink();
        var pivot = (X: 30.0, Y: 70.0);
        Same(ink.Map(pivot.X, pivot.Y), ink.Scaled(2, 2, pivot).Map(pivot.X, pivot.Y));
        // Five units right of the origin becomes ten, and five units up becomes ten.
        Same(ink.Map(pivot.X + 10, pivot.Y), ink.Scaled(2, 2, pivot).Map(pivot.X + 5, pivot.Y));
        Same(ink.Map(pivot.X, pivot.Y - 10), ink.Scaled(2, 2, pivot).Map(pivot.X, pivot.Y - 5));
    }

    [Fact]
    public void A_turn_about_a_point_inside_a_change_keeps_that_point_still()
    {
        // The shape the renderer uses for a lying pose: a change about a point, whose own transform turns about it too.
        var ink = Ink();
        var centre = (X: 50.0, Y: 58.0);
        Same(ink.Map(centre.X, centre.Y), ink.Around(centre, inner => inner.RotatedAbout(-80)).Map(centre.X, centre.Y));
    }

    [Fact]
    public void A_change_about_a_point_takes_its_shift_after_its_turn()
    {
        // The lying pose moves the frame two units left and ten down and then turns it eighty degrees, both inside a frame
        // anchored at the glass's centre. A point is turned first and shifted after, so the centre itself lands at
        // centre + (-2, 10).
        var ink = Ink();
        var centre = (X: 50.0, Y: 58.0);
        var laid = ink.Around(centre, inner => inner.Translated(-2, 10).RotatedAbout(-80));
        Same(ink.Map(centre.X - 2, centre.Y + 10), laid.Map(centre.X, centre.Y));
    }

    [Fact]
    public void An_untouched_ink_maps_the_view_box_as_the_canvas_does()
    {
        var ink = Ink();
        // The drawing is 96 points wide with 24 points of margin: unit 0 is 24 points in, unit 100 is 120, and the view
        // box's own top, unit -12, is the top of the frame.
        Assert.Equal(24.0, ink.Map(0, 0).X, 6);
        Assert.Equal(120.0, ink.Map(100, 0).X, 6);
        Assert.Equal(24.0, ink.Map(0, -12).Y, 6);
        Assert.Equal(24 + (124 * 0.96), ink.Map(0, 112).Y, 6);
    }
}
