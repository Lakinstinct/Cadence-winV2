using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;

namespace Cadence.DesignSystem.Sheets;

/// <summary>
/// The geometry every sheet shares, from the Mac's <c>Sheets/SheetParts.swift</c>: one width and one top edge, so stepping
/// through a flow never moves the sheet, and the few sizes the parts are built from.
/// </summary>
public static class SheetLayout
{
    public const double Width = CadenceSize.SheetWidth;
    public const double Padding = CadenceSpace.SheetPadding;
    public const double Radius = CadenceRadius.Card;

    /// <summary>The top edge sits this far under the top of the screen's visible frame, as in the design's sheet layer.</summary>
    public const double TopInset = CadenceSpace.S48 + CadenceSpace.S24;

    /// <summary>A pick row in the morning plan.</summary>
    public const double PickRow = CadenceSize.FoundRow;

    public const double Tick = CadenceSpace.S20;
    public const double TickStroke = CadenceSpace.S2;
    public const double FamilyDot = CadenceSpace.S8;

    /// <summary>The step bar above a flow's title.</summary>
    public const double StepBar = CadenceSpace.S4;

    /// <summary>A step not reached yet, as a share of ink.</summary>
    public const double StepOff = 0.25;

    public const double TileHeight = CadenceSpace.S48;

    /// <summary>The quiet fill behind the add field's button: ink at this share over the track.</summary>
    public const double AddFill = 0.1;
}

/// <summary>
/// Type for the sheet parts the spec's roles do not name, built from its scale (docs/SPEC.md section 6.3). The Mac names
/// these in <c>SheetType</c>; they are tokens here for the same reason, so a sheet cannot invent a size.
/// </summary>
public static class SheetType
{
    public static readonly TypeToken Button = new("button", Face.Text, 14, 20, 700, 0, "Start the day");
    public static readonly TypeToken Choice = new("choice", Face.Text, 13, 20, 600, 0, "Move to tomorrow");
    public static readonly TypeToken Small = new("small action", Face.Text, 12, 16, 600, 0, "Leave");
    public static readonly TypeToken Key = new("key", Face.Text, 11, 16, 600, 0, "Ctrl+Enter");
    public static readonly TypeToken Row = new("row", Face.Text, 14, 20, 500, 0, "Draft the replay ADR");
    public static readonly TypeToken TileCount = new("tile count", Face.Rounded, 18, 24, 800, 0, "2");
    public static readonly TypeToken SealLine = new("seal line", Face.Text, 18, 24, 500, 0, "Rest well.");
}
