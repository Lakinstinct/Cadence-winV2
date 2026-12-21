using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Panel;
using Cadence.DesignSystem.Type;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The panel's measurements and type, pinned against the Mac's own numbers in <c>Panel/PanelStyle.swift</c>. The panel's
/// view is not written yet; these are the numbers it will be built from, so they can be checked before it exists.
/// </summary>
public sealed class PanelTests
{
    [Fact]
    public void ThePanelIsTheSpecsOwnSizeAndPadding()
    {
        Assert.Equal(340, PanelMetrics.Width);
        Assert.Equal(CadenceSize.PanelWidth, PanelMetrics.Width);
        Assert.Equal(16, PanelMetrics.Padding);
        Assert.Equal(CadenceSpace.PanelPadding, PanelMetrics.Padding);
    }

    [Fact]
    public void TheRhythmIsTheGridsOwn()
    {
        Assert.Equal(12, PanelMetrics.Block);
        Assert.Equal(8, PanelMetrics.RowInset);
        Assert.Equal(2, PanelMetrics.FocusRing);
        Assert.Equal(CadenceSpace.S12, PanelMetrics.Block);
        Assert.Equal(CadenceSpace.S8, PanelMetrics.RowInset);
        Assert.Equal(CadenceSpace.S2, PanelMetrics.FocusRing);
    }

    [Fact]
    public void TheTickIsTheGridCellPlusItsRing()
    {
        // The Mac writes these as s16 + s2 and s8 + s2, not as literals; deriving them here keeps that visible.
        Assert.Equal(CadenceSpace.S16 + CadenceSpace.S2, PanelMetrics.Tick);
        Assert.Equal(CadenceSpace.S8 + CadenceSpace.S2, PanelMetrics.TickGlyph);
        Assert.Equal(CadenceSpace.S2, PanelMetrics.TickStroke);
        Assert.Equal(18, PanelMetrics.Tick);
        Assert.Equal(10, PanelMetrics.TickGlyph);
        Assert.Equal(2, PanelMetrics.TickStroke);
    }

    [Fact]
    public void TheSizesAreTheNamedOnes()
    {
        Assert.Equal(CadenceSize.TaskRow, PanelMetrics.Row);
        Assert.Equal(CadenceSize.ControlSecondary, PanelMetrics.Note);
        Assert.Equal(CadenceSize.ControlSecondary, PanelMetrics.Field);
        Assert.Equal(CadenceSize.Chip, PanelMetrics.Head);
        Assert.Equal(CadenceSize.Chip, PanelMetrics.SmallButton);
        Assert.Equal(CadenceSize.Ticket, PanelMetrics.Undo);
        Assert.Equal(CadenceSize.Ticket, PanelMetrics.Key);
        Assert.Equal(CadenceSize.ControlPrimary, PanelMetrics.Action);
        Assert.Equal(CadenceSize.ControlToolbar, PanelMetrics.Footer);

        Assert.Equal(40, PanelMetrics.Row);
        Assert.Equal(32, PanelMetrics.Note);
        Assert.Equal(32, PanelMetrics.Field);
        Assert.Equal(24, PanelMetrics.Head);
        Assert.Equal(24, PanelMetrics.SmallButton);
        Assert.Equal(20, PanelMetrics.Undo);
        Assert.Equal(20, PanelMetrics.Key);
        Assert.Equal(40, PanelMetrics.Action);
        Assert.Equal(28, PanelMetrics.Footer);
    }

    [Fact]
    public void TheStrengthsThePrototypeAsksFor()
    {
        Assert.Equal(0.22, PanelMetrics.InvertedKey);
        Assert.Equal(0.45, PanelMetrics.Disabled);
    }

    [Fact]
    public void TheThreeMotionConstants()
    {
        // A slipped task's ring is dashed at 3; the ring lifts 8 per cent under the pointer; a pressed button settles 3 per cent.
        Assert.Equal(3, PanelMetrics.SlipDash);
        Assert.Equal(1.08, PanelMetrics.HoverLift);
        Assert.Equal(0.97, PanelMetrics.PressScale);
    }

    [Fact]
    public void ThePanelsTypeIsAlreadyInTheScale()
    {
        // The Mac names these in PanelType; they are the same tokens the rest of the design system carries.
        Assert.Equal(15, CadenceType.PanelHeadline.Size);
        Assert.Equal(20, CadenceType.PanelHeadline.LineHeight);
        Assert.Equal(600, CadenceType.PanelHeadline.Weight);

        Assert.Equal(13, CadenceType.PanelRow.Size);
        Assert.Equal(400, CadenceType.PanelRow.Weight);

        Assert.Equal(12, CadenceType.PanelSmall.Size);
        Assert.Equal(600, CadenceType.PanelSmall.Weight);
        Assert.Equal(12, CadenceType.PanelSmallStrong.Size);
        Assert.Equal(700, CadenceType.PanelSmallStrong.Weight);

        Assert.Equal(14, CadenceType.PanelAction.Size);
        Assert.Equal(700, CadenceType.PanelAction.Weight);

        // The short line under the headline, and the log field, are existing tokens rather than new ones.
        Assert.Same(CadenceType.Comparison, CadenceType.PanelLine);
        Assert.Same(CadenceType.Body, CadenceType.PanelField);
    }
}
