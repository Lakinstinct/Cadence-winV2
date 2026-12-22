// Port of Sources/CadenceUI/Window/Today/TodayBandModel.swift's FailureCopy at b720f224: the table that turns a store failure
// into the words a person reads and the two things they can do about it (docs/SPEC.md 4.6).
//
// The table is the Swift file's, entry for entry, including which failures are a stop and which are a wait. The one change is
// the machine's name: the Mac says "Your Mac is out of space.", and a sentence about this computer's disk says PC here, as
// every other machine-named sentence in this port does.

using Cadence.Contracts;

namespace Cadence.DesignSystem.Today;

/// <summary>Why the store could not be read. The same set the Mac's <c>StoreFailure.Kind</c> has, so a surface can pick the right card.</summary>
public enum StoreFailureKind
{
    /// <summary>There is no store yet: a first run, not a problem.</summary>
    Missing,
    Busy,
    NewerSchema,
    Denied,
    DiskFull,
    Corrupt,
    /// <summary>The ledger refused what was asked: a rule, or a task or entry that does not exist.</summary>
    Invalid,
    Other,
}

/// <summary>The things a failure card can offer. Not every failure offers the same two.</summary>
public enum FailureAction
{
    TryAgain,
    CopyText,
    ShowFolder,
    RunDoctor,
    UpdateSteps,
    Quit,
    RestoreBackup,
    ShowDamagedFile,
}

/// <summary>A stop is written in <c>warn</c>; anything else is a label.</summary>
public enum FailureTone { Stop, Wait }

/// <summary>
/// One failure, as the table names it: a label, a title, a body, two actions and a tone. Nothing here reads the store; it
/// only says what to show for a kind that something else already decided.
/// </summary>
public sealed record FailureCopy(
    StoreFailureKind Kind,
    string Label,
    string Title,
    string Body,
    FailureAction Primary,
    FailureAction Secondary,
    FailureTone Tone)
{
    /// <summary>The words on an action's button.</summary>
    public static string ActionTitle(FailureAction action) => action switch
    {
        FailureAction.TryAgain => "Try again",
        FailureAction.CopyText => "Copy my text",
        FailureAction.ShowFolder => "Show the folder",
        FailureAction.RunDoctor => "Run cadence doctor",
        FailureAction.UpdateSteps => "See update steps",
        FailureAction.Quit => "Quit Cadence",
        FailureAction.RestoreBackup => "Restore from backup",
        FailureAction.ShowDamagedFile => "Show the damaged file",
        _ => action.ToString(),
    };

    /// <summary>The card for a kind. Every kind has words: there is no kind that draws nothing.</summary>
    public static FailureCopy For(StoreFailureKind kind) => kind switch
    {
        StoreFailureKind.Busy => new(kind,
            "Store busy past the 3 s timeout", "Your log is busy right now.", "Your text is kept.",
            FailureAction.TryAgain, FailureAction.CopyText, FailureTone.Wait),
        StoreFailureKind.DiskFull => new(kind,
            "Disk full", "Your PC is out of space.", "The text is kept until you free some.",
            FailureAction.TryAgain, FailureAction.CopyText, FailureTone.Wait),
        StoreFailureKind.NewerSchema => new(kind,
            "Schema newer than the app", "This log was updated by a newer Cadence.",
            "The app will not read or change it until you update.",
            FailureAction.UpdateSteps, FailureAction.Quit, FailureTone.Stop),
        StoreFailureKind.Corrupt => new(kind,
            "Corrupt, missing or broken chain", "Your log did not pass its integrity check.",
            "Writing stopped; nothing is overwritten.",
            FailureAction.RestoreBackup, FailureAction.ShowDamagedFile, FailureTone.Stop),
        _ => new(kind,
            "Sandbox denied or unreadable", "Cadence cannot open its log.",
            "Nothing has been changed, and it will not fall back to another location.",
            FailureAction.ShowFolder, FailureAction.RunDoctor, FailureTone.Stop),
    };

    /// <summary>
    /// The kind an error is, by the Mac's own reading: the code first, then the message's own words for an I/O failure that
    /// only says what the system said.
    /// </summary>
    public static StoreFailureKind KindOf(CadenceError? error)
    {
        if (error is null) return StoreFailureKind.Other;
        switch (error.Kind)
        {
            case CadenceErrorKind.Busy: return StoreFailureKind.Busy;
            case CadenceErrorKind.NewerSchema: return StoreFailureKind.NewerSchema;
            case CadenceErrorKind.Denied: return StoreFailureKind.Denied;
            case CadenceErrorKind.DiskFull: return StoreFailureKind.DiskFull;
            case CadenceErrorKind.Corrupt: return StoreFailureKind.Corrupt;
            case CadenceErrorKind.Missing: return StoreFailureKind.Missing;
            default:
                var text = (error.Message + " " + (error.Detail ?? "")).ToLowerInvariant();
                // The Mac reads "full"; Windows' own I/O failure says "There is not enough space on the disk", so both spellings
                // of the same condition are read here. Nothing else about the reading changes.
                if (text.Contains("full") || text.Contains("no space") || text.Contains("not enough space")) return StoreFailureKind.DiskFull;
                if (text.Contains("permission") || text.Contains("not permitted") || text.Contains("authoriz") || text.Contains("unable to open"))
                    return StoreFailureKind.Denied;
                if (text.Contains("malformed") || text.Contains("not a database") || text.Contains("corrupt")) return StoreFailureKind.Corrupt;
                return StoreFailureKind.Other;
        }
    }
}
