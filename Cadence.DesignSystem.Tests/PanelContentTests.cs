using System.Globalization;
using Cadence.Contracts;
using Cadence.DesignSystem.Panel;
using TaskStatus = Cadence.Contracts.TaskStatus;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The panel as data, pinned against the Mac's own <c>Panel/PanelContent.swift</c> and the panel table of docs/SPEC.md
/// section 4.2. The view reads these decisions, so a state's words, its action and its count are checked here rather than
/// against a picture.
/// </summary>
public sealed class PanelContentTests
{
    private static readonly DateOnly Day = new(2026, 10, 29);
    private static readonly CultureInfo Uk = CultureInfo.GetCultureInfo("en-GB");

    private static PlanTaskDto Task(string id, TaskStatus status = TaskStatus.Open, string title = "Write the ADR") =>
        new(id, Day, 0, title, Origin.SelfReported, status);

    private static PanelInput Input(DayState? state, int planned = 0, int carried = 0)
    {
        var input = new PanelInput
        {
            Date = Day,
            Story = state is { } s ? new DayStoryDto(s, "butter", "Right in your rhythm.", "You have merged 3.", "Steady.") : null,
        };

        var plan = new List<PlanTaskDto>();
        for (var index = 0; index < planned; index++) plan.Add(Task($"p{index}"));
        input.Plan = plan;

        var carry = new List<PlanTaskDto>();
        for (var index = 0; index < carried; index++) carry.Add(Task($"c{index}"));
        input.Carried = carry;

        return input;
    }

    [Fact]
    public void TheActionTableWithAPlan()
    {
        // Two planned, none open as shown, is the "there is a plan" arm of every row.
        Assert.Equal(PanelActionKind.Fix, PanelAction.Choose(DayState.StoreProblem, 2, 2)!.Value.Kind);
        Assert.Equal(PanelActionKind.FinishSetup, PanelAction.Choose(DayState.FirstRun, 2, 2)!.Value.Kind);
        Assert.Equal(PanelActionKind.LastWeekRecap, PanelAction.Choose(DayState.Sealed, 2, 2)!.Value.Kind);
        Assert.Equal(PanelActionKind.LastWeekRecap, PanelAction.Choose(DayState.EditedAfterWrapUp, 2, 2)!.Value.Kind);
        Assert.Equal(PanelActionKind.SealAsEmpty, PanelAction.Choose(DayState.NothingLogged, 2, 2)!.Value.Kind);
        Assert.Equal(PanelActionKind.WrapUp, PanelAction.Choose(DayState.WrapUpDue, 2, 1)!.Value.Kind);
        Assert.Equal(PanelActionKind.WrapUp, PanelAction.Choose(DayState.PlanSettled, 2, 1)!.Value.Kind);

        // The states that plan a day only when there is nothing planned yet.
        Assert.Null(PanelAction.Choose(DayState.YesterdayOpen, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.ClosedUnsealed, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.FirstSync, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.Learning, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.SourceBehind, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.OnCall, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.Morning, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.Planned, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.InRhythm, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.MoreThanUsual, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.FewerThanUsual, 2, 2));

        // The days nothing is expected: no action at all, whatever is planned.
        Assert.Null(PanelAction.Choose(DayState.Paused, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.Leave, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.Sick, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.Holiday, 2, 2));
        Assert.Null(PanelAction.Choose(DayState.Weekend, 2, 2));
    }

