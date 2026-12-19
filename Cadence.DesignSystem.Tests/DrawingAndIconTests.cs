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
