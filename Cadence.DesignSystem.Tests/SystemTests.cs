using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Layout;
using Cadence.DesignSystem.Mark;
using Cadence.DesignSystem.Motion;
using Cadence.DesignSystem.Type;
using Xunit;

namespace Cadence.DesignSystem.Tests;

public class TypeTests
{
    [Fact]
    public void EverySizeComesFromTheAllowedScale()
    {
        foreach (var token in CadenceType.All)
        {
            Assert.Contains(token.Size, CadenceType.Scale);
        }
    }

    [Fact]
    public void TheBaseTokensAreTheElevenOfTheSpec()
    {
        Assert.Equal(11, CadenceType.Base.Count);
        Assert.Equal("numeral, large", CadenceType.Base[0].Name);
        Assert.Equal("figure", CadenceType.Base[^1].Name);
        Assert.Equal(Face.Mono, CadenceType.Figure.Face);
        Assert.Equal(58, CadenceType.NumeralLarge.Size);
        Assert.Equal(900, CadenceType.NumeralLarge.Weight);
        Assert.Equal(-30, CadenceType.NumeralLarge.TrackingInThousandths);
        Assert.Equal(50, CadenceType.Label.TrackingInThousandths);
    }

    [Fact]
    public void EveryRoleHasALineHeightThatCanHoldItsSize()
    {
        foreach (var token in CadenceType.All)
        {
            Assert.True(token.LineHeight >= token.Size, $"{token.Name} sets {token.Size} in a {token.LineHeight} line");
            Assert.InRange(token.Weight, 400, 900);
        }
        Assert.Equal(40, CadenceType.Roles.Count);
        Assert.Equal(51, CadenceType.All.Count);
        Assert.Empty(CadenceType.Base.Intersect(CadenceType.Roles));
        Assert.Equal(51, CadenceType.All.Distinct().Count());
    }

    [Fact]
    public void TheScreenRolesAreTheOnesTheMacDefines()
    {
        // A sample from each surface's style file, so a drift is caught here rather than in a screenshot.
        Assert.Equal((15, 20, 600), (CadenceType.PanelHeadline.Size, CadenceType.PanelHeadline.LineHeight, CadenceType.PanelHeadline.Weight));
        Assert.Equal(34, CadenceType.FirstRunHeadline.Size);
        Assert.Equal(Face.Rounded, CadenceType.FirstRunHeadline.Face);
        Assert.Equal(18, CadenceType.CaptureField.Size);
        Assert.Equal(11, CadenceType.ProofOrigin.Size);
        Assert.Equal(28, CadenceType.ChartTile.Size);
        Assert.Equal(13, CadenceType.SettingsCode.Size);
        Assert.Equal(Face.Mono, CadenceType.SettingsCode.Face);
    }
}

public class MotionTests
{
    [Fact]
    public void TheElevenTokensAreTheOnesInTheSpec()
    {
        Assert.Equal(11, MotionToken.All.Count);
        Assert.Equal(0.30, MotionToken.MarkRise.DurationSeconds);
        Assert.Equal(0.60, MotionToken.MarkSeal.DurationSeconds);
        Assert.Equal(0.45, MotionToken.World.DurationSeconds);
        Assert.Equal(1.40, MotionToken.Sweep.DurationSeconds);
        Assert.Equal(Curve.Spring, MotionToken.Tick.Curve);
    }

    [Fact]
    public void TheEaseCurveStartsAtZeroEndsAtOneAndNeverGoesBack()
    {
        Assert.Equal(0, CadenceMotion.EaseProgress(0));
        Assert.Equal(1, CadenceMotion.EaseProgress(1));
        var previous = 0.0;
        for (var i = 1; i <= 100; i++)
        {
            var value = CadenceMotion.EaseProgress(i / 100.0);
            Assert.True(value >= previous, $"the curve went backwards at {i}%");
            previous = value;
        }
        // The curve is front-loaded: more than half the distance is covered by the halfway point.
        Assert.True(CadenceMotion.EaseProgress(0.5) > 0.5);
    }

