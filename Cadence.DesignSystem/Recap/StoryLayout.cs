using Cadence.DesignSystem.Geometry;

namespace Cadence.DesignSystem.Recap;

/// <summary>
/// The arithmetic a story frame lays itself out with, from the Mac's <c>Recap/StoryView.swift</c>. Everything here is a
/// number the Mac computes in the view, kept out of the view so it can be checked without a Windows build: the tiles go
/// under the words below 720 points, the words take 1.25 shares of the inner width to the tiles' one, and the tiles land
/// 24 milliseconds apart.
///
/// What is not here: the columns and the grid width. The Mac's frame carries both, computed by the core, so this side
/// takes them from the frame rather than working them out again.
/// </summary>
public static class StoryLayout
{
    /// <summary>Below this width the frame stacks the tiles under the words.</summary>
    public static bool Stacks(double frameWidth) => frameWidth > 0 && frameWidth < RecapTokens.FrameStack;

    /// <summary>The width inside the frame's padding and gap: the frame less two side paddings and one gap.</summary>
    public static double Inner(double frameWidth) => Math.Max(0, frameWidth - (3 * CadenceSpace.S32));

    /// <summary>The words' width: their share of the inner width.</summary>
    public static double WordsWidth(double frameWidth) =>
        Inner(frameWidth) * RecapTokens.WordsShare / (RecapTokens.WordsShare + 1);

    /// <summary>What is left for the tiles.</summary>
    public static double TilesWidth(double frameWidth) => Math.Max(0, Inner(frameWidth) - WordsWidth(frameWidth));

    /// <summary>A tile's delay: it lands 24 ms after the one before it.</summary>
    public static TimeSpan TileDelay(int index) => TimeSpan.FromSeconds(Math.Max(0, index) * RecapTokens.TileStagger);

    /// <summary>A frame with more tiles than the cap draws none, rather than a picture that is not the number.</summary>
    public static bool DrawsTiles(int tileCount) => tileCount > 0 && tileCount <= RecapTokens.MaxTiles;

    /// <summary>A frame's columns, kept inside what the grid can draw.</summary>
    public static int Columns(int columns) => Math.Clamp(columns, 1, RecapTokens.MaxColumns);

    /// <summary>
    /// A tile's side as the frame draws it: the grid never exceeds <see cref="RecapTokens.GridWidth"/>, the columns stay inside
    /// the cap, and the tile never exceeds <see cref="RecapTokens.TileMax"/> - a square, so its height is the same number.
    ///
    /// This lives here rather than in the view because the requirement is "square tiles at most 56, grid at most 400" and the
    /// clamp was the view's alone: a Windows-only line is a line no test on this side can hold. The view asks this and nothing else.
    /// </summary>
    public static double TileSideInGrid(double available, int columns)
    {
        var grid = Math.Min(RecapTokens.GridWidth, Math.Max(0, available));
        return Math.Min(TileSide(grid, columns), RecapTokens.TileMax);
    }

    /// <summary>A tile's side in a grid of this width and this many columns, spaced eight apart.</summary>
    public static double TileSide(double gridWidth, int columns)
    {
        var count = Columns(columns);
        var spacing = CadenceSpace.S8 * (count - 1);
        return Math.Max(0, (gridWidth - spacing) / count);
    }
}
