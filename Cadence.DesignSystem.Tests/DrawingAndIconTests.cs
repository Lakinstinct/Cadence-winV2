using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Icons;
using Cadence.DesignSystem.Mark;
using Xunit;

namespace Cadence.DesignSystem.Tests;

public class MarkDrawingTests
{
    [Fact]
    public void EveryStateDrawsSomething_OnBothBars()
    {
        foreach (var state in Enum.GetValues<DayState>())
        {
            foreach (var bar in new[] { MarkDrawing.LightBar, MarkDrawing.DarkBar })
            {
                var form = MarkForm.ForState(state, 0.6, allResolved: false, discreet: false);
                var drawing = MarkDrawing.Of(form, bar);
                var drewSomething = drawing.WaterPart is not null || drawing.RingPart is not null
                    || drawing.CentrePart is not null || drawing.Discs.Count > 0 || drawing.Accents.Count > 0;
                Assert.True(drewSomething, $"{state} on the {bar.Bar} bar drew nothing");
            }
        }
    }

    [Fact]
    public void TheWaterSitsBetweenTheBottomAndTheTopOfItsCircle()
    {
        var centre = CadenceMarkTokens.CentreY;
        var radius = CadenceMarkTokens.WaterRadius;
        Assert.Equal(centre + radius - CadenceMarkTokens.Meniscus, MarkDrawing.WaterTop(0), 6);
        Assert.Equal(centre + radius, MarkDrawing.WaterTop(0) + CadenceMarkTokens.Meniscus, 6);
        Assert.Equal(centre - radius, MarkDrawing.WaterTop(1), 6);
        Assert.Equal(centre, MarkDrawing.WaterTop(0.5), 6);
        // A level outside the range is clamped rather than drawn outside the circle.
        Assert.Equal(MarkDrawing.WaterTop(0), MarkDrawing.WaterTop(-3), 6);
        Assert.Equal(MarkDrawing.WaterTop(1), MarkDrawing.WaterTop(4), 6);
    }

    [Fact]
    public void IncreaseContrastThickensTheRing_AndFillsTheNeutralInk()
    {
        // In rhythm has a plain neutral ring; Planned's ring is painted in its hue, so it would not test the ink.
        var form = MarkForm.ForState(DayState.InRhythm, 0.5, false, false);
        var normal = MarkDrawing.Of(form, MarkDrawing.LightBar);
        var more = MarkDrawing.Of(form, new MarkDrawing.BarStyle(Bar.LightMore, Rgba.FromHex("#121116")));
        Assert.Equal(CadenceMarkTokens.Stroke, normal.RingPart!.Width);
        Assert.Equal(CadenceMarkTokens.StrokeHighContrast, more.RingPart!.Width);
        // A thick ring thickens by its own pair of values.
        var thick = MarkDrawing.Of(MarkForm.ForState(DayState.Planned, 0, false, false), MarkDrawing.LightBar);
        Assert.Equal(CadenceMarkTokens.StrokeThick, thick.RingPart!.Width);
        // A neutral ring is 55% ink normally and full ink under Increase Contrast.
        Assert.Equal(CadenceMarkTokens.NeutralRing, normal.RingPart.Opacity, 6);
        Assert.Equal(1, more.RingPart.Opacity, 6);
    }

    [Fact]
    public void HoverLiftsTheNeutralRing()
    {
        var form = MarkForm.ForState(DayState.InRhythm, 0.5, false, false);
        var still = MarkDrawing.Of(form, MarkDrawing.LightBar);
        var hovered = MarkDrawing.Of(form, MarkDrawing.LightBar, MarkMotionState.Still with { Hover = true });
        Assert.Equal(CadenceMarkTokens.NeutralRing, still.RingPart!.Opacity, 6);
        Assert.Equal(CadenceMarkTokens.NeutralRingHover, hovered.RingPart!.Opacity, 6);
    }

    [Fact]
    public void TheSealGrowsTheDiscFromItsStartingScaleAndOpacity()
    {
        var form = MarkForm.ForState(DayState.Sealed, 1, true, false);
        var start = MarkDrawing.Of(form, MarkDrawing.LightBar, MarkMotionState.Still with { Seal = 0 });
        var end = MarkDrawing.Of(form, MarkDrawing.LightBar, MarkMotionState.Still with { Seal = 1 });
        Assert.Equal(CadenceMarkTokens.DiscRadius * CadenceMarkTokens.SealScale, start.Discs[0].Radius, 6);
        Assert.Equal(CadenceMarkTokens.DiscRadius, end.Discs[0].Radius, 6);
        Assert.Equal(CadenceMarkTokens.SealOpacity, start.BreathOpacity, 6);
        Assert.Equal(1, end.BreathOpacity, 6);
    }