    [Fact]
    public void TheSpringPassesOneAndSettlesOnIt()
    {
        var peak = Enumerable.Range(1, 200).Select(i => CadenceMotion.SpringProgress(i / 200.0)).Max();
        Assert.True(peak > 1.0, "the spring should overshoot once");
        Assert.Equal(1.0, CadenceMotion.SpringProgress(5.0), 2);
    }

    [Fact]
    public void ReduceMotionReturnsTheEndStateAtOnce()
    {
        foreach (var token in MotionToken.All)
        {
            Assert.Equal(1, CadenceMotion.Progress(token, 0, reduceMotion: true));
            Assert.True(CadenceMotion.Progress(token, token.DurationSeconds, reduceMotion: false) > 0.95);
        }
    }
}

public class MarkTests
{
    /// <summary>A text form of every channel, so two states that look alike are caught as alike.</summary>
    private static string Signature(MarkForm form)
    {
        static string Paint(MarkPaint paint) => paint.Hue?.Name ?? "ink";
        var water = form.WaterLevel is { } w ? $"water:{w.Hue.Name}:{Math.Round(w.Level, 3)}:{w.Softness}" : "water:-";
        var ring = form.RingLine is { } r ? $"ring:{r.Kind}:{r.Faint}:{Paint(r.Ink)}" : "ring:-";
        var accent = form.AccentArc is { } a ? $"accent:{a.Kind}:{a.Hue.Name}" : "accent:-";
        var centre = form.CentreMark is { } c ? $"centre:{c.Kind}:{Paint(c.Paint)}" : "centre:-";
        var solid = form.SolidDisc is { } s ? $"solid:{s.Hue.Name}:{s.Cut}" : "solid:-";
        return string.Join('|', water, ring, accent, centre, solid, form.Attention);
    }

    [Fact]
    public void ThereAreTwentyFourMarks_AndEveryOneIsDistinctByForm()
    {
        var signatures = Enum.GetValues<DayState>()
            .Select(state => Signature(MarkForm.ForState(state, 0.6, allResolved: false, discreet: false)))
            .Append(Signature(MarkForm.Discreet))
            .ToList();
        Assert.Equal(24, signatures.Count);
        Assert.Equal(24, signatures.Distinct().Count());
    }

    [Fact]
    public void TheStatesThatMatterMostHaveTheFormTheSpecGivesThem()
    {
        var sealedDay = MarkForm.ForState(DayState.Sealed, 0.3, false, false);
        Assert.Null(sealedDay.RingLine);
        Assert.Equal(MarkForm.SolidCut.None, sealedDay.SolidDisc!.Cut);
        Assert.Equal("green", sealedDay.SolidDisc.Hue.Name);
        // A sealed day is full whatever level it was handed.
        Assert.Equal(1, MarkForm.Level(DayState.Sealed, 5, 2));

        var paused = MarkForm.ForState(DayState.Paused, 0.5, false, false);
        Assert.Equal(MarkForm.RingKind.OpenTop, paused.RingLine!.Kind);
        Assert.Equal(CadenceMarkTokens.SoftPaused, paused.WaterLevel!.Softness);

        var behind = MarkForm.ForState(DayState.SourceBehind, 0.5, false, false);
        Assert.Equal(MarkForm.RingKind.Broken, behind.RingLine!.Kind);
        Assert.Equal("amber", behind.RingLine.Ink.Hue!.Name);
        Assert.Equal("coral", behind.WaterLevel!.Hue.Name);

        var problem = MarkForm.ForState(DayState.StoreProblem, 0.5, false, false);
        Assert.Equal(MarkForm.SolidCut.Bang, problem.SolidDisc!.Cut);
        Assert.False(problem.Attention, "a problem stays calm: no motion");

        Assert.Equal(0, MarkForm.Level(DayState.Weekend, 5, 3));
        Assert.Equal(0, MarkForm.Level(DayState.Leave, 5, 3));
    }

