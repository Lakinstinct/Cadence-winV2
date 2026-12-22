namespace Cadence.Contracts;

/// <summary>A plan task as the interface shows it.</summary>
public sealed record PlanTaskDto(
    string Id,
    DateOnly Day,
    int Position,
    string Title,
    Origin Origin,
    TaskStatus Status,
    DateTimeOffset? PlannedAt = null,
    string? Ticket = null,
    SlipReason? SlipReason = null,
    string? ReasonNote = null,
    int? EstimateMin = null);

/// <summary>The day's plan as a ring: what was planned and how each part resolved.</summary>
public sealed record DayRingDto(
    int Planned,
    int Done,
    int Slipped,
    int Dropped,
    IReadOnlyList<TaskStatus> Beads);

/// <summary>The story every surface reads: one state, a headline, a sentence and a voice line.</summary>
/// <summary>
/// The day's story as the core tells it. <c>Pose</c> is the Tempo pose the core's own mapping picks for this state (the Mac's
/// <c>TempoPose.name(for:)</c>); it is empty when the core did not send one, which is not the same as a pose, so the panel
/// draws no character rather than guessing one and a Windows build can never show a different character from the Mac's.
/// </summary>
public sealed record DayStoryDto(
    DayState State,
    string World,
    string Headline,
    string Sentence,
    string Voice,
    string Pose = "");

/// <summary>An on-call range. A range, not a flag: on-call begins and ends.</summary>
public sealed record OnCallRangeDto(DateTimeOffset From, DateTimeOffset To);

/// <summary>One day's seals and reopenings, oldest first.</summary>
public sealed record DayHistoryLineDto(DateOnly Day, string Kind, DateTimeOffset At, string? Actor = null);

/// <summary>A streak, or nothing when it could not be worked out.</summary>
public sealed record StreakDto(int SealedWorkdays, DateOnly? LastSealed = null);

/// <summary>The day as the tray mark, the panel and Today need it. Every field is something the store said.</summary>
public sealed record DayStateDto(
    DateOnly Date,
    DayKind Kind,
    string? KindLabel,
    OnCallRangeDto? OnCall,
    DateTimeOffset? StartedAt,
    DateTimeOffset? SealedAt,
    IReadOnlyList<PlanTaskDto> Tasks,
    DayRingDto Ring,
    StreakDto? Streak,
    DayStoryDto Story,
    DayContextDto? Context = null,
    IReadOnlyList<DayMetricDto>? Metrics = null,
    TodayBandDto? Band = null,
    IReadOnlyList<PlanTaskDto>? Carried = null,
    DayBehindDto? Behind = null,
    string? WrapUpReminder = null);

/// <summary>A source that is behind: its name, and the local clock time of its last run (the Mac's <c>DayStory.Behind</c>).</summary>
public sealed record DayBehindDto(string Source, string LastSync);

/// <summary>One part of a metric's value: a number and its small unit, as the numeral role sets it.</summary>
public sealed record DayMetricPartDto(string Number, string Unit = "");

/// <summary>
/// One of the day's four metric cards, from the core's own <c>TodayInput.metrics</c>: its label, the sentence it starts with,
/// its value, its comparison, its table twin and the line a screen reader reads. The picture is not sent yet, so a card drawn
/// from this has no chart on it.
/// </summary>
public sealed record DayMetricDto(
    string Label,
    string Sentence,
    IReadOnlyList<DayMetricPartDto> Value,
    string Comparison,
    IReadOnlyList<IReadOnlyList<string>> TableRows,
    string Voice);

/// <summary>One point of the rhythm band: a counted workday's items, and the usual range as it stood on that date.</summary>
public sealed record BandPointDto(DateOnly Date, int Items, int? UsualLow, int? UsualHigh, bool Inside);

/// <summary>
/// The rhythm band as values (the Mac's <c>TodayBand</c>): counted workdays before today, today's own count when there is one,
/// the usual range and the usual-by-now range, and the words that go with it. Null on the day means there is no band to draw,
/// which is not the same as an empty one.
/// </summary>
public sealed record TodayBandDto(
    IReadOnlyList<BandPointDto> History,
    DateOnly Date,
    int? Today,
    int UsualLow,
    int UsualHigh,
    int? ByNowLow,
    int? ByNowHigh,
    bool Stale,
    string Clock,
    string? Name,
    string Voice,
    string Legend,
    IReadOnlyList<IReadOnlyList<string>> TableRows);

/// <summary>The usual range: a fact about a count, computed from counted workdays only.</summary>
public sealed record RhythmDto(
    int CountedDays,
    int? UsualLow,
    int? UsualHigh,
    int? UsualByNowLow,
    int? UsualByNowHigh);

/// <summary>One day of AI use, with the source it came from.</summary>
public sealed record GenAiDayDto(int Sessions, int? Prompts, string Source);

/// <summary>This week's sealed workdays, Monday first, for the day-off card.</summary>
public sealed record WeekSealsDto(IReadOnlyList<DateOnly> Sealed, DateOnly WeekStart);

/// <summary>What the day holds besides its plan: entries, presence, the rhythm and the findings.</summary>
public sealed record DayContextDto(
    IReadOnlyList<EntryDto> Entries,
    IReadOnlyList<PresenceSpanDto> PresenceSpans,
    GenAiDayDto? GenAi,
    RhythmDto? Rhythm,
    IReadOnlyList<FindingDto> Findings,
    DateTimeOffset? FirstActivity,
    DateTimeOffset? LastActivity,
    WeekSealsDto? Week,
    int InboxCount);

/// <summary>The result of sealing a day.</summary>
public sealed record SealResultDto(DayStateDto Day, string WitnessCode, string? Standup);

/// <summary>A task the plan sheet suggests, with the reason it is suggested. Never empty.</summary>
public sealed record PlanSuggestionDto(string Title, string Reason, string? Ticket = null, Origin Origin = Origin.Collected);
