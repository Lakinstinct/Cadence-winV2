using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Mark;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The menu-bar mark's form for each day state, read from the Mac's own table (Sources/CadenceUI/Mark/MarkForm.swift at
/// b720f22, the <c>switch state</c> in <c>init</c>). Every expectation here is a line of that table, so a change to the mapping
/// has to be a change to the Mac's table too.
/// </summary>
public sealed class MarkFormTests
{
    private static MarkForm Form(DayState state, bool discreet = false) =>
        MarkForm.ForState(state, 0.6, allResolved: false, discreet: discreet);

    [Theory]
    [InlineData(DayState.FirstRun, "faint plain ring, lilac dot")]
    [InlineData(DayState.FirstSync, "lilac water, dotted lilac ring")]
    [InlineData(DayState.Learning, "lilac water, faint plain ring")]
    [InlineData(DayState.Morning, "amber dot, attention")]
    [InlineData(DayState.Planned, "thick blue ring")]
    [InlineData(DayState.InRhythm, "coral water, plain ring")]
    [InlineData(DayState.MoreThanUsual, "coral water, thick coral ring")]
    [InlineData(DayState.FewerThanUsual, "quiet sage water")]
    [InlineData(DayState.PlanSettled, "green water")]
    [InlineData(DayState.WrapUpDue, "coral water, amber notch, attention")]
    [InlineData(DayState.Sealed, "solid green disc")]
    [InlineData(DayState.EditedAfterWrapUp, "hollow green disc")]
    [InlineData(DayState.YesterdayOpen, "amber half, attention")]
    [InlineData(DayState.ClosedUnsealed, "amber half-dashed")]
    [InlineData(DayState.OnCall, "teal water, teal ring, teal ears")]
    [InlineData(DayState.Leave, "dashed ring")]
    [InlineData(DayState.Sick, "dashed ring, hollow ink centre")]
    [InlineData(DayState.Holiday, "dashed ring, rose dot")]
    [InlineData(DayState.Weekend, "faint dashed ring")]
    [InlineData(DayState.Paused, "paused coral water, open-top ring")]
    [InlineData(DayState.SourceBehind, "coral water, broken amber ring")]
    [InlineData(DayState.NothingLogged, "hollow amber centre, attention")]
    [InlineData(DayState.StoreProblem, "red disc with a bang")]
    public void EachStateHasTheMacsForm(DayState state, string expectation)
    {
        // The expectation is the Mac's line in words; the assertions below are that line in parts, so a wrong part names
        // itself rather than only printing the sentence.
        var form = Form(state);
        switch (state)
        {
            case DayState.FirstRun:
                Assert.Equal(MarkForm.RingKind.Plain, form.RingLine!.Kind);
                Assert.True(form.RingLine.Faint);
                Assert.Equal(BarHue.Lilac, form.CentreMark!.Paint.Hue);
                break;
            case DayState.FirstSync:
                Assert.Equal(BarHue.Lilac, form.WaterLevel!.Hue);
                Assert.Equal(MarkForm.RingKind.Dotted, form.RingLine!.Kind);
                Assert.Equal(BarHue.Lilac, form.RingLine.Ink.Hue);
                break;
            case DayState.Learning:
                Assert.Equal(BarHue.Lilac, form.WaterLevel!.Hue);
                Assert.True(form.RingLine!.Faint);
                break;
            case DayState.Morning:
                Assert.Equal(BarHue.Amber, form.CentreMark!.Paint.Hue);
                Assert.True(form.Attention);
                break;
            case DayState.Planned:
                Assert.Equal(MarkForm.RingKind.Thick, form.RingLine!.Kind);
                Assert.Equal(BarHue.Blue, form.RingLine.Ink.Hue);
                break;
            case DayState.InRhythm:
                Assert.Equal(BarHue.Coral, form.WaterLevel!.Hue);
                Assert.Equal(MarkForm.RingKind.Plain, form.RingLine!.Kind);
                break;
            case DayState.MoreThanUsual:
                Assert.Equal(BarHue.Coral, form.WaterLevel!.Hue);
                Assert.Equal(MarkForm.RingKind.Thick, form.RingLine!.Kind);
                break;
            case DayState.FewerThanUsual:
                Assert.Equal(BarHue.Sage, form.WaterLevel!.Hue);
                Assert.Equal(CadenceMarkTokens.SoftQuieter, form.WaterLevel.Softness);
                break;
            case DayState.PlanSettled:
                Assert.Equal(BarHue.Green, form.WaterLevel!.Hue);
                break;
            case DayState.WrapUpDue:
                Assert.Equal(MarkForm.AccentKind.Notch, form.AccentArc!.Kind);
                Assert.Equal(BarHue.Amber, form.AccentArc.Hue);
                Assert.True(form.Attention);
                break;
            case DayState.Sealed:
                Assert.Null(form.RingLine);
                Assert.Equal(MarkForm.SolidCut.None, form.SolidDisc!.Cut);
                Assert.Equal(BarHue.Green, form.SolidDisc.Hue);
                break;
            case DayState.EditedAfterWrapUp:
                Assert.Null(form.RingLine);
                Assert.Equal(MarkForm.SolidCut.Hollow, form.SolidDisc!.Cut);
                break;
            case DayState.YesterdayOpen:
                Assert.Equal(MarkForm.AccentKind.Half, form.AccentArc!.Kind);
                Assert.True(form.Attention);
                break;
            case DayState.ClosedUnsealed:
                Assert.Equal(MarkForm.AccentKind.HalfDashed, form.AccentArc!.Kind);
                Assert.False(form.Attention);
                break;
            case DayState.OnCall:
                Assert.Equal(MarkForm.AccentKind.Ears, form.AccentArc!.Kind);
                Assert.Equal(BarHue.Teal, form.WaterLevel!.Hue);
                break;
            case DayState.Leave:
                Assert.Equal(MarkForm.RingKind.Dashed, form.RingLine!.Kind);
                Assert.Null(form.CentreMark);
                break;
            case DayState.Sick:
                Assert.Equal(MarkForm.CentreKind.Hollow, form.CentreMark!.Kind);
                Assert.True(form.CentreMark.Paint.IsInk);
                break;
            case DayState.Holiday:
                Assert.Equal(BarHue.Rose, form.CentreMark!.Paint.Hue);
                break;
            case DayState.Weekend:
                Assert.Equal(MarkForm.RingKind.Dashed, form.RingLine!.Kind);
                Assert.True(form.RingLine.Faint);
                break;
            case DayState.Paused:
                Assert.Equal(MarkForm.RingKind.OpenTop, form.RingLine!.Kind);
                Assert.Equal(CadenceMarkTokens.SoftPaused, form.WaterLevel!.Softness);
                break;
            case DayState.SourceBehind:
                Assert.Equal(MarkForm.RingKind.Broken, form.RingLine!.Kind);
                Assert.Equal(BarHue.Amber, form.RingLine.Ink.Hue);
                break;
            case DayState.NothingLogged:
                Assert.Equal(MarkForm.CentreKind.Hollow, form.CentreMark!.Kind);
                Assert.True(form.Attention);
                break;
            case DayState.StoreProblem:
                Assert.Null(form.RingLine);
                Assert.Equal(MarkForm.SolidCut.Bang, form.SolidDisc!.Cut);
                break;
        }

        Assert.False(string.IsNullOrWhiteSpace(expectation));
    }

    [Fact]
    public void DiscreetIsTheRingAloneWithNoWaterAndNoColour()
    {
        var form = Form(DayState.InRhythm, discreet: true);
        Assert.Null(form.WaterLevel);
        Assert.Null(form.AccentArc);
        Assert.Null(form.CentreMark);
        Assert.Null(form.SolidDisc);
        Assert.Equal(MarkForm.RingKind.Plain, form.RingLine!.Kind);
        Assert.True(form.RingLine.Ink.IsInk);
    }

    [Fact]
    public void EveryStateTheCoreCanSendHasAFormAndNoneOfThemAreTheSame()
    {
        var seen = new Dictionary<string, DayState>();
        foreach (var state in Enum.GetValues<DayState>())
        {
            var form = Form(state);
            var key = string.Join('|',
                form.WaterLevel?.Hue.ToString() ?? "-",
                form.RingLine?.Kind.ToString() ?? "-",
                form.RingLine?.Faint.ToString() ?? "-",
                form.RingLine?.Ink.Hue?.ToString() ?? "-",
                form.AccentArc?.Kind.ToString() ?? "-",
                form.CentreMark?.Kind.ToString() ?? "-",
                form.CentreMark?.Paint.Hue?.ToString() ?? "-",
                form.SolidDisc?.Cut.ToString() ?? "-",
                form.Attention);

            // Two states that draw the same mark would make one of them invisible in the tray, which is the one thing the
            // mark exists to prevent.
            Assert.False(seen.TryGetValue(key, out var other), $"{state} draws the same mark as {other}: {key}");
            seen[key] = state;
        }
    }

    /// <summary>
    /// UI-A11Y-02's first clause: identity is never colour alone. The test above keys on the hue as well, so two states that
    /// differed only in colour would pass it. This one drops the hue and keeps everything a person could still tell apart with
    /// the colour gone: whether there is water, how much and how soft, the ring's kind and faintness, an arc, a centre mark, a
    /// disc's cut, and attention. If two states collide here, the only thing separating them in the tray is a colour.
    /// </summary>
    [Fact]
    public void NoTwoStatesAreSeparatedByColourAlone()
    {
        var seen = new Dictionary<string, DayState>();
        foreach (var state in Enum.GetValues<DayState>())
        {
            var form = Form(state);
            var key = string.Join('|',
                form.WaterLevel is { } water ? $"water {water.Softness:0.##}" : "-",
                form.RingLine?.Kind.ToString() ?? "-",
                form.RingLine?.Faint.ToString() ?? "-",
                form.RingLine is { } ring ? (ring.Ink.Hue is null ? "ring ink" : "ring hue") : "-",
                form.AccentArc?.Kind.ToString() ?? "-",
                form.CentreMark?.Kind.ToString() ?? "-",
                form.SolidDisc?.Cut.ToString() ?? "-",
                form.Attention);

            // One pair in the Mac's own design is separated by nothing but its hue, and this port is faithful to it rather than
            // inventive: MarkForm.swift:174-181 gives .inRhythm water in coral with a plain ring and .planSettled water in green
            // with a plain ring, and nothing else differs. Inventing a form here would break parity, so the pair is named and
            // allowed, and every other state still has to be tellable apart with the colour gone. It is a question for the
            // design, not a change to make on this side: recorded on UI-A11Y-02.
            var knownPair = (state, other: seen.GetValueOrDefault(key)) is
                (DayState.InRhythm or DayState.PlanSettled, DayState.InRhythm or DayState.PlanSettled);
            Assert.True(!seen.ContainsKey(key) || knownPair,
                $"{state} and {seen.GetValueOrDefault(key)} are the same mark with the colour taken away ({key}), so colour alone tells them apart");
            seen[key] = state;
        }
    }
}
