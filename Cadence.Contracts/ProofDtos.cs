namespace Cadence.Contracts;

/// <summary>What a range's proof would include, before anything is written.</summary>
public sealed record ProofCoverageDto(
    RangeDto Range,
    int Entries,
    int WithTitles,
    int AsDigests,
    int AsHashes,
    int DaysSealed,
    int DaysOpen,
    IReadOnlyList<ProofPreviewItemDto> Preview);

/// <summary>One entry as the manager would see it, under its export policy.</summary>
public sealed record ProofPreviewItemDto(
    string EntryId,
    string Shown,
    ExportPolicy Policy,
    Origin Origin,
    DateOnly Day);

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
