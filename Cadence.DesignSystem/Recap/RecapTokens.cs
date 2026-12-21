using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;

namespace Cadence.DesignSystem.Recap;

/// <summary>A deep frame ground and the ink that reads on it. The same in both themes: each is dark enough, or carries
/// dark ink, to pass 4.5:1 for text.</summary>
public sealed record RecapDeep(string Name, string Background, string Ink)
{
    /// <summary>Night grounds take the dark control appearance, so a field on them reads light on dark.</summary>
    public bool IsNight => Ink == "#FFFFFF";
}

/// <summary>The recap tokens, from the Mac's <c>Recap/RecapTokens.swift</c>. Numbers only: what a frame is drawn with.</summary>
public static class RecapTokens
{
    public static readonly RecapDeep Butter = new("butter", "#FFC53D", "#1B1500");
    public static readonly RecapDeep Blue = new("blue", "#0F2A78", "#FFFFFF");
    public static readonly RecapDeep Mint = new("mint", "#06402E", "#FFFFFF");
    public static readonly RecapDeep Rose = new("rose", "#A8124A", "#FFFFFF");
    public static readonly RecapDeep Lilac = new("lilac", "#2A1670", "#FFFFFF");
    public static readonly IReadOnlyList<RecapDeep> All = [Butter, Blue, Mint, Rose, Lilac];

    /// <summary>Tiles land one after another, this far apart.</summary>
    public const double TileStagger = 0.024;
    /// <summary>A tile grows from this scale as it appears.</summary>
    public const double TileFrom = 0.86;
    /// <summary>Tile corners, as a share of the tile's side.</summary>
    public const double TileCorner = 0.22;
    /// <summary>The outlined tile's stroke.</summary>
    public const double TileStroke = 2.5;
    /// <summary>Faint tiles: counted, but not the thing the frame is about.</summary>
    public const double FaintOpacity = 0.2;
    /// <summary>The faint tile's edge, in full ink, so it meets 3:1 on every deep ground.</summary>
    public const double FaintStroke = CadenceStroke.Hair;
    /// <summary>The progress bar's resting segments.</summary>
    public const double BarRest = 0.25;
    public const double BarHeight = 4;
    /// <summary>The words take this many shares of a frame's width to the tiles' one.</summary>
    public const double WordsShare = 1.25;
    /// <summary>A tile is never larger than this, so a frame with a few tiles keeps them small.</summary>
    public const double TileMax = 56;
    /// <summary>The tile grid is never wider than this.</summary>
    public const double GridWidth = 400;
    /// <summary>A frame with more tiles than this draws none, rather than a picture that is not the number.</summary>
    public const int MaxTiles = 144;
    public const int MaxColumns = 12;
    /// <summary>Tempo's width on a frame.</summary>
    public const double Tempo = 92;
    /// <summary>Hover wash on the story's quiet buttons: the ink at this opacity.</summary>
    public const double Wash = 0.14;
    /// <summary>The date field's ground on a night card.</summary>
    public const double FieldWash = 0.14;
    /// <summary>Below this width the frame stacks the tiles under the words.</summary>
    public const double FrameStack = 720;

    public static readonly TypeToken Headline = new("story headline", Face.Rounded, 58, 60, 900, -0.035, "78% of your plan got done.");
    public static readonly TypeToken HeadlineCompact = new("story headline, compact", Face.Rounded, 34, 40, 900, -0.03, "78% of your plan got done.");
    public static readonly TypeToken Paragraph = new("story paragraph", Face.Text, 18, 24, 500, 0, "14 of 18 tasks.");
    public static readonly TypeToken Caption = new("story caption", Face.Text, 14, 20, 700, 0, "Week 43, 19 to 23 Oct");
    public static readonly TypeToken Action = new("story action", Face.Text, 14, 20, 600, 0, "Copy as text");
}