    [Fact]
    public void TheRiseLiftsTheWaterAndFadesItIn()
    {
        var still = MarkMotionState.Still;
        var rising = new MarkMotionState { RiseFrom = 0.2, Rise = 0 };
        var settled = new MarkMotionState { RiseFrom = 0.2, Rise = 1 };
        Assert.Equal(1, still.Lift, 6);
        Assert.Equal(CadenceMarkTokens.LiftStart, rising.Lift, 6);
        Assert.Equal(CadenceMarkTokens.LiftHold, new MarkMotionState { RiseFrom = 0, Rise = CadenceMarkTokens.LiftHoldAt }.Lift, 6);
        Assert.Equal(1, settled.Lift, 6);
        Assert.True(rising.RiseOpacity < settled.RiseOpacity);
    }

    [Fact]
    public void ABreathFallsToTheFloorAndComesBack()
    {
        var still = MarkMotionState.Still;
        var start = still with { Breath = 0 };
        var middle = still with { Breath = 0.5 };
        var end = still with { Breath = 1 };
        Assert.Equal(1, start.BreathOpacity, 6);
        Assert.Equal(CadenceMarkTokens.BreathFloor, middle.BreathOpacity, 6);
        Assert.Equal(1, end.BreathOpacity, 6);
        // The Mac's curve is a cosine, not a triangle: a quarter of the way through a breath the attention part is halfway
        // between full and the floor.
        var quarter = still with { Breath = 0.25 };
        Assert.Equal(CadenceMarkTokens.BreathFloor + (1 - CadenceMarkTokens.BreathFloor) / 2, quarter.BreathOpacity, 6);
    }

    [Fact]
    public void TheAccentsLandOnTheRingInTheRightPlaces()
    {
        var notch = MarkDrawing.Of(MarkForm.ForState(DayState.WrapUpDue, 0.5, false, false), MarkDrawing.LightBar);
        Assert.Single(notch.Accents);
        Assert.Equal(CadenceMarkTokens.Notch, (notch.Accents[0].FromDegrees, notch.Accents[0].ToDegrees));

        var ears = MarkDrawing.Of(MarkForm.ForState(DayState.OnCall, 0.5, false, false), MarkDrawing.LightBar);
        Assert.Equal(2, ears.Accents.Count);
        Assert.Equal(CadenceMarkTokens.EarLeft, (ears.Accents[0].FromDegrees, ears.Accents[0].ToDegrees));
        Assert.Equal(CadenceMarkTokens.EarRight, (ears.Accents[1].FromDegrees, ears.Accents[1].ToDegrees));

        var half = MarkDrawing.Of(MarkForm.ForState(DayState.YesterdayOpen, 0, false, false), MarkDrawing.LightBar);
        Assert.Equal(CadenceMarkTokens.Half, (half.Accents[0].FromDegrees, half.Accents[0].ToDegrees));
        Assert.Null(half.Accents[0].Dash);

        var dashed = MarkDrawing.Of(MarkForm.ForState(DayState.ClosedUnsealed, 0, false, false), MarkDrawing.LightBar);
        Assert.NotNull(dashed.Accents[0].Dash);
    }
}

public class IconSetTests
{
    [Fact]
    public void EveryGlyphTheInterfaceNeedsIsThere()
    {
        Assert.Equal(27, IconSet.All.Count);
        Assert.Equal(27, IconSet.All.Select(g => g.Name).Distinct().Count());
        foreach (var glyph in IconSet.All)
        {
            Assert.Equal(24, glyph.ViewBox);
            Assert.NotEmpty(glyph.Primary);
            // A path may open with a relative moveto, which is as valid as an absolute one.
            Assert.All(glyph.Primary, d => Assert.True(d.Length > 0 && char.ToUpperInvariant(d[0]) == 'M', d));
            Assert.All(glyph.Secondary, d => Assert.True(d.Length > 0 && char.ToUpperInvariant(d[0]) == 'M', d));
        }
    }

    [Fact]
    public void TheNamesAreTheOnesTheMacUses()
    {
        foreach (var name in new[] { "calendar", "challenged", "check", "inbox", "link", "settings", "shipped", "work-done", "xmark" })
        {
            Assert.Equal(name, IconSet.ByName(name).Name);
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => IconSet.ByName("not-a-glyph"));
    }

