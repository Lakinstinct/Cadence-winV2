using Cadence.Capture;
using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Mark;
using Xunit;

namespace Cadence.DesignSystem.Tests;

public class MarkRasteriserTests
{
    private static byte Alpha(byte[] bgra, int size, int x, int y) => bgra[(((y * size) + x) * 4) + 3];

    [Fact]
    public void AnEmptyDrawingIsFullyTransparent()
    {
        var pixels = MarkRasteriser.ToBgra(new MarkDrawing(), 32);
        Assert.All(pixels, value => Assert.Equal(0, value));
    }

    [Fact]
    public void TheRingCoversItsOwnRadiusAndNotTheCentre()
    {
        // A ring with no water under it, so the middle of the drawing is empty and only the stroke carries ink.
        var form = MarkForm.ForState(DayState.InRhythm, 0.5, false, false) with { WaterLevel = null };
        var drawing = MarkDrawing.Of(form, MarkDrawing.DarkBar);
        const int size = 72;
        var pixels = MarkRasteriser.ToBgra(drawing, size);
        // The centre of the ring is empty in an unsealed state, so the middle stays clear.
        Assert.Equal(0, Alpha(pixels, size, size / 2, size / 2));
        // Somewhere on the ring's stroke there is ink.
        var ringY = (int)(CadenceMarkTokens.CentreY - CadenceMarkTokens.RingRadius) * size / (int)CadenceMarkTokens.Side;
        Assert.True(Alpha(pixels, size, size / 2, ringY) > 0, "the ring should cover the top of its circle");
    }

    [Fact]
    public void WaterIsClippedAtItsLevel()
    {
        var form = MarkForm.ForState(DayState.InRhythm, 0.5, false, false);
        var drawing = MarkDrawing.Of(form, MarkDrawing.DarkBar);
        const int size = 72;
        var pixels = MarkRasteriser.ToBgra(drawing, size);
        var midY = size / 2;
        var aboveWater = (int)(CadenceMarkTokens.CentreY - 3) * size / (int)CadenceMarkTokens.Side;
        Assert.Equal(0, Alpha(pixels, size, size / 2, aboveWater));
        Assert.True(Alpha(pixels, size, size / 2, midY) > 0, "the water should cover the centre");
    }

    [Fact]
    public void ASealedDiscIsSolidAtItsCentre()
    {
        var drawing = MarkDrawing.Of(MarkForm.ForState(DayState.Sealed, 1, true, false), MarkDrawing.DarkBar);
        const int size = 72;
        var pixels = MarkRasteriser.ToBgra(drawing, size);
        Assert.True(Alpha(pixels, size, size / 2, size / 2) > 0);
    }

    [Fact]
    public void TheOutputIsPremultiplied()
    {
        var drawing = MarkDrawing.Of(MarkForm.ForState(DayState.Sealed, 1, true, false), MarkDrawing.DarkBar);
        var pixels = MarkRasteriser.ToBgra(drawing, 32);
        for (var i = 0; i < pixels.Length; i += 4)
        {
            Assert.True(pixels[i] <= pixels[i + 3], "blue must not exceed alpha in premultiplied pixels");
            Assert.True(pixels[i + 1] <= pixels[i + 3], "green must not exceed alpha");
            Assert.True(pixels[i + 2] <= pixels[i + 3], "red must not exceed alpha");
        }
    }
}
