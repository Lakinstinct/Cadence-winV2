using Cadence.Contracts;

namespace Cadence.DesignSystem.Capture;

/// <summary>
/// What a typed line will save as, and the link it carries: the two chips the Mac's log fields put inside the field once there are
/// words (LogFieldParts.swift:46-108, used by Today's field and the panel's). Both surfaces read this one answer, so the chip and the
/// menu cannot disagree about the kind, and the rule is testable without a window - which is what neither chip had before, because
/// there were no chips.
/// </summary>
public static class LogField
{
    /// <summary>"Automatic" in the kind menu, which takes a picked kind back. The Mac's own word.</summary>
    public const string Automatic = "Automatic";

    /// <summary>
    /// The kind a line saves as: the one picked on the chip, else the one the parser read from the words, else Note - which is what
    /// a line that names no kind of work saves as (the Capture pane says so in its own words).
    /// </summary>
    public static EntryKind KindOf(EntryKind? picked, EntryKind? parsed) => picked ?? parsed ?? EntryKind.Note;

    /// <summary>Whether the kind was picked, which is the one case the menu offers Automatic.</summary>
    public static bool OffersAutomatic(EntryKind? picked) => picked is not null;

    /// <summary>
    /// The link chip's words: the first link, plus "+N" when the line carries more, and "Link" alone in discreet mode where a title
    /// or an address must not appear on screen. Null when the line carries no link, which is when the chip is not drawn at all.
    /// </summary>
    public static string? LinkChip(IReadOnlyList<string>? links, bool discreet)
    {
        if (links is null || links.Count == 0) return null;
        var name = discreet ? "Link" : LinkName(links[0]);
        return links.Count > 1 ? $"{name} +{links.Count - 1}" : name;
    }

    /// <summary>
    /// A link's name, read from its address (the Mac's LinkName, Sources/CadenceCore/Model/LinkName.swift): "PR #88" for a pull
    /// request, the key for a browse link, the host for anything else, and the address itself when it has no host to name.
    /// </summary>
    public static string LinkName(string url)
    {
        ArgumentNullException.ThrowIfNull(url);
        var parts = Uri.TryCreate(url, UriKind.Absolute, out var parsed) ? parsed : null;
        var segments = (parts?.AbsolutePath ?? string.Empty)
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        var pull = Array.IndexOf(segments, "pull");
        if (pull >= 0 && pull + 1 < segments.Length && segments[pull + 1].Length > 0
            && segments[pull + 1].All(c => c is >= '0' and <= '9'))
        {
            return $"PR #{segments[pull + 1]}";
        }

        var browse = Array.IndexOf(segments, "browse");
        if (browse >= 0 && browse + 1 < segments.Length) return segments[browse + 1];

        return parts is { Host.Length: > 0 } ? parts.Host : url;
    }
}