    [Fact]
    public void TheGlyphsThatCarryASecondToneHaveOne()
    {
        // Hierarchical rendering is the Mac's look; a glyph whose detail matters must not be a single flat shape.
        foreach (var name in new[] { "pr-opened", "doc-written", "inbox", "mentoring", "calendar" })
        {
            Assert.NotEmpty(IconSet.ByName(name).Secondary);
        }
        // The tick and the close are deliberately one tone.
        Assert.Empty(IconSet.ByName("check").Secondary);
        Assert.Empty(IconSet.ByName("xmark").Secondary);
    }
}

public class SvgPathTests
{
    [Fact]
    public void EveryGlyphPathParses_WithNothingUnsupported()
    {
        var total = 0;
        foreach (var glyph in IconSet.All)
        {
            foreach (var data in glyph.Primary.Concat(glyph.Secondary).Concat(glyph.Filled))
            {
                var commands = SvgPath.Parse(data);
                Assert.NotEmpty(commands);
                Assert.IsType<PathCommand.MoveTo>(commands[0]);
                total++;
            }
        }
        Assert.True(total >= 27, $"only {total} paths were checked");
    }

    [Fact]
    public void AbsoluteAndRelativeFormsAgree()
    {
        var absolute = SvgPath.Parse("M4 6L8 10H12V14Z");
        var relative = SvgPath.Parse("m4 6l4 4h4v4z");
        Assert.Equal(absolute.Count, relative.Count);
        for (var i = 0; i < absolute.Count; i++)
        {
            Assert.Equal(absolute[i].GetType(), relative[i].GetType());
        }
        Assert.Equal(new PathCommand.LineTo(8, 10), absolute[1]);
        Assert.Equal(new PathCommand.LineTo(8, 10), relative[1]);
    }

    [Fact]
    public void AnArcKeepsItsRadiiFlagsAndEndPoint()
    {
        var commands = SvgPath.Parse("M6 5.5H18A2.5 2.5 0 0 1 20.5 8V18Z");
        var arc = Assert.IsType<PathCommand.ArcTo>(commands[2]);
        Assert.Equal(2.5, arc.RadiusX);
        Assert.Equal(2.5, arc.RadiusY);
        Assert.False(arc.LargeArc);
        Assert.True(arc.Sweep);
        Assert.Equal(20.5, arc.X);
        Assert.Equal(8, arc.Y);
        Assert.IsType<PathCommand.Close>(commands[^1]);
    }

    [Fact]
    public void NegativeAndDecimalNumbersRead()
    {
        var commands = SvgPath.Parse("M-1.5 2.25L-.5-3");
        Assert.Equal(new PathCommand.MoveTo(-1.5, 2.25), commands[0]);
        Assert.Equal(new PathCommand.LineTo(-0.5, -3), commands[1]);
    }

    [Fact]
    public void ASmoothCurveMirrorsThePreviousControlPoint()
    {
        // Two cubics in a row, then a smooth one: the reflected control point continues the first curve's direction.
        var commands = SvgPath.Parse("M2 12C2 8 4 6 8 6S14 2 18 6");
        var smooth = Assert.IsType<PathCommand.CubicTo>(commands[2]);
        // The previous curve ended at (8,6) with its second control point at (4,6), so the mirror through the current
        // point is (12,6): the smooth curve leaves in the same direction the first one arrived.
        Assert.Equal(12, smooth.X1);
        Assert.Equal(6, smooth.Y1);
        Assert.Equal(14, smooth.X2);
        Assert.Equal(2, smooth.Y2);
        Assert.Equal(18, smooth.X);
        Assert.Equal(6, smooth.Y);
    }

    [Fact]
    public void SomethingOutsideTheSubsetIsRejected()
    {
        Assert.Throws<FormatException>(() => SvgPath.Parse("M4 6Q8 10 12 14"));
    }
}

public class RgbaTests
{
    [Fact]
    public void LiftingBrightensWithoutClippingTheAlpha()
    {
        var lifted = Rgba.FromHex("#804020").Lifted(1.35);
        Assert.Equal(0xAD, lifted.R);
        Assert.Equal(0x56, lifted.G);
        Assert.Equal(0x2B, lifted.B);
        Assert.Equal(255, lifted.A);
    }

