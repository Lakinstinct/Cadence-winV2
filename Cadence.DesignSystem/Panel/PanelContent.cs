using System.Globalization;
using Cadence.Contracts;
using TaskStatus = Cadence.Contracts.TaskStatus;

namespace Cadence.DesignSystem.Panel;

/// <summary>
/// Everything the panel reads, already taken from the store and the app (the Mac's <c>Panel/PanelContent.swift</c>,
/// <c>PanelInput</c>). Titles arrive as they may be shown, so discreet mode has already been applied before this point.
/// </summary>
public sealed class PanelInput
{
    /// <summary>Null before the first read.</summary>
    public DayStoryDto? Story { get; set; }

    public DateOnly Date { get; set; }

    /// <summary>The day's plan, in plan order.</summary>
    public IReadOnlyList<PlanTaskDto> Plan { get; set; } = [];

    /// <summary>Tasks carried in while the plan is not committed.</summary>
    public IReadOnlyList<PlanTaskDto> Carried { get; set; } = [];

    /// <summary>The task whose tick waits for Undo.</summary>
    public string? Held { get; set; }

    /// <summary>Items logged today (docs/SPEC.md section 5.1).</summary>
    public int Items { get; set; }

    /// <summary>Local clock time of the first activity, such as "09:41".</summary>
    public string? StartedAt { get; set; }

    /// <summary>Local clock time of today's seal.</summary>
    public string? SealedAt { get; set; }

    /// <summary>Local clock time capture resumes, when it was paused until a time.</summary>
    public string? PausedUntil { get; set; }

    public PanelBehind? Behind { get; set; }

    /// <summary>A wrap-up reminder has passed today.</summary>
    public bool ReminderPassed { get; set; }

    /// <summary>Why the last write failed, while it stands.</summary>
    public string? Issue { get; set; }

    /// <summary>Tempo shows: on in Settings and not discreet.</summary>
    public bool ShowsTempo { get; set; } = true;
}

/// <summary>The source that is behind, and when it last synced.</summary>
public sealed record PanelBehind(string Source, string LastSync);

public enum PanelActionKind
{
    FinishSetup,
    PlanDay,
    PlanToday,
    /// <summary>Wrap up, with the planned tasks still open.</summary>
    WrapUp,
    SealAsEmpty,
    LastWeekRecap,
    Fix,
}

/// <summary>
/// The one action the day needs, with <c>Ctrl+Enter</c> (docs/SPEC.md section 4.2). It carries the open count because
/// the wrap-up button says it: "Wrap up, 2 open".
/// </summary>
public readonly record struct PanelAction(PanelActionKind Kind, int Open = 0)
{
    public string Title => Kind switch
    {
        PanelActionKind.FinishSetup => "Finish setting up",
        PanelActionKind.PlanDay => "Plan your day",
        PanelActionKind.PlanToday => "Plan today",
        PanelActionKind.WrapUp => Open > 0 ? $"Wrap up, {Open} open" : "Wrap up",
        PanelActionKind.SealAsEmpty => "Seal as empty",
        PanelActionKind.LastWeekRecap => "See last week's recap",
        PanelActionKind.Fix => "Open Cadence to fix",
        _ => throw new ArgumentOutOfRangeException(nameof(Kind)),
    };

    /// <summary>
    /// The panel table of docs/SPEC.md section 4.2. <paramref name="planned"/> is the size of the plan;
    /// <paramref name="open"/> its tasks still open as shown.
    /// </summary>
    public static PanelAction? Choose(DayState state, int planned, int open, bool reminderPassed = false)
    {
        // A passed reminder offers Wrap up whatever outranked wrap-up due, so a learning, on-call or behind day can still
        // be closed from the panel (the Mac's decision of 2026-11-02).
        if (reminderPassed && planned > 0 && CanWrap(state)) return new PanelAction(PanelActionKind.WrapUp, open);

        return state switch
        {
            DayState.StoreProblem => new PanelAction(PanelActionKind.Fix),
            DayState.FirstRun => new PanelAction(PanelActionKind.FinishSetup),
            DayState.Sealed or DayState.EditedAfterWrapUp => new PanelAction(PanelActionKind.LastWeekRecap),
            DayState.Paused or DayState.Leave or DayState.Sick or DayState.Holiday or DayState.Weekend => null,
            DayState.WrapUpDue or DayState.PlanSettled => new PanelAction(PanelActionKind.WrapUp, open),
            DayState.NothingLogged => new PanelAction(PanelActionKind.SealAsEmpty),
            DayState.YesterdayOpen => planned == 0 ? new PanelAction(PanelActionKind.PlanToday) : null,
            DayState.ClosedUnsealed or DayState.FirstSync or DayState.Learning or DayState.SourceBehind
                or DayState.OnCall or DayState.Morning or DayState.Planned or DayState.InRhythm
                or DayState.MoreThanUsual or DayState.FewerThanUsual => planned == 0 ? new PanelAction(PanelActionKind.PlanDay) : null,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "No panel row for this state."),
        };
    }

    /// <summary>The states a passed reminder may close, which are the ones wrap-up does not already outrank.</summary>
    private static bool CanWrap(DayState state) => state is DayState.Learning or DayState.FirstSync or DayState.SourceBehind
        or DayState.OnCall or DayState.YesterdayOpen or DayState.ClosedUnsealed;
}

