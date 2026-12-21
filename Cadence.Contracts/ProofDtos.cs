namespace Cadence.Contracts;

/// <summary>
/// What a range's proof would include, before anything is written. The numbers from <c>sealed_workdays</c> onwards are the
/// proof file's own summary, read from a proof the core built in memory: the cards then say what the export will say
/// rather than a second count made a different way.
/// </summary>
public sealed record ProofCoverageDto(
    RangeDto Range,
    int Entries,
    int WithTitles,
    int AsDigests,
    int AsHashes,
    int DaysSealed,
    int DaysOpen,
    int Events,
    int? SealedWorkdays,
    int? CountedWorkdays,
    int? PlanDone,
    int? Planned,
    IReadOnlyList<ProofPreviewItemDto> Preview);

/// <summary>
/// One item as the file lists it to a manager. The words arrive as the ledger spells them on the wire - a kind is
/// "pr.merged", a family "ai", an origin "self" - because those are the file's own values; <c>EntryWords</c> turns them
/// into what a person reads.
/// </summary>
public sealed record ProofPreviewItemDto(
    string EntryId,
    string Shown,
    string? Title,
    string? Ticket,
    string? Time,
    string Kind,
    string Family,
    string Origin,
    DateOnly Day)
{
    /// <summary>True when the file keeps the title back: notes and digest entries.</summary>
    public bool Redacted => Title is null;
}

/// <summary>A witness code the person copied, and where it went.</summary>
public sealed record WitnessDto(string Code, DateOnly Day, DateTimeOffset At, string? PostedTo = null);

/// <summary>The result of writing a proof file.</summary>
public sealed record ProofExportDto(
    string Path,
    long Bytes,
    IReadOnlyList<ProofCheckDto> Checks,
    string Summary);

/// <summary>The result of checking a file.</summary>
public sealed record ProofVerifyDto(
    bool Pass,
    IReadOnlyList<ProofCheckDto> Checks,
    IReadOnlyList<string> Failures,
    string Message);

/// <summary>One check inside a proof, its outcome, and what it does not prove.</summary>
public sealed record ProofCheckDto(string Id, string Label, bool Pass, string? Detail = null);