    [Fact]
    public void LiftingNeverOverflows()
    {
        var lifted = Rgba.FromHex("#F0F0F0").Lifted(1.35);
        Assert.Equal(255, lifted.R);
    }
}

public class MarkGeometryTests
{
    [Fact]
    public void TwelveOClockIsAboveTheCentre()
    {
        // The plain ring, radius 6.9 around (9,9): the start point the reviewed preview drew is (9, 2.1).
        var start = MarkGeometry.OnCircle(CadenceMarkTokens.CentreX, CadenceMarkTokens.CentreY, CadenceMarkTokens.RingRadius, 0);
        Assert.Equal(9, start.X, 6);
        Assert.Equal(2.1, start.Y, 6);
    }

    [Fact]
    public void ClockwiseFromTwelveGoesRightAndThenDown()
    {
        var right = MarkGeometry.OnCircle(9, 9, 6.9, 90);
        Assert.Equal(15.9, right.X, 6);
        Assert.Equal(9, right.Y, 6);
        var bottom = MarkGeometry.OnCircle(9, 9, 6.9, 180);
        Assert.Equal(9, bottom.X, 6);
        Assert.Equal(15.9, bottom.Y, 6);
    }

    [Fact]
    public void ThePreviewedHalfRingMatchesThisMaths()
    {
        // The half accent runs 180 to 359.9 at radius 6.9; the preview drew "M9 15.9A6.9 6.9 0 0 1 8.988 2.1".
        var arc = MarkGeometry.ArcFor(9, 9, 6.9, CadenceMarkTokens.Half.From, CadenceMarkTokens.Half.To);
        Assert.Equal(9, arc.Start.X, 6);
        Assert.Equal(15.9, arc.Start.Y, 6);
        Assert.Equal(8.988, arc.End.X, 3);
        Assert.Equal(2.1, arc.End.Y, 3);
        Assert.False(arc.IsLargeArc);
        Assert.False(arc.IsFullCircle);
    }

    [Fact]
    public void ARingThatMeetsItselfIsACircleNotAnArc()
    {
        var arc = MarkGeometry.ArcFor(9, 9, 6.9, 0, 360);
        Assert.True(arc.IsFullCircle);
        Assert.False(arc.IsLargeArc);
    }

    [Fact]
    public void AnOpenRingLongerThanHalfTheCircleIsTheLongWayRound()
    {
        // The broken ring runs 72 to 390, which is 318 degrees: it must be drawn the long way round or it would be the
        // 42 degree gap instead of the ring.
        var arc = MarkGeometry.ArcFor(9, 9, 6.9, CadenceMarkTokens.Broken.From, CadenceMarkTokens.Broken.To);
        Assert.True(arc.IsLargeArc);
        Assert.Equal(MarkGeometry.OnCircle(9, 9, 6.9, 72).X, arc.Start.X, 6);
        Assert.Equal(MarkGeometry.OnCircle(9, 9, 6.9, 30).X, arc.End.X, 6);
    }

    [Fact]
    public void ARoundedRectangleKeepsItsCornersInsideItsBox()
    {
        var points = MarkGeometry.RoundedRectangle(8.25, 4.6, 1.5, 5.4, 0.75);
        Assert.Equal(8, points.Count);
        Assert.All(points, p => Assert.InRange(p.X, 8.25, 9.75));
        Assert.All(points, p => Assert.InRange(p.Y, 4.6, 10.0));
    }

    /// <summary>
    /// The bar the tray draws, from the contrast fact (CORE-UI-028). The mapping lived inside the app's mark drawing, where
    /// nothing could check it, so a theme that stopped reaching the heavier bar would have been a drawing nobody chose.
    /// </summary>
    [Fact]
    public void AHighContrastThemeDrawsTheHeavierBarAndNothingElseDoes()
    {
        var contrast = Cadence.DesignSystem.Mark.MarkDrawing.BarFor(highContrast: true);
        var ordinary = Cadence.DesignSystem.Mark.MarkDrawing.BarFor(highContrast: false);

        Assert.Equal(Cadence.DesignSystem.Colour.Bar.LightMore, contrast.Bar);
        Assert.Equal(Cadence.DesignSystem.Mark.MarkDrawing.LightBar.Ink, contrast.Ink);
        Assert.Equal(Cadence.DesignSystem.Mark.MarkDrawing.LightBar, ordinary);
        Assert.NotEqual(contrast.Bar, ordinary.Bar);
    }
}
