namespace Cadence.Contracts;

/// <summary>A ticket key and how it counts.</summary>
public sealed record TicketDto(string Key, bool SelfInitiated);

/// <summary>A link on an entry, resolved to a title where a collector saw one.</summary>
public sealed record LinkDto(string Url, string? Title = null);

/// <summary>An entry, as the log, the found list and a proof show it.</summary>
public sealed record EntryDto(
    string Id,
    DateOnly Day,
    EntryKind Kind,
    Family Family,
    string Title,
    DateTimeOffset? OccurredAt,
    int? DurationSeconds,
    int Quantity,
    TicketDto? Ticket,
    IReadOnlyList<LinkDto> Links,
    IReadOnlyList<string> Tags,
    Origin Origin,
    string? Source,
    string? SourceRef,
    EntryStatus Status,
    bool Backfilled,
    bool AfterSeal,
    ExportPolicy ExportPolicy,
    string? Note = null);

/// <summary>One version of an entry. Edits add a version; nothing is overwritten.</summary>
public sealed record EntryVersionDto(
    string EntryId,
    int Version,
    DateTimeOffset At,
    string Actor,
    string Change);

/// <summary>One page of the log. Pages are whole days, so a day never splits across two.</summary>
public sealed record EntryPageDto(IReadOnlyList<EntryDto> Items, DateOnly? Before);

/// <summary>A token the capture parser recognised in a line.</summary>
public enum CaptureChipType { Kind, Ticket, Link, Time, Day, Duration, Count, Tag }

/// <summary>One chip of a parsed line.</summary>
public sealed record CaptureChipDto(
    CaptureChipType Type,
    string Text,
    string Value,
    bool Editable,
    string? Detail = null,
    Family? Family = null,
    bool IsFigure = false,
    // Where the chip's own words sit in the line, as UTF-16 offsets - the unit a C# string is indexed in. Null for a chip that
    // is not words in the line: the kind, and a time that reads "now". Without this a chip edit could only search the line for
    // the chip's text and hope it found the right occurrence, which is what left UI-CAP-13 and the inline half of UI-CAP-05 open.
    int? Start = null,
    int? Length = null);

/// <summary>What a capture looks like it duplicates, so the bar can offer Link them or Log separately.</summary>
public sealed record DuplicateOfferDto(string EntryId, string Title, DateOnly Day, EntryKind Kind, string Message = "");

/// <summary>The parser's answer: the chips, and any duplicate it wants the person to decide about.</summary>
public sealed record CaptureParseDto(
    IReadOnlyList<CaptureChipDto> Chips,
    IReadOnlyList<DuplicateOfferDto> DuplicateOffers);

/// <summary>A line to log, with the kind the person picked outside the line, if any.</summary>
public sealed record CaptureRequestDto(
    string Id,
    string Text,
    EntryKind? KindHint = null,
    DateOnly? Day = null,
    DateTimeOffset? OccurredAt = null,
    bool Backfilled = false) : CadenceRequest(Id);

/// <summary>A change to an entry. Null fields are left as they are.</summary>
public sealed record UpdateEntryRequest(
    string Id,
    string EntryId,
    string? Title = null,
    EntryKind? Kind = null,
    string? Ticket = null,
    IReadOnlyList<LinkDto>? Links = null,
    IReadOnlyList<string>? Tags = null,
    ExportPolicy? ExportPolicy = null) : CadenceRequest(Id);

/// <summary>An entry proposed by an agent, dictation or a backfill, waiting in the Inbox.</summary>
public sealed record InboxItemDto(
    string Id,
    Family Family,
    string Title,
    DateOnly Day,
    DateTimeOffset? OccurredAt,
    string Why,
    Origin Origin);

/// <summary>What accepting or dismissing a set of proposals did.</summary>
public sealed record InboxResultDto(IReadOnlyList<string> Accepted, IReadOnlyList<InboxRefusalDto> Refused);

/// <summary>One proposal that was not accepted, and why.</summary>
public sealed record InboxRefusalDto(string Id, string Reason);