    [Fact]
    public void TheActionTableWithAnEmptyPlan()
    {
        Assert.Equal(PanelActionKind.PlanToday, PanelAction.Choose(DayState.YesterdayOpen, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.PlanDay, PanelAction.Choose(DayState.ClosedUnsealed, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.PlanDay, PanelAction.Choose(DayState.FirstSync, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.PlanDay, PanelAction.Choose(DayState.Learning, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.PlanDay, PanelAction.Choose(DayState.SourceBehind, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.PlanDay, PanelAction.Choose(DayState.OnCall, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.PlanDay, PanelAction.Choose(DayState.Morning, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.PlanDay, PanelAction.Choose(DayState.Planned, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.PlanDay, PanelAction.Choose(DayState.InRhythm, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.PlanDay, PanelAction.Choose(DayState.MoreThanUsual, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.PlanDay, PanelAction.Choose(DayState.FewerThanUsual, 0, 0)!.Value.Kind);

        // These do not depend on the plan at all.
        Assert.Equal(PanelActionKind.SealAsEmpty, PanelAction.Choose(DayState.NothingLogged, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.WrapUp, PanelAction.Choose(DayState.WrapUpDue, 0, 0)!.Value.Kind);
        Assert.Equal(PanelActionKind.LastWeekRecap, PanelAction.Choose(DayState.Sealed, 0, 0)!.Value.Kind);
    }

    [Fact]
    public void APassedReminderOffersWrapUpOnTheStatesItCanClose()
    {
        // A learning, on-call or behind day can still be closed from the panel once the reminder has passed.
        foreach (var state in new[]
                 {
                     DayState.Learning, DayState.FirstSync, DayState.SourceBehind, DayState.OnCall,
                     DayState.YesterdayOpen, DayState.ClosedUnsealed,
                 })
        {
            Assert.Equal(PanelActionKind.WrapUp, PanelAction.Choose(state, 2, 1, reminderPassed: true)!.Value.Kind);
        }

        // But it cannot invent a wrap-up with nothing planned: the day still offers Plan your day, not Wrap up.
        Assert.Equal(PanelActionKind.PlanDay, PanelAction.Choose(DayState.Learning, 0, 0, reminderPassed: true)!.Value.Kind);
        Assert.Null(PanelAction.Choose(DayState.Weekend, 2, 1, reminderPassed: true));
        Assert.Null(PanelAction.Choose(DayState.Paused, 2, 1, reminderPassed: true));

        // And it does not override the states that outrank it.
        Assert.Equal(PanelActionKind.Fix, PanelAction.Choose(DayState.StoreProblem, 2, 1, reminderPassed: true)!.Value.Kind);
        Assert.Equal(PanelActionKind.SealAsEmpty, PanelAction.Choose(DayState.NothingLogged, 2, 1, reminderPassed: true)!.Value.Kind);
    }

    [Fact]
    public void TheWrapUpButtonSaysHowManyAreOpen()
    {
        Assert.Equal("Wrap up, 2 open", new PanelAction(PanelActionKind.WrapUp, 2).Title);
        Assert.Equal("Wrap up", new PanelAction(PanelActionKind.WrapUp, 0).Title);
        Assert.Equal("Plan your day", new PanelAction(PanelActionKind.PlanDay).Title);
        Assert.Equal("Open Cadence to fix", new PanelAction(PanelActionKind.Fix).Title);
    }

    [Fact]
    public void ThePlanAreaHoldsSixRowsAndCountsTheRest()
    {
        var input = Input(DayState.InRhythm, planned: 8);
        input.Plan = input.Plan.Select((task, index) => task with { Status = index < 3 ? TaskStatus.Done : TaskStatus.Open }).ToList();

        var content = new PanelContent(input, Uk);

        Assert.Equal(PanelAreaKind.Plan, content.Area.Kind);
        Assert.Equal(6, content.Area.Rows.Count);
        Assert.Equal(2, content.Area.More);
        Assert.Equal("2 more in Today", content.Area.MoreText);
        Assert.Equal("Today's plan", content.Area.Title);
        Assert.Equal("3 of 8", content.Area.Count!.Value.Text);
        Assert.False(content.Area.Count!.Value.Held);

        // A row that is open and the plan is not sealed can be ticked now.
        Assert.True(content.Area.Rows[3].Tickable);
        Assert.False(content.Area.Rows[0].Tickable);
    }

    [Fact]
    public void AHeldTickReadsAsDoneAndTheCountSaysSo()
    {
        var input = Input(DayState.InRhythm, planned: 2);
        input.Held = "p0";

        var content = new PanelContent(input, Uk);

        Assert.Equal(TaskStatus.Done, content.Area.Rows[0].Status);
        Assert.True(content.Area.Rows[0].Held);
        Assert.False(content.Area.Rows[0].Tickable);
        Assert.Equal("Logged, 1 of 2", content.Area.Count!.Value.Text);
        Assert.True(content.Area.Count!.Value.Held);
    }

    [Fact]
    public void ASealedPlanIsReadOnly()
    {
        var input = Input(DayState.Sealed, planned: 2);
        input.SealedAt = "18:20";
        input.Items = 4;

        var content = new PanelContent(input, Uk);

        Assert.Equal(PanelAreaKind.Plan, content.Area.Kind);
        Assert.True(content.Area.Sealed);
        Assert.Equal("Plan, sealed", content.Area.Title);
        Assert.All(content.Area.Rows, row => Assert.False(row.Tickable));
        Assert.Equal("Sealed at 18:20, 4 items logged.", content.Line);
        Assert.False(content.ShowsDayOff);
    }

    [Fact]
    public void TheOtherAreas()
    {
        // A store problem draws nothing in the area, and says why in the header line.
        var problem = new PanelContent(Input(DayState.StoreProblem, planned: 3), Uk);
        Assert.Equal(PanelAreaKind.None, problem.Area.Kind);
        Assert.Equal("Nothing can be saved until this is fixed.", problem.Line);
        Assert.False(problem.LogEnabled);

        // Carried tasks show when there is no plan and the day is not off, and cannot be ticked from here.
        var carried = new PanelContent(Input(DayState.Morning, carried: 2), Uk);
        Assert.Equal(PanelAreaKind.Carried, carried.Area.Kind);
        Assert.Equal("Carried from yesterday", carried.Area.Title);
        Assert.Equal(2, carried.Area.Rows.Count);
        Assert.All(carried.Area.Rows, row => Assert.False(row.Tickable));

        // A day off with nothing planned says to enjoy it.
        var off = new PanelContent(Input(DayState.Weekend), Uk);
        Assert.Equal(PanelAreaKind.Enjoy, off.Area.Kind);
        Assert.Null(off.Area.Title);
        Assert.False(off.ShowsDayOff);

        // Nothing planned and nothing carried.
        var empty = new PanelContent(Input(DayState.Morning), Uk);
        Assert.Equal(PanelAreaKind.NoPlan, empty.Area.Kind);
        Assert.True(empty.ShowsDayOff);
    }

    [Fact]
    public void TheHeaderLine()
    {
        var started = Input(DayState.InRhythm);
        started.StartedAt = "09:41";
        started.Items = 1;
        Assert.Equal("1 item logged since 09:41.", new PanelContent(started, Uk).Line);

        started.Items = 3;
        Assert.Equal("3 items logged since 09:41.", new PanelContent(started, Uk).Line);

        var off = Input(DayState.Sick);
        Assert.Equal("Nothing expected today.", new PanelContent(off, Uk).Line);

        // With no start time the line is the date in the system's own words.
        Assert.Equal("Thursday 29 Oct.", new PanelContent(Input(DayState.Morning), Uk).Line);
        Assert.Equal("Thursday 29 Oct.", PanelContent.DateLine(Day, Uk));
    }

    [Fact]
    public void ASealedDayWithNoTimeSaysSoWithoutAHoleInTheSentence()
    {
        // The Mac prints "Sealed at -, 0 items logged." here. A dash where a time belongs reads as a fault, so the line
        // drops the clause instead and stays a sentence.
        var input = Input(DayState.Sealed, planned: 2);
        var content = new PanelContent(input, Uk);

        Assert.Equal("Sealed, 0 items logged.", content.Line);
        Assert.DoesNotContain("-", content.Line);

        // With a time, the line is the one the design asks for.
        input.SealedAt = "18:20";
        Assert.Equal("Sealed at 18:20, 0 items logged.", new PanelContent(input, Uk).Line);
    }

    [Fact]
    public void TheNoteAndItsButton()
    {
        // A write that failed is said in the panel's own words, with the sentence's first letter lowered.
        var issue = Input(DayState.InRhythm);
        issue.Issue = "The disk is full.";
        var failed = new PanelContent(issue, Uk).Note!;
        Assert.Equal("Not saved: the disk is full.", failed.Text);
        Assert.Equal(PanelNoteButton.OpenCadence, failed.Button);
        Assert.Equal("Open Cadence", failed.ButtonTitle);

        // Paused, with and without a time to resume.
        var paused = Input(DayState.Paused);
        Assert.Equal("Capture paused.", new PanelContent(paused, Uk).Note!.Text);
        paused.PausedUntil = "14:30";
        var timed = new PanelContent(paused, Uk).Note!;
        Assert.Equal("Capture paused until 14:30.", timed.Text);
        Assert.Equal(PanelNoteButton.Resume, timed.Button);
        Assert.Equal("Resume", timed.ButtonTitle);

        // A source behind says which one and when it last synced; with no detail it says nothing.
        var behind = Input(DayState.SourceBehind);
        Assert.Null(new PanelContent(behind, Uk).Note);
        behind.Behind = new PanelBehind("GitHub", "09:12");
        var note = new PanelContent(behind, Uk).Note!;
        Assert.Equal("GitHub last synced at 09:12.", note.Text);
        Assert.Equal(PanelNoteButton.Sources, note.Button);

        // An ordinary day has no note.
        Assert.Null(new PanelContent(Input(DayState.InRhythm), Uk).Note);
    }

    [Fact]
    public void ThePanelSaysItsOwnWords()
    {
        Assert.Equal("Enjoy the day.", PanelContent.EnjoyText);
        Assert.Equal("Working after all", PanelContent.WorkingAfterAll);
        Assert.Equal("No plan yet.", PanelContent.NoPlanText);
        Assert.Equal("Log something", PanelContent.LogPlaceholder);
        Assert.Equal("Logged. Anything else?", PanelContent.LoggedPlaceholder);
        Assert.Equal("Logging is off until the log is fixed", PanelContent.LogOffPlaceholder);
        Assert.Equal(6, PanelContent.Rows);
    }

    [Fact]
    public void BeforeTheFirstReadThereIsNoStateAndNoAction()
    {
        var input = new PanelInput { Date = Day };
        var content = new PanelContent(input, Uk);

        Assert.Null(content.State);
        Assert.Equal(string.Empty, content.Headline);
        Assert.Null(content.Action);
        Assert.False(content.ShowsDayOff);
        Assert.True(content.LogEnabled);
        Assert.Equal(PanelAreaKind.NoPlan, content.Area.Kind);
    }
}
