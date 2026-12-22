namespace Cadence.Contracts;

/// <summary>The ledger's day kind. Closed set, mirroring the store.</summary>
public enum DayKind { Workday, Weekend, Holiday, LeavePlanned, LeaveUnplanned }

/// <summary>
/// The 23 day states of docs/SPEC.md section 5.2, in the order they rank. The order is load-bearing: the first match
/// decides the world, the words, Tempo's pose and the menu-bar mark.
/// </summary>
public enum DayState
{
    StoreProblem,
    Paused,
    Sealed,
    EditedAfterWrapUp,
    YesterdayOpen,
    ClosedUnsealed,
    Leave,
    Sick,
    Holiday,
    Weekend,
    FirstRun,
    FirstSync,
    Learning,
    SourceBehind,
    OnCall,
    WrapUpDue,
    NothingLogged,
    PlanSettled,
    Morning,
    Planned,
    InRhythm,
    MoreThanUsual,
    FewerThanUsual,
}

/// <summary>The kind of work an entry records. Closed set, mirroring the store.</summary>
public enum EntryKind
{
    PrOpened,
    PrMerged,
    Shipped,
    WorkDone,
    ReviewGiven,
    DocReviewed,
    InitiativeStarted,
    InitiativeProgress,
    IncidentHandled,
    OncallShift,
    DiscussionRaised,
    DecisionChallenged,
    MeetingLed,
    Mentoring,
    DocWritten,
    GenaiSession,
    GenaiUsage,
    PresenceSpan,
    MeetingAttended,
    Note,
}

/// <summary>The six work colours plus presence and notes.</summary>
public enum Family { Delivery, Review, Initiative, Ownership, Leadership, Ai, Presence }

/// <summary>Where an entry came from. It is set once and never changes, including after an edit.</summary>
public enum Origin { Observed, Collected, Agent, SelfReported }

/// <summary>An entry's state. A proposal counts for nothing until it is accepted.</summary>
public enum EntryStatus { Proposed, Accepted, Dismissed, Deleted }

/// <summary>A planned task's state. A moved task is recorded as slipped with its reason.</summary>
public enum TaskStatus { Open, Done, Slipped, Dropped }

/// <summary>Why a task moved to tomorrow.</summary>
public enum SlipReason { Reprioritised, Blocked, TooBig, WaitingOnSomeone }

/// <summary>How much of an entry a proof may carry.</summary>
public enum ExportPolicy { TitlesAndKeys, NotesAsDigests, ExcludedAsHash }

/// <summary>The nine Insights chapters, in the order they are shown.</summary>
public enum InsightsChapter { Plan, Streak, Consistency, Delivery, Reviews, Beyond, Slipped, DayShape, Ai }

/// <summary>The picture a chapter draws. A closed set, so the view picks a renderer without reading any text.</summary>
public enum ChartKind { PlanWeeks, StreakRoad, ConsistencyCalendar, SplitBar, WeekBars, Strata, SlipReasons, DayShape, CountTiles }

/// <summary>Which span a summary, a recap or the Insights page covers.</summary>
public enum RangeKind { Week, Month, Cycle, Custom, SinceDate }

/// <summary>A recap's kind.</summary>
public enum RecapKind { Weekly, Monthly, Cycle, OneOnOne }

/// <summary>What a collector is doing, as the Sources pane shows it.</summary>
public enum CollectorState { Ok, NeedsApproval, Failing, Off, Invalid }

/// <summary>The one action a source row offers.</summary>
public enum SourceAction { Approve, RunNow, Details }

/// <summary>A notification's category, matching the macOS categories.</summary>
public enum NotificationCategory { Plan, Wrap, Inbox, Source }

/// <summary>A notification's buttons.</summary>
public enum NotificationAction { PlanNow, PlanLater, PlanSkip, WrapUp, WrapLater, OpenSources }

/// <summary>A Windows session event the presence pipeline listens for.</summary>
public enum SessionEvent { Logon, Logoff, Lock, Unlock, Suspend, Resume, Shutdown, FirstActivity, LastActivity, TimeZoneChange }

/// <summary>A housekeeping job's health.</summary>
public enum JobHealth { Ok, Failing, Overdue }

/// <summary>The kind of a change event.</summary>
public enum ChangeType { StoreChanged }

/// <summary>What a tick on a task resolves it as.</summary>
public enum TaskResolution { Done, Slipped, Dropped, Moved }

/// <summary>
/// Whether the drive the log lives on is encrypted at rest. The Mac reads FileVault; this side reads BitLocker, and the state
/// is a closed set so a surface can never draw a blank where a promise about encryption belongs.
/// </summary>
public enum DiskEncryptionState
{
    /// <summary>Encryption's state could not be read, so the app says so rather than guessing either way.</summary>
    Unknown,
    /// <summary>The volume is fully encrypted.</summary>
    On,
    /// <summary>The volume is fully decrypted.</summary>
    Off,
}
