namespace Cadence.Contracts;

/// <summary>How loud the app is.</summary>
public enum SoundLevel { Off, Subtle, Full }

/// <summary>A reminder the app schedules.</summary>
public enum ReminderKind { Plan, Wrap }

/// <summary>One reminder: a kind, a time or a rule relative to the day's start.</summary>
public sealed record ReminderDto(ReminderKind Kind, string? At = null, string? After = null);

/// <summary>A collector as the config declares it.</summary>
public sealed record CollectorConfigDto(
    string Name,
    bool Enabled,
    string? Builtin,
    IReadOnlyList<string> Command,
    IReadOnlyDictionary<string, string> Env,
    int? EveryMinutes,
    IReadOnlyList<string> At);

/// <summary>The ticket rules the classifier uses.</summary>
public sealed record TicketRulesDto(string Pattern, string SelfInitiated, int TitleWindow);

/// <summary>The whole config, typed. Settings reads this and writes it back through a patch.</summary>
public sealed record ConfigDto(
    SoundLevel Sounds,
    IReadOnlyList<ReminderDto> Reminders,
    IReadOnlyList<CollectorConfigDto> Collectors,
    TicketRulesDto Tickets,
    int DayBoundaryHour,
    int DayBoundaryMinute,
    bool NotificationTitles,
    IReadOnlyList<string> WrapTimes,
    string HotkeyCapture,
    string HotkeyQuickNote,
    string HotkeyDiscreet);

/// <summary>Only the keys that changed. Anything null is left alone.</summary>
public sealed record ConfigPatchDto(
    SoundLevel? Sounds = null,
    IReadOnlyList<ReminderDto>? Reminders = null,
    TicketRulesDto? Tickets = null,
    int? DayBoundaryHour = null,
    int? DayBoundaryMinute = null,
    bool? NotificationTitles = null,
    IReadOnlyList<string>? WrapTimes = null,
    string? HotkeyCapture = null,
    string? HotkeyQuickNote = null,
    string? HotkeyDiscreet = null);

/// <summary>A collector as the Sources pane shows it, with the exact command that was approved.</summary>
public sealed record CollectorStatusDto(
    string Name,
    string Title,
    string Executable,
    IReadOnlyList<string> Argv,
    IReadOnlyList<string> EnvKeys,
    string Reads,
    CollectorState State,
    SourceAction Action,
    string StateText,
    DateTimeOffset? LastSync = null,
    int FailuresInARow = 0);

/// <summary>What a collector run did.</summary>
public sealed record CollectorRunDto(
    string RunId,
    IReadOnlyDictionary<string, int> Counts,
    IReadOnlyList<CollectorRunErrorDto> Errors);

/// <summary>One collector's error from a run.</summary>
public sealed record CollectorRunErrorDto(string Collector, string Message);

/// <summary>Whether capture is paused, and until when.</summary>
public sealed record PauseStateDto(bool Paused, DateTimeOffset? Until, string? Reason);

/// <summary>One presence span: a start, an end and what happened between them.</summary>
public sealed record PresenceSpanDto(
    string Id,
    DateOnly Day,
    DateTimeOffset Start,
    DateTimeOffset? End,
    bool Locked,
    int IdleSeconds,
    string? SessionEvent);

/// <summary>What importing the presence spool did.</summary>
public sealed record PresenceImportDto(int Imported, int DuplicatesSkipped);

/// <summary>
/// A notification the app should schedule. <paramref name="Id"/> is the core's own identifier for it, so the app can tell
/// which notification was tapped and can remove one that is no longer wanted; <paramref name="Day"/> is the day it is about,
/// which is what a tap routes to. It is null only for a notice about a source, which is about no day.
/// </summary>
public sealed record PlannedNotificationDto(
    string Id,
    NotificationCategory Category,
    DateOnly? Day,
    DateTimeOffset At,
    string Title,
    string Body,
    IReadOnlyList<NotificationAction> Actions);

/// <summary>The notification plan for the next week, told `now` by the caller.</summary>
public sealed record NotificationPlanDto(IReadOnlyList<PlannedNotificationDto> Scheduled);

/// <summary>What housekeeping last did.</summary>
public sealed record HousekeepingDto(DateTimeOffset? LastBackup, int BackupCount, long LogBytes);

/// <summary>One backup on disk.</summary>
public sealed record BackupDto(string Path, DateOnly Day, long Bytes, bool Weekly);

/// <summary>One doctor check and its outcome.</summary>
public sealed record DoctorCheckDto(string Id, string Status, string Detail);

/// <summary>The doctor's report.</summary>
public sealed record DoctorDto(IReadOnlyList<DoctorCheckDto> Checks);

/// <summary>What rebuilding the projections produced.</summary>
public sealed record RebuildDto(int Events, int Entries, int Tasks, int Spans);

/// <summary>The store as the Data pane describes it: a display path, a size and its backups.</summary>
public sealed record StoreFactsDto(string FolderDisplay, long? Bytes, IReadOnlyList<BackupDto> Backups, bool EncryptedAtRest);

/// <summary>What the app talks to, for the About pane. On Windows these are measured, never assumed.</summary>
public sealed record PrivacyFactsDto(
    string NetworkSummary,
    string ApprovedSourcesNetwork,
    bool Isolated,
    string IsolationDetail,
    string Fonts);

/// <summary>One change to the store. The stream coalesces: at most ten a second, and always a final one.</summary>
public sealed record ChangeEvent(ChangeType Type, long Seq, DateTimeOffset At);
