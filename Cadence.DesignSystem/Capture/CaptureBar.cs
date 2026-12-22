using Cadence.Contracts;

namespace Cadence.DesignSystem.Capture;

/// <summary>
/// The capture bar's rules that do not need a window (the Mac's <c>CaptureBarModel</c>, docs/SPEC.md 4.3 and 4.8): what the
/// line under the field says, where Tab moves between the chips, and when there is something to save.
///
/// The chips themselves are the core's: every one comes from <c>CaptureParser</c> through <c>entry.parse</c>, the same parser
/// <c>cadence log</c> runs, so the bar and the CLI cannot disagree about what a line says. Nothing here parses text.
/// </summary>
public static class CaptureBar
{
    /// <summary>The bar's width (the Mac's 620, docs/SPEC.md 4.8), named once so the window and a capture agree.</summary>
    public const int BarWidth = 620;

    /// <summary>What the bar says when there is nothing to save yet, in the Mac's words.</summary>
    public const string EmptyMessage = "Write a few words first, and I will work out the rest";

    /// <summary>Whether the line has anything to save: whitespace is not a capture.</summary>
    public static bool CanSave(string? text) => !string.IsNullOrWhiteSpace(text);

    /// <summary>
    /// Where Tab moves to. The Mac's rule exactly: with nothing focused, forward goes to the first chip and backward to the
    /// last; from a chip, forward walks to the end and then back into the field (null), and backward walks to the start and
    /// then back into the field. So the field is both ends of the ring and the caret always has somewhere to return to.
    /// </summary>
    public static int? Next(int? focused, int count, bool backward)
    {
        if (count <= 0) return null;
        if (focused is null) return backward ? count - 1 : 0;
        var index = Math.Clamp(focused.Value, 0, count - 1);
        if (backward) return index > 0 ? index - 1 : null;
        return index + 1 < count ? index + 1 : null;
    }

    /// <summary>The chips in the order the parser gave them, each with the role the core named. Never re-ordered here.</summary>
    public static IReadOnlyList<CaptureChipDto> Chips(IReadOnlyList<CaptureChipDto>? chips) => chips ?? [];

    /// <summary>Whether a chip takes an inline edit rather than a cycle. Only the kind chip cycles.</summary>
    public static bool Cycles(CaptureChipDto chip)
    {
        ArgumentNullException.ThrowIfNull(chip);
        return chip.Type == CaptureChipType.Kind;
    }

    /// <summary>
    /// The line under the field: the empty-input message when there is nothing to save, a failure's own words when a save
    /// failed, and nothing otherwise. The Mac never shows an empty message on a line that has content.
    /// </summary>
    public static string? Message(string? text, string? failure)
    {
        if (!string.IsNullOrWhiteSpace(failure)) return failure;
        return CanSave(text) ? null : EmptyMessage;
    }
}