/// <summary>One row of the plan area.</summary>
public sealed record PanelRow(string Id, string Title, TaskStatus Status, bool Tickable, bool Held);

/// <summary>"2 of 5", or "Logged, 2 of 5" while a tick waits for Undo.</summary>
public readonly record struct PanelCount(int Done, int Planned, bool Held)
{
    public string Text => Held ? $"Logged, {Done} of {Planned}" : $"{Done} of {Planned}";
}

public enum PanelNoteButton { Resume, Sources, OpenCadence }

/// <summary>The short note under the header, and the one button it offers.</summary>
public sealed record PanelNote(string Text, PanelNoteButton Button)
{
    public string ButtonTitle => Button switch
    {
        PanelNoteButton.Resume => "Resume",
        PanelNoteButton.Sources => "Sources",
        PanelNoteButton.OpenCadence => "Open Cadence",
        _ => throw new ArgumentOutOfRangeException(nameof(Button)),
    };
}

public enum PanelAreaKind { Plan, Carried, Enjoy, NoPlan, None }

/// <summary>What sits between the note and the log field.</summary>
public sealed record PanelArea(
    PanelAreaKind Kind,
    IReadOnlyList<PanelRow> Rows,
    int More = 0,
    PanelCount? Count = null,
    bool Sealed = false)
{
    public static readonly PanelArea Enjoy = new(PanelAreaKind.Enjoy, []);
    public static readonly PanelArea NoPlan = new(PanelAreaKind.NoPlan, []);
    public static readonly PanelArea None = new(PanelAreaKind.None, []);

    public static PanelArea ForPlan(IReadOnlyList<PanelRow> rows, int more, PanelCount count, bool isSealed) =>
        new(PanelAreaKind.Plan, rows, more, count, isSealed);

    public static PanelArea ForCarried(IReadOnlyList<PanelRow> rows) => new(PanelAreaKind.Carried, rows);

    public string? Title => Kind switch
    {
        PanelAreaKind.Plan => Sealed ? "Plan, sealed" : "Today's plan",
        PanelAreaKind.Carried => "Carried from yesterday",
        _ => null,
    };

    public string? MoreText => Kind == PanelAreaKind.Plan && More > 0 ? $"{More} more in Today" : null;
}

/// <summary>
/// The menu-bar panel as data (docs/SPEC.md section 4.2): what the header says, which note shows, what the plan area
/// holds, the count, the log field and the one action. Pure, so every row of the panel table is tested without a window.
/// </summary>
public sealed class PanelContent
{
    /// <summary>Up to this many plan rows, then "N more in Today".</summary>
    public const int Rows = 6;

    public const string EnjoyText = "Enjoy the day.";
    public const string WorkingAfterAll = "Working after all";
    public const string NoPlanText = "No plan yet.";
    public const string LogPlaceholder = "Log something";
    public const string LoggedPlaceholder = "Logged. Anything else?";
    public const string LogOffPlaceholder = "Logging is off until the log is fixed";

    public DayState? State { get; }
    public string Headline { get; }
    public string Line { get; }
    public PanelNote? Note { get; }
    public PanelArea Area { get; }
    public bool LogEnabled { get; }
    public PanelAction? Action { get; }
    public bool ShowsDayOff { get; }
    public bool ShowsTempo { get; }

    /// <summary>
    /// The Tempo pose the core's own mapping picked for this day, or empty when it sent none. The panel draws this and never
    /// decides it: a second mapping here would let a Windows day show a different character from the Mac's for the same day.
    /// </summary>
    public string Pose { get; }

