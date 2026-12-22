using Cadence.Contracts;
using TaskStatus = Cadence.Contracts.TaskStatus;

namespace Cadence.DesignSystem.Sheets;

/// <summary>
/// The day being wrapped up, as read when the sheet opened (the Mac's <c>WrapUpDay</c>).
/// </summary>
public sealed record WrapUpDay(
    DateOnly Date,
    DateOnly Today,
    IReadOnlyList<PlanTaskDto> Plan,
    int Items,
    IReadOnlySet<string>? Merged = null)
{
    /// <summary>A date before today is yesterday's wrap-up, inside its grace window.</summary>
    public bool IsYesterday => Date < Today;

    public IReadOnlySet<string> MergedTickets => Merged ?? new HashSet<string>();
}

/// <summary>"Anything else today?" The tiles, each logged as its own kind.</summary>
public enum WrapUpSignal
{
    MeetingLed,
    DecisionChallenged,
    Mentored,
    Incident,
}

public static class WrapUpSignals
{
    public static readonly IReadOnlyList<WrapUpSignal> All =
        [WrapUpSignal.MeetingLed, WrapUpSignal.DecisionChallenged, WrapUpSignal.Mentored, WrapUpSignal.Incident];

    public static string Label(WrapUpSignal signal) => signal switch
    {
        WrapUpSignal.MeetingLed => "Led a meeting",
        WrapUpSignal.DecisionChallenged => "Challenged a decision",
        WrapUpSignal.Mentored => "Mentored someone",
        WrapUpSignal.Incident => "Handled an incident",
        _ => throw new ArgumentOutOfRangeException(nameof(signal)),
    };

    public static EntryKind Kind(WrapUpSignal signal) => signal switch
    {
        WrapUpSignal.MeetingLed => EntryKind.MeetingLed,
        WrapUpSignal.DecisionChallenged => EntryKind.DecisionChallenged,
        WrapUpSignal.Mentored => EntryKind.Mentoring,
        WrapUpSignal.Incident => EntryKind.IncidentHandled,
        _ => throw new ArgumentOutOfRangeException(nameof(signal)),
    };
}

public enum WrapUpAnswerKind { Done, Moved, Dropped }

/// <summary>How one open task went. Moving is recorded as slipped, with the chip's stored reason.</summary>
public readonly record struct WrapUpAnswer(WrapUpAnswerKind Kind, SlipReason? Reason = null)
{
    public static WrapUpAnswer Done => new(WrapUpAnswerKind.Done);
    public static WrapUpAnswer Dropped => new(WrapUpAnswerKind.Dropped);
    public static WrapUpAnswer Moved(SlipReason reason) => new(WrapUpAnswerKind.Moved, reason);

    public TaskStatus Status => Kind switch
    {
        WrapUpAnswerKind.Done => TaskStatus.Done,
        WrapUpAnswerKind.Moved => TaskStatus.Slipped,
        _ => TaskStatus.Dropped,
    };

    public string? ReasonValue => Reason?.ToString();
}

public enum WrapUpStepKind { Task, Reason, Signals, Ready }

/// <summary>The step the sheet is on: the open task at an index, that task's reason chips, the tiles, or ready to close.</summary>
public readonly record struct WrapUpStep(WrapUpStepKind Kind, int Index = 0)
{
    public static WrapUpStep Task(int index) => new(WrapUpStepKind.Task, index);
    public static WrapUpStep Reason(int index) => new(WrapUpStepKind.Reason, index);
    public static readonly WrapUpStep Signals = new(WrapUpStepKind.Signals);
    public static readonly WrapUpStep Ready = new(WrapUpStepKind.Ready);
}

/// <summary>A tile's count as one line to log.</summary>
public sealed record WrapUpLogRequest(string Text, EntryKind Kind, DateOnly Date, string? Note = null);

/// <summary>What a seal answered.</summary>
public sealed record WrapUpSealResult(bool Sealed, string? Standup);

/// <summary>What the wrap-up writes through. The app's bridge implements it; a test may pass its own.</summary>
public interface IWrapUpWriter
{
    Task<bool> ResolveAsync(string taskId, TaskStatus status, string? reason);

    /// <summary>Move to tomorrow: slipped here with its reason, carried to the next workday.</summary>
    Task<bool> MoveAsync(string taskId, SlipReason reason);

    Task<bool> LogAsync(WrapUpLogRequest request);

    Task<WrapUpSealResult?> SealAsync(DateOnly day, bool standup);
}

