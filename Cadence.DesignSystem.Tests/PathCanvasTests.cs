using Cadence.Capture;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Tempo;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Pins the path rasteriser the pose comparison rests on. If this is wrong, every pose mismatch after it is meaningless,
/// so the checks are geometric: a rectangle covers exactly its own pixels, a circle covers about its own area, and a hole
/// wound the other way stays empty under the nonzero rule.
/// </summary>
public class PathCanvasTests
{
    private static readonly Rgba White = Rgba.FromHex("#FFFFFF");
    private static readonly Rgba Ink = Rgba.FromHex("#000000");

    private static (int R, int G, int B, int A) At(PathCanvas canvas, int x, int y)
    {
        var pixels = canvas.ToBgra();
        var at = ((y * 144) + x) * 4;
        return (pixels[at + 2], pixels[at + 1], pixels[at + 0], pixels[at + 3]);
    }

    [Fact]
    public void TheSheetIsOneHundredAndFortyFourByOneHundredAndSixtyEight()
    {
        // The Mac's own reference images are that size: a 96-point drawing with 24 points of margin all round.
        var canvas = new PathCanvas(144, 168, White);
        Assert.Equal(1.0, canvas.Scale, 6);
        // The drawing's top-left corner in its own units lands where the margin says.
        var corner = canvas.Map(0, -12);
        Assert.Equal(24, corner.X, 6);
        Assert.Equal(24, corner.Y, 6);
        var far = canvas.Map(100, 112);
        Assert.Equal(120, far.X, 6);
        Assert.Equal(24 + (124 * 0.96), far.Y, 6);
    }

    [Fact]
    public void ARectangleCoversItsOwnPixelsAndNothingElse()
    {
        var canvas = new PathCanvas(144, 168, White);
        canvas.FillRect(0, -12, 100, 124, Ink);

        var inside = At(canvas, 72, 84);
        Assert.Equal(0, inside.R);
        Assert.Equal(0, inside.G);
        Assert.Equal(0, inside.B);

        var outside = At(canvas, 10, 10);
        Assert.Equal(255, outside.R);
        Assert.Equal(255, outside.G);
        Assert.Equal(255, outside.B);
    }

    [Fact]
    public void ACircleCoversAboutItsOwnArea()
    {
        var canvas = new PathCanvas(144, 168, White);
        const double radius = 20; // in drawing units
        canvas.FillCircle(50, 58, radius, Ink);

        var pixels = canvas.ToBgra();
        var covered = 0;
        for (var i = 0; i < pixels.Length; i += 4)
        {
            if (pixels[i + 2] < 128) covered++;
        }

        // 20 drawing units is 20 * 0.96 pixels of radius on this sheet.
        var expected = Math.PI * Math.Pow(radius * 0.96, 2);
        Assert.InRange(covered, expected * 0.97, expected * 1.03);
    }

    [Fact]
    public void AHoleWoundTheOtherWayStaysEmpty()
    {
        var canvas = new PathCanvas(144, 168, White);
        // An outer square clockwise, an inner one anticlockwise: the nonzero rule leaves the middle alone.
        IReadOnlyList<TempoSegment> path =
        [
            new TempoSegment.Move(0, -12),
            new TempoSegment.Line(100, -12),
            new TempoSegment.Line(100, 112),
            new TempoSegment.Line(0, 112),
            new TempoSegment.Close(),
            new TempoSegment.Move(25, 13),
            new TempoSegment.Line(25, 87),
            new TempoSegment.Line(75, 87),
            new TempoSegment.Line(75, 13),
            new TempoSegment.Close(),
        ];
        canvas.Fill(path, Ink);

        var middle = At(canvas, 72, 84);
        Assert.Equal(255, middle.R);
        var ring = At(canvas, 30, 84);
        Assert.Equal(0, ring.R);
    }
}