    public PanelContent(PanelInput input, CultureInfo? culture = null)
    {
        var state = input.Story?.State;
        var problem = state == DayState.StoreProblem;
        var sealedState = state is DayState.Sealed or DayState.EditedAfterWrapUp;
        var off = state is { } s && IsOff(s);

        State = state;
        Headline = input.Story?.Headline ?? string.Empty;
        Line = LineFor(input, culture ?? CultureInfo.CurrentCulture);
        Note = NoteFor(input);
        LogEnabled = !problem;

        var shown = new List<TaskStatus>(input.Plan.Count);
        foreach (var task in input.Plan) shown.Add(input.Held == task.Id ? TaskStatus.Done : task.Status);
        var open = shown.Count(status => status == TaskStatus.Open);

        if (problem)
        {
            Area = PanelArea.None;
        }
        else if (input.Plan.Count > 0)
        {
            var rows = new List<PanelRow>();
            for (var index = 0; index < Math.Min(Rows, input.Plan.Count); index++)
            {
                var task = input.Plan[index];
                var status = shown[index];
                rows.Add(new PanelRow(
                    task.Id,
                    task.Title,
                    status,
                    Tickable: !sealedState && status == TaskStatus.Open,
                    Held: input.Held == task.Id));
            }

            var done = shown.Count(status => status == TaskStatus.Done);
            Area = PanelArea.ForPlan(rows, Math.Max(0, input.Plan.Count - Rows), new PanelCount(done, input.Plan.Count, input.Held is not null), sealedState);
        }
        else if (off)
        {
            Area = PanelArea.Enjoy;
        }
        else if (input.Carried.Count > 0)
        {
            var rows = new List<PanelRow>();
            for (var index = 0; index < Math.Min(Rows, input.Carried.Count); index++)
            {
                var task = input.Carried[index];
                rows.Add(new PanelRow(task.Id, task.Title, TaskStatus.Open, Tickable: false, Held: false));
            }

            Area = PanelArea.ForCarried(rows);
        }
        else
        {
            Area = PanelArea.NoPlan;
        }

        Action = state is { } chosen ? PanelAction.Choose(chosen, input.Plan.Count, open, input.ReminderPassed) : null;
        ShowsDayOff = state is not null && !off && !sealedState && !problem;
        ShowsTempo = input.ShowsTempo;
        Pose = input.Story?.Pose ?? string.Empty;
    }

    /// <summary>Leave, sick, holiday and the weekend: nothing is expected.</summary>
    public static bool IsOff(DayState state) => state is DayState.Leave or DayState.Sick or DayState.Holiday or DayState.Weekend;

    /// <summary>The header's one short line.</summary>
    private static string LineFor(PanelInput input, CultureInfo culture)
    {
        var items = input.Items == 1 ? "1 item" : $"{input.Items} items";
        switch (input.Story?.State)
        {
            case DayState.StoreProblem:
                return "Nothing can be saved until this is fixed.";
            case { } state when IsOff(state):
                return "Nothing expected today.";
            case DayState.Sealed:
            case DayState.EditedAfterWrapUp:
                // A sealed day with no time to show says so as a sentence. The Mac prints a dash here, and a dash where a
                // time belongs reads as a fault on a shipped surface rather than as a fact about the day.
                return input.SealedAt is { } sealedAt
                    ? $"Sealed at {sealedAt}, {items} logged."
                    : $"Sealed, {items} logged.";
            default:
                if (input.StartedAt is { } start) return $"{items} logged since {start}.";
                return DateLine(input.Date, culture);
        }
    }

    /// <summary>The date in the system's own words, such as "Thursday 29 Oct.".</summary>
    public static string DateLine(DateOnly date, CultureInfo culture) =>
        date.ToDateTime(TimeOnly.MinValue).ToString("dddd d MMM", culture) + ".";

    private static PanelNote? NoteFor(PanelInput input)
    {
        if (input.Issue is { } issue)
        {
            var words = issue.EndsWith('.') ? issue[..^1] : issue;
            var lowered = words.Length == 0 ? words : char.ToLowerInvariant(words[0]) + words[1..];
            return new PanelNote($"Not saved: {lowered}.", PanelNoteButton.OpenCadence);
        }

        switch (input.Story?.State)
        {
            case DayState.Paused:
                var text = input.PausedUntil is { } until ? $"Capture paused until {until}." : "Capture paused.";
                return new PanelNote(text, PanelNoteButton.Resume);
            case DayState.SourceBehind:
                if (input.Behind is not { } behind) return null;
                return new PanelNote($"{behind.Source} last synced at {behind.LastSync}.", PanelNoteButton.Sources);
            default:
                return null;
        }
    }
}
