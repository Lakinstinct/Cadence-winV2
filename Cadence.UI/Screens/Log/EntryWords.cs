using Cadence.Contracts;

namespace Cadence.UI.Screens.Log;

/// <summary>
/// The words the Log uses for the core's own enumerations (the Mac's <c>EntryWords</c> and <c>CaptureAdapter.kindName</c>).
///
/// The methods are suffixed with "Name" because a method called <c>Family</c> or <c>Origin</c> shadows the enum type of
/// the same name inside its own body, and every switch arm then fails to compile with CS0119. That cost a run.
///
/// An enum's name is not a word anyone reads: the detail line was printing "PrMerged" and "SelfReported" where the Mac
/// says "PR merged" and "Self-reported". Every screen that shows one of these values goes through here, so the two
/// screens cannot drift apart again.
/// </summary>
public static class EntryWords
{
    /// <summary>The family as a chip and a detail line read it: "AI", not "Ai".</summary>
    public static string FamilyName(Family family) => family switch
    {
        Family.Ai => "AI",
        Family.Presence => "Presence and notes",
        _ => family.ToString(),
    };

    /// <summary>The kind as the Log names it, in the Mac's own words.</summary>
    public static string KindName(EntryKind kind) => kind switch
    {
        EntryKind.PrOpened => "PR opened",
        EntryKind.PrMerged => "PR merged",
        EntryKind.Shipped => "Shipped",
        EntryKind.WorkDone => "Work done",
        EntryKind.ReviewGiven => "Review",
        EntryKind.DocReviewed => "Doc reviewed",
        EntryKind.InitiativeStarted => "Initiative",
        EntryKind.InitiativeProgress => "Initiative progress",
        EntryKind.IncidentHandled => "Incident",
        EntryKind.OncallShift => "On call",
        EntryKind.DiscussionRaised => "Discussion",
        EntryKind.DecisionChallenged => "Decision challenged",
        EntryKind.MeetingLed => "Meeting led",
        EntryKind.Mentoring => "Mentoring",
        EntryKind.DocWritten => "Doc",
        EntryKind.GenaiSession => "AI session",
        EntryKind.GenaiUsage => "AI usage",
        EntryKind.PresenceSpan => "Presence",
        EntryKind.MeetingAttended => "Meeting",
        EntryKind.Note => "Note",
        _ => kind.ToString(),
    };

    /// <summary>The origin as a detail row reads it: "Self-reported", not "SelfReported".</summary>
    public static string OriginName(Origin origin) => origin switch
    {
        Origin.SelfReported => "Self-reported",
        _ => origin.ToString(),
    };

    /// <summary>The origin as its filter chip reads it.</summary>
    public static string OriginChipName(Origin origin) => OriginName(origin);

    /// <summary>The status as a detail row reads it.</summary>
    public static string StatusName(EntryStatus status) => status.ToString();
}
