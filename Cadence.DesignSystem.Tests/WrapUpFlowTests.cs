using Cadence.Contracts;
using Cadence.DesignSystem.Sheets;
using Xunit;
using TaskStatus = Cadence.Contracts.TaskStatus;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The wrap-up's flow, pinned against the Mac's <c>Sheets/WrapUpSheet.swift</c>. This is the part that decides what is
/// written and when, so it is where a mistake would be quiet and expensive: an answer written twice, a tile logged twice,
/// or a step that moves on after a failed write.
/// </summary>
public sealed class WrapUpFlowTests
{
    private static readonly DateOnly Today = new(2026, 10, 29);
    private static readonly DateOnly Yesterday = new(2026, 10, 28);

    private static PlanTaskDto PlanTask(string id, TaskStatus status = TaskStatus.Open, string? ticket = null) =>
        new(id, Today, 0, $"Task {id}", Origin.SelfReported, status, Ticket: ticket);

    private static WrapUpDay Day(int open = 2, int done = 1, int items = 3, bool yesterday = false, params string[] merged) =>
        new(
            yesterday ? Yesterday : Today,
            Today,
            Enumerable.Range(0, open).Select(index => PlanTask($"o{index}")).Concat(
                Enumerable.Range(0, done).Select(index => PlanTask($"d{index}", TaskStatus.Done))).ToList(),
            items,
            merged.ToHashSet());

    private sealed class Writer : IWrapUpWriter
    {
        public List<(string TaskId, TaskStatus Status, string? Reason)> Resolved { get; } = [];
        public List<(string TaskId, SlipReason Reason)> Moved { get; } = [];
        public List<WrapUpLogRequest> Logged { get; } = [];
        public bool FailResolve { get; set; }
        public bool FailLog { get; set; }
        public bool Sealed { get; private set; }
        public bool? Standup { get; private set; }

        public Task<bool> ResolveAsync(string taskId, TaskStatus status, string? reason)
        {
            if (FailResolve) return Task.FromResult(false);
            Resolved.Add((taskId, status, reason));
            return Task.FromResult(true);
        }

        public Task<bool> MoveAsync(string taskId, SlipReason reason)
        {
            if (FailResolve) return Task.FromResult(false);
            Moved.Add((taskId, reason));
            return Task.FromResult(true);
        }

        public Task<bool> LogAsync(WrapUpLogRequest request)
        {
            if (FailLog) return Task.FromResult(false);
            Logged.Add(request);
            return Task.FromResult(true);
        }

        public Task<WrapUpSealResult?> SealAsync(DateOnly day, bool standup)
        {
            Sealed = true;
            Standup = standup;
            return Task.FromResult<WrapUpSealResult?>(new WrapUpSealResult(true, standup ? "stand-up" : null));
        }
    }

    [Fact]
    public void ItStartsAtTheFirstOpenTaskOrAtTheTiles()
    {
        var withOpen = new WrapUpFlow(Day(open: 2));
        Assert.Equal(WrapUpStepKind.Task, withOpen.Step.Kind);
        Assert.Equal(0, withOpen.Step.Index);
        Assert.Equal("o0", withOpen.Current!.Id);
        Assert.Equal(2, withOpen.Open.Count);

        var none = new WrapUpFlow(Day(open: 0));
        Assert.Equal(WrapUpStepKind.Signals, none.Step.Kind);

        // Yesterday has no tiles, so an empty yesterday goes straight to ready.
        var yesterday = new WrapUpFlow(Day(open: 0, yesterday: true));
        Assert.Equal(WrapUpStepKind.Ready, yesterday.Step.Kind);
    }

    [Fact]
    public void TheStepCountCountsTasksThenTilesThenReady()
    {
        Assert.Equal(4, new WrapUpFlow(Day(open: 2)).StepCount);
        Assert.Equal(3, new WrapUpFlow(Day(open: 2, yesterday: true)).StepCount);
    }

    [Fact]
    public async Task AnAnswerIsWrittenThenTheFlowMovesOn()
    {
        var flow = new WrapUpFlow(Day(open: 2));
        var writer = new Writer();

        Assert.True(await flow.AnswerAsync(WrapUpAnswer.Done, writer));
        Assert.Single(writer.Resolved);
        Assert.Equal(TaskStatus.Done, writer.Resolved[0].Status);
        Assert.Equal(1, flow.Step.Index);

        Assert.True(await flow.AnswerAsync(WrapUpAnswer.Dropped, writer));
        Assert.Equal(TaskStatus.Dropped, writer.Resolved[1].Status);
        Assert.Equal(WrapUpStepKind.Signals, flow.Step.Kind);
    }

    [Fact]
    public async Task AFailedWriteStaysPutAndRecordsNothing()
    {
        var flow = new WrapUpFlow(Day(open: 1));
        var writer = new Writer { FailResolve = true };

        Assert.False(await flow.AnswerAsync(WrapUpAnswer.Done, writer));
        Assert.Equal(0, flow.Step.Index);
        Assert.Empty(flow.Answers);
        Assert.False(flow.Busy);
    }

    [Fact]
    public async Task MovingGoesThroughTheReasonChipsAndIsRecordedAsSlipped()
    {
        var flow = new WrapUpFlow(Day(open: 1));
        var writer = new Writer();

        flow.Move();
        Assert.Equal(WrapUpStepKind.Reason, flow.Step.Kind);

        Assert.True(await flow.AnswerAsync(WrapUpAnswer.Moved(SlipReason.Blocked), writer));
        Assert.Single(writer.Moved);
        Assert.Equal(SlipReason.Blocked, writer.Moved[0].Reason);
        Assert.Equal(WrapUpStepKind.Signals, flow.Step.Kind);
    }

