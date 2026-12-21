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

/// <summary>
/// Pins that a path with two subpaths is drawn as two marks. It was not: stroking joined the end of the first subpath to
/// the start of the second, which drew a line between the two closed eyes of a sleeping pose, a diagonal stripe across a
/// party hat and a diagonal stitch across a blanket - marks the Mac never draws.
/// </summary>
public class TempoInkSubpathTests
{
    private static (int R, int G, int B, int A) At(PathCanvas canvas, int x, int y)
    {
        var pixels = canvas.ToBgra();
        var at = ((y * 144) + x) * 4;
        return (pixels[at + 2], pixels[at + 1], pixels[at], pixels[at + 3]);
    }

    [Fact]
    public void A_stroke_with_two_subpaths_leaves_the_gap_between_them_empty()
    {
        var canvas = new PathCanvas(144, 168, Rgba.FromHex("#FFFFFF"));
        var ink = new TempoInk(canvas);
        // Two horizontal dashes ten units apart, at the same height.
        ink.Stroke("M10 50h10M40 50h10", Rgba.FromHex("#000000"), 3, round: true);

        // Unit 10 to 20 is canvas x 33.6 to 43.2, unit 40 to 50 is 62.4 to 72, and unit 50 is canvas y 83.5.
        // The stroke is 3 units wide, which at 0.96 points to the unit is a 2.88 point diameter: it spans y 82.08 to
        // 84.96, so row 84 is covered from 84 to 84.96, 96 per cent of it. This assertion used to read 0 - fully black - which was the fault rather than the drawing: a stroke is
        // drawn as overlapping dots and their fringes were added up, so a pixel at the edge of the stroke collected
        // several partial coverages and came out opaque. The Mac's own coverage rule leaves this pixel at 96 per cent,
        // which is 255 x 0.04 = 10 against the 11 measured, so a dark grey is the correct reading and black was the
        // over-coverage.
        Assert.InRange(At(canvas, 38, 84).R, 1, 25);
        Assert.InRange(At(canvas, 67, 84).R, 1, 25);
        // Between them: nothing, which is what a gap looks like.
        Assert.Equal(255, At(canvas, 52, 84).R);
    }

    [Fact]
    public void A_fill_with_two_subpaths_fills_two_shapes()
    {
        var canvas = new PathCanvas(144, 168, Rgba.FromHex("#FFFFFF"));
        var ink = new TempoInk(canvas);
        ink.Fill("M10 40h10v10h-10zM40 40h10v10h-10z", Rgba.FromHex("#000000"));

        Assert.Equal(0, At(canvas, 38, 78).R);
        Assert.Equal(0, At(canvas, 67, 78).R);
        Assert.Equal(255, At(canvas, 52, 78).R);
    }
}