/// <summary>
/// The wrap-up's answers and where it is (the Mac's <c>Sheets/WrapUpSheet.swift</c>, <c>WrapUpFlow</c>): one open task at a
/// time with Done, Move to tomorrow or Drop it, then the tiles, then ready to close. Each answer is written as it is given,
/// so "Not yet" loses nothing; the tiles are written when you continue past them, and only the counts not written yet.
/// </summary>
public sealed class WrapUpFlow
{
    public const string ReasonPrompt = "What happened? This helps your patterns, and it is never judged.";
    public const string CopyHint = "A code only helps if it reaches someone else, so copying is the default.";
    public const string LateSeal = "This will show as sealed the next morning, on your log and in any proof.";
    public const string StandupLead = "Your stand-up is ready. Sent to your team, its last line shows this log existed today.";

    /// <summary>The stand-up said to be hidden rather than drawn, because it is made of the day's titles (WrapUpSheet.swift:614).</summary>
    public const string StandupHidden = "The stand-up is hidden while discreet mode is on.";

    private readonly Dictionary<string, WrapUpAnswer> _answers = new(StringComparer.Ordinal);
    private readonly Dictionary<WrapUpSignal, int> _counts = [];
    private readonly Dictionary<WrapUpSignal, string> _notes = [];
    private readonly Dictionary<WrapUpSignal, int> _logged = [];

    public WrapUpFlow(WrapUpDay day)
    {
        Day = day ?? throw new ArgumentNullException(nameof(day));
        Open = day.Plan.Where(task => task.Status == TaskStatus.Open).ToList();
        Step = Open.Count == 0 ? AfterTasks : WrapUpStep.Task(0);
    }

    public WrapUpDay Day { get; }

    /// <summary>The tasks still open when the sheet opened, in plan order. Answers never reorder them.</summary>
    public IReadOnlyList<PlanTaskDto> Open { get; }

    public WrapUpStep Step { get; private set; }

    public IReadOnlyDictionary<string, WrapUpAnswer> Answers => _answers;

    /// <summary>The stand-up as it will read, without the witness code, which only the seal adds.</summary>
    public string? Preview { get; set; }

    /// <summary>A write is on its way; the choices wait for it.</summary>
    public bool Busy { get; private set; }

    /// <summary>Set once the seal lands; the sheet then plays the moment.</summary>
    public WrapUpSealResult? Sealed { get; private set; }

    private WrapUpStep AfterTasks => Day.IsYesterday ? WrapUpStep.Ready : WrapUpStep.Signals;

    // MARK: where we are

    /// <summary>One step per open task, then the tiles (not for yesterday), then ready to close.</summary>
    public int StepCount => Open.Count + (Day.IsYesterday ? 1 : 2);

    public int StepIndex => Step.Kind switch
    {
        WrapUpStepKind.Task or WrapUpStepKind.Reason => Step.Index,
        WrapUpStepKind.Signals => Open.Count,
        _ => StepCount - 1,
    };

    public PlanTaskDto? Current => Step.Kind is WrapUpStepKind.Task or WrapUpStepKind.Reason
        ? (Step.Index >= 0 && Step.Index < Open.Count ? Open[Step.Index] : null)
        : null;

    /// <summary>"Its pull request for ACME-142 merged today.", when the current task's ticket merged on the day.</summary>
    public string? MergedNote
    {
        get
        {
            var key = Current?.Ticket;
            if (key is null || !Day.MergedTickets.Contains(key)) return null;
            return Day.IsYesterday
                ? $"Its pull request for {key} merged {SheetDate.Weekday(Day.Date)}."
                : $"Its pull request for {key} merged today.";
        }
    }

    /// <summary>"Wrap up, 2 left" or "Wrap up Wednesday, 1 left".</summary>
    public string TaskKicker
    {
        get
        {
            var left = Open.Count - StepIndex;
            return Day.IsYesterday ? $"Wrap up {SheetDate.Weekday(Day.Date)}, {left} left" : $"Wrap up, {left} left";
        }
    }

    /// <summary>"Move to tomorrow", or the day it moves to when wrapping up yesterday.</summary>
    public string MoveLabel => Day.IsYesterday ? $"Move to {SheetDate.Weekday(Day.Today)}" : "Move to tomorrow";

    public string ReadyKicker => Day.IsYesterday ? $"Ready to close {SheetDate.Weekday(Day.Date)}" : "Ready to close";

    public string SealLabel => $"Seal {SheetDate.Weekday(Day.Date)}";

    /// <summary>
    /// Puts the flow at a step without writing anything, for a capture. The Mac has the same door for its specimens, and it
    /// is the only way to photograph a step that would otherwise need three writes to reach.
    /// </summary>
    public void ShowForCapture(WrapUpStep step, string? preview = null)
    {
        Step = step;
        Preview = preview;
    }

