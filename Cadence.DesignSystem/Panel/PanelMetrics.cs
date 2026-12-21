using Cadence.DesignSystem.Geometry;

namespace Cadence.DesignSystem.Panel;

/// <summary>
/// The panel's measurements, from the Mac's <c>Panel/PanelStyle.swift</c>. Every one of them is either a token of
/// docs/SPEC.md section 6 or an arithmetic on one, so nothing here is a number this port invented: the tick is the
/// s16 grid cell plus its s2 ring, the row inset is s8, and the rest are named sizes.
/// </summary>
public static class PanelMetrics
{
    /// <summary>The panel is 340 wide, whatever its content.</summary>
    public const double Width = CadenceSize.PanelWidth;

    public const double Padding = CadenceSpace.PanelPadding;

    /// <summary>Space between the header, the note, the plan and the log field.</summary>
    public const double Block = CadenceSpace.S12;

    /// <summary>Rows reach this far into the padding, so their hover sits inside it.</summary>
    public const double RowInset = CadenceSpace.S8;

    public const double Row = CadenceSize.TaskRow;

    /// <summary>The tick's ring, and its stroke.</summary>
    public const double Tick = CadenceSpace.S16 + CadenceSpace.S2;

    public const double TickStroke = CadenceSpace.S2;

    /// <summary>The check inside the ring.</summary>
    public const double TickGlyph = CadenceSpace.S8 + CadenceSpace.S2;

    public const double Note = CadenceSize.ControlSecondary;
    public const double Field = CadenceSize.ControlSecondary;
    public const double Head = CadenceSize.Chip;
    public const double SmallButton = CadenceSize.Chip;
    public const double Undo = CadenceSize.Ticket;
    public const double Key = CadenceSize.Ticket;
    public const double Action = CadenceSize.ControlPrimary;
    public const double Footer = CadenceSize.ControlToolbar;
    public const double FocusRing = CadenceSpace.S2;

    /// <summary>The <c>Cmd+Enter</c> key on the dark action button: canvas at this strength, as the prototype's <c>.kbd.inv</c>.</summary>
    public const double InvertedKey = 0.22;

    /// <summary>The dash of a slipped task's ring.</summary>
    public const double SlipDash = 3;

    /// <summary>A tick ring grows this much under the pointer, as the prototype's <c>.tick</c> hover.</summary>
    public const double HoverLift = 1.08;

    /// <summary>A pressed button settles this small, as the prototype's <c>.btn:active</c>.</summary>
    public const double PressScale = 0.97;

    /// <summary>A disabled control keeps its place and fades.</summary>
    public const double Disabled = 0.45;
}