    [Fact]
    public void ATileCountsUpAndShowsADashUntilItDoes()
    {
        var flow = new WrapUpFlow(Day(open: 0));

        Assert.Equal("-", flow.CountText(WrapUpSignal.MeetingLed));
        flow.Tap(WrapUpSignal.MeetingLed);
        flow.Tap(WrapUpSignal.MeetingLed);
        Assert.Equal("2", flow.CountText(WrapUpSignal.MeetingLed));
        Assert.Equal("-", flow.CountText(WrapUpSignal.Incident));
    }

    [Fact]
    public void ANoteMeansItHappenedAndClearingGoesBackToWhatWasWritten()
    {
        var flow = new WrapUpFlow(Day(open: 0));

        flow.SetNote("Two people, one decision.", WrapUpSignal.Mentored);
        Assert.Equal("1", flow.CountText(WrapUpSignal.Mentored));

        // Clearing before anything was written returns the tile to unset, and the note goes with it.
        flow.Clear(WrapUpSignal.Mentored);
        Assert.Equal("-", flow.CountText(WrapUpSignal.Mentored));

        // Only the first line of a note is kept.
        flow.SetNote("First line\nsecond line", WrapUpSignal.Incident);
        Assert.Equal("1", flow.CountText(WrapUpSignal.Incident));
    }

    [Fact]
    public async Task ContinuingLogsOnlyWhatIsNotWrittenYetAndTheNoteGoesOnTheFirst()
    {
        var flow = new WrapUpFlow(Day(open: 0));
        var writer = new Writer();

        flow.Tap(WrapUpSignal.MeetingLed);
        flow.Tap(WrapUpSignal.MeetingLed);
        flow.SetNote("One decision, two people.", WrapUpSignal.Mentored);

        Assert.True(await flow.ContinueFromSignalsAsync(writer));
        Assert.Equal(WrapUpStepKind.Ready, flow.Step.Kind);

        var meeting = writer.Logged.Where(request => request.Kind == EntryKind.MeetingLed).ToList();
        Assert.Equal(2, meeting.Count);
        Assert.Null(meeting[0].Note);
        Assert.Null(meeting[1].Note);

        var mentoring = Assert.Single(writer.Logged.Where(request => request.Kind == EntryKind.Mentoring));
        Assert.Equal("One decision, two people.", mentoring.Note);

        // Once past the tiles, continuing again does nothing: the step it belongs to has gone.
        flow.Tap(WrapUpSignal.MeetingLed);
        Assert.False(await flow.ContinueFromSignalsAsync(writer));
    }

    [Fact]
    public void TheClosingLineSaysWhatWasDoneAndLogged()
    {
        Assert.Equal("1 of 3 done, and 4 items logged.", WrapUpFlow.ClosingText(done: 1, planned: 3, items: 4));
        Assert.Equal("1 of 3 done, and 1 item logged.", WrapUpFlow.ClosingText(done: 1, planned: 3, items: 1));
        Assert.Equal("1 of 3 done, and no items logged.", WrapUpFlow.ClosingText(done: 1, planned: 3, items: 0));
        Assert.Equal("Nothing was planned, and 4 items logged.", WrapUpFlow.ClosingText(done: 0, planned: 0, items: 4));
    }

    [Fact]
    public void TheKickersSayWhichDayItIsAndHowManyAreLeft()
    {
        var today = new WrapUpFlow(Day(open: 2));
        Assert.Equal("Wrap up, 2 left", today.TaskKicker);
        Assert.Equal("Move to tomorrow", today.MoveLabel);
        Assert.Equal("Ready to close", today.ReadyKicker);

        var yesterday = new WrapUpFlow(Day(open: 2, yesterday: true));
        Assert.Equal("Wrap up Wednesday, 2 left", yesterday.TaskKicker);
        Assert.Equal("Move to Thursday", yesterday.MoveLabel);
        Assert.Equal("Ready to close Wednesday", yesterday.ReadyKicker);
        Assert.Equal("Seal Wednesday", yesterday.SealLabel);
    }

    [Fact]
    public void AMergedTicketSaysSoOnItsTask()
    {
        var flow = new WrapUpFlow(new WrapUpDay(Today, Today, [PlanTask("o0", ticket: "ACME-142")], 0, new HashSet<string> { "ACME-142" }));
        Assert.Equal("Its pull request for ACME-142 merged today.", flow.MergedNote);

        var yesterday = new WrapUpFlow(new WrapUpDay(Yesterday, Today, [PlanTask("o0", ticket: "ACME-142")], 0, new HashSet<string> { "ACME-142" }));
        Assert.Equal("Its pull request for ACME-142 merged Wednesday.", yesterday.MergedNote);

        var quiet = new WrapUpFlow(new WrapUpDay(Today, Today, [PlanTask("o0", ticket: "ACME-9")], 0, new HashSet<string> { "ACME-142" }));
        Assert.Null(quiet.MergedNote);
    }

    [Fact]
    public async Task SealingAsksForAStandupTodayButNotForYesterday()
    {
        var today = new WrapUpFlow(Day(open: 0));
        var writer = new Writer();
        await today.ContinueFromSignalsAsync(writer);
        Assert.NotNull(await today.SealAsync(copy: true, writer));
        Assert.True(writer.Standup);

        var yesterday = new WrapUpFlow(Day(open: 0, yesterday: true));
        var writer2 = new Writer();
        Assert.NotNull(await yesterday.SealAsync(copy: true, writer2));
        Assert.False(writer2.Standup);
    }
}
