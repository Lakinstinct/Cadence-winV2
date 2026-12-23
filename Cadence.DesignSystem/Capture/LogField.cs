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

    /// <summary>The kinds the menu leaves out because the app measures them rather than a person typing them: the Mac's own set
    /// (LogContent.swift:371, <c>measured</c>), so a menu cannot offer a kind nothing can be logged as.</summary>
    private static readonly EntryKind[] Measured =
        [EntryKind.PresenceSpan, EntryKind.GenaiSession, EntryKind.GenaiUsage];

    /// <summary>
    /// The family a kind belongs to, which is the dot's colour on the chip (the Mac's <c>EntryKind.defaultFamily</c>,
    /// EntryKind.swift:24-34). Presence and notes are the family of everything that is not work, and they draw in ink.
    /// </summary>
    public static Family FamilyOf(EntryKind kind) => kind switch
    {
        EntryKind.PrOpened or EntryKind.PrMerged or EntryKind.Shipped or EntryKind.WorkDone => Family.Delivery,
        EntryKind.ReviewGiven or EntryKind.DocReviewed => Family.Review,
        EntryKind.InitiativeStarted or EntryKind.InitiativeProgress => Family.Initiative,
        EntryKind.IncidentHandled or EntryKind.OncallShift => Family.Ownership,
        EntryKind.DiscussionRaised or EntryKind.DecisionChallenged or EntryKind.MeetingLed or EntryKind.Mentoring
            or EntryKind.DocWritten => Family.Leadership,
        EntryKind.GenaiSession or EntryKind.GenaiUsage => Family.Ai,
        _ => Family.Presence,
    };

    /// <summary>One family's kinds, in the menu's own order.</summary>
    public sealed record KindGroup(Family Family, IReadOnlyList<EntryKind> Kinds);

    /// <summary>
    /// The kinds a person logs, under their work kind, in the order the enum declares them: the Mac's
    /// <c>TitleEdit.kindsByFamily</c> (LogContent.swift:373-376). A family with nothing left to offer is not in the list, so the
    /// menu cannot draw an empty heading.
    /// </summary>
    public static IReadOnlyList<KindGroup> KindsByFamily { get; } =
        Enum.GetValues<Family>()
            .Select(family => new KindGroup(
                family,
                Enum.GetValues<EntryKind>().Where(kind => FamilyOf(kind) == family && !Measured.Contains(kind)).ToArray()))
            .Where(group => group.Kinds.Count > 0)
            .ToArray();

    /// <summary>"Kind, Review. Change kind" - what the chip says to a screen reader, in the Mac's words.</summary>
    public static string KindVoice(string kindName) => $"Kind, {kindName}. Change kind";

    /// <summary>"Link, PR #88" - the link chip's name for a screen reader; in discreet mode the words alone, which are already
    /// all there is to say.</summary>
    public static string LinkVoice(string chip, bool discreet) => discreet ? chip : $"Link, {chip}";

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
        // The core's own adapter already names a link ("PR #88"), and the capture bar draws that name as it comes. A name is
        // therefore taken as it is; only an address is named here, which is what the Log's rows hold.
        var first = links[0];
        var name = discreet
            ? "Link"
            : Uri.TryCreate(first, UriKind.Absolute, out _) ? LinkName(first) : first;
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