    // MARK: tasks

    /// <summary>Opens the reason chips for the current task.</summary>
    public void Move()
    {
        if (Step.Kind != WrapUpStepKind.Task || Busy) return;
        Step = WrapUpStep.Reason(Step.Index);
    }

    /// <summary>Writes the answer for the current task, then moves on. Stays put when the write fails.</summary>
    public async Task<bool> AnswerAsync(WrapUpAnswer answer, IWrapUpWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        var task = Current;
        if (task is null || Busy) return false;

        Busy = true;
        try
        {
            var written = answer.Kind == WrapUpAnswerKind.Moved
                ? await writer.MoveAsync(task.Id, answer.Reason ?? SlipReason.Reprioritised)
                : await writer.ResolveAsync(task.Id, answer.Status, answer.ReasonValue);

            if (!written) return false;

            _answers[task.Id] = answer;
            var next = StepIndex + 1;
            Step = next < Open.Count ? WrapUpStep.Task(next) : AfterTasks;
            return true;
        }
        finally
        {
            Busy = false;
        }
    }

    // MARK: tiles

    public int CountOf(WrapUpSignal signal) => _counts.TryGetValue(signal, out var count) ? count : 0;

    public void Tap(WrapUpSignal signal) => _counts[signal] = CountOf(signal) + 1;

    /// <summary>Back to what is already written, which is nothing until you continue.</summary>
    public void Clear(WrapUpSignal signal)
    {
        _counts[signal] = _logged.TryGetValue(signal, out var written) ? written : 0;
        if (_counts[signal] == 0) _notes.Remove(signal);
    }

    /// <summary>A one-line note. A note means it happened, so an unset tile counts one.</summary>
    public void SetNote(string text, WrapUpSignal signal)
    {
        var line = text.Split('\n', '\r').FirstOrDefault()?.Trim() ?? string.Empty;
        if (line.Length == 0) _notes.Remove(signal);
        else _notes[signal] = line;

        if (line.Length > 0 && CountOf(signal) == 0) _counts[signal] = 1;
    }

    /// <summary>The count a tile shows: "-" while unset, never 0.</summary>
    public string CountText(WrapUpSignal signal)
    {
        var count = CountOf(signal);
        return count > 0 ? count.ToString() : "-";
    }

    /// <summary>
    /// Logs every count not written yet, one entry each, the note on the first, then goes on to ready to close.
    /// </summary>
    public async Task<bool> ContinueFromSignalsAsync(IWrapUpWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (Step.Kind != WrapUpStepKind.Signals || Busy) return false;

        Busy = true;
        try
        {
            foreach (var signal in WrapUpSignals.All)
            {
                var written = _logged.TryGetValue(signal, out var already) ? already : 0;
                while (written < CountOf(signal))
                {
                    var request = new WrapUpLogRequest(
                        WrapUpSignals.Label(signal),
                        WrapUpSignals.Kind(signal),
                        Day.Date,
                        written == 0 ? _notes.GetValueOrDefault(signal) : null);

                    if (!await writer.LogAsync(request)) return false;
                    written++;
                    _logged[signal] = written;
                }
            }

            Step = WrapUpStep.Ready;
            return true;
        }
        finally
        {
            Busy = false;
        }
    }

    // MARK: ready to close

    public int Done => Day.Plan.Count(task => task.Status == TaskStatus.Done)
        + _answers.Values.Count(answer => answer.Kind == WrapUpAnswerKind.Done);

    public int Items => Day.Items + _logged.Values.Sum();

    /// <summary>"4 of 5 done, and 9 items logged."</summary>
    public string Closing => ClosingText(Done, Day.Plan.Count, Items);

    public static string ClosingText(int done, int planned, int items)
    {
        var logged = items == 1 ? "1 item logged" : items == 0 ? "no items logged" : $"{items} items logged";
        return planned == 0 ? $"Nothing was planned, and {logged}." : $"{done} of {planned} done, and {logged}.";
    }

    /// <summary>Seals the day. Yesterday has no stand-up.</summary>
    public async Task<WrapUpSealResult?> SealAsync(bool copy, IWrapUpWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (Step.Kind != WrapUpStepKind.Ready || Sealed is not null || Busy) return null;

        Busy = true;
        try
        {
            var result = await writer.SealAsync(Day.Date, copy && !Day.IsYesterday);
            if (result is null) return null;
            Sealed = result;
            return result;
        }
        finally
        {
            Busy = false;
        }
    }
}