    [Fact]
    public void AResolvedPlanTurnsTheWaterBlueGreen_ExceptWhenPausedOrSealed()
    {
        var inRhythm = MarkForm.ForState(DayState.InRhythm, 1, allResolved: true, discreet: false);
        Assert.Equal("green", inRhythm.WaterLevel!.Hue.Name);

        var paused = MarkForm.ForState(DayState.Paused, 1, allResolved: true, discreet: false);
        Assert.Equal("coral", paused.WaterLevel!.Hue.Name);

        var sealedDay = MarkForm.ForState(DayState.Sealed, 1, allResolved: true, discreet: false);
        Assert.Null(sealedDay.WaterLevel);
    }

    [Fact]
    public void DiscreetModeIsTheRingAlone()
    {
        var discreet = MarkForm.ForState(DayState.InRhythm, 1, true, discreet: true);
        Assert.Null(discreet.WaterLevel);
        Assert.Null(discreet.AccentArc);
        Assert.Null(discreet.CentreMark);
        Assert.Null(discreet.SolidDisc);
        Assert.True(discreet.RingLine!.Ink.IsInk);
    }

    [Fact]
    public void TheFirstSyncShowsTheHistoryItHasImported()
    {
        Assert.Equal(0, MarkForm.Level(DayState.FirstSync, 0, 0, null));
        Assert.Equal(0.6, MarkForm.Level(DayState.FirstSync, 0, 0, (12, 20)), 3);
    }

    [Fact]
    public void TheGeometryIsTheSpecsOwnNumbers()
    {
        Assert.Equal(18, CadenceMarkTokens.Side);
        Assert.Equal(6.9, CadenceMarkTokens.RingRadius);
        Assert.Equal(5.3, CadenceMarkTokens.WaterRadius);
        Assert.Equal(1.2, CadenceMarkTokens.Stroke);
        Assert.Equal(1.7, CadenceMarkTokens.StrokeThick);
        Assert.Equal((-12, 48), CadenceMarkTokens.Notch);
        Assert.Equal((28, 332), CadenceMarkTokens.OpenTop);
        Assert.Equal(0.28, CadenceMarkTokens.BreathFloor);
    }
}

public class LayoutTests
{
    [Fact]
    public void TheThreeWidthsBreakWhereTheDesignSays()
    {
        Assert.Equal(TodayWidth.Compact, TodayGeometry.WidthOf(479));
        Assert.Equal(TodayWidth.Narrow, TodayGeometry.WidthOf(480));
        Assert.Equal(TodayWidth.Narrow, TodayGeometry.WidthOf(800));
        Assert.Equal(TodayWidth.Wide, TodayGeometry.WidthOf(801));
        Assert.Equal(TodayWidth.Wide, TodayGeometry.WidthOf(1200));
    }

    [Fact]
    public void TwelveColumnsFillTheContentWidthExactly()
    {
        foreach (var width in new double[] { 680, 900, 1200 })
        {
            Assert.Equal(width, TodayGeometry.SpanWidth(width, 12), 6);
            Assert.Equal(width / 2 - TodayGeometry.Gap / 2, TodayGeometry.SpanWidth(width, 6), 6);
        }
    }

    [Fact]
    public void TheSpacingScaleAndRadiiAreTheOnesInTheSpec()
    {
        Assert.Equal(new double[] { 2, 4, 6, 8, 12, 16, 20, 24, 32, 40, 48 }, CadenceSpace.Scale);
        Assert.Equal(24, CadenceRadius.Card);
        Assert.Equal(16, CadenceRadius.Tile);
        Assert.Equal(12, CadenceRadius.Control);
        Assert.Equal(8, CadenceRadius.Small);
        Assert.Equal(12, CadenceRadius.Concentric(24, 12));
        Assert.Equal(340, CadenceSize.PanelWidth);
        Assert.Equal(540, CadenceSize.SheetWidth);
        Assert.Equal(600, CadenceIcon.Weight(500, increaseContrast: true));
        Assert.Equal(1.5, CadenceIcon.Stroke(1, increaseContrast: true));
    }
}
