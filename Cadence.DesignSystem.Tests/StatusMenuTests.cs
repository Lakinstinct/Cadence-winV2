using Cadence.Contracts;
using Cadence.DesignSystem.Panel;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The tray's right-click menu as data (the Mac's StatusMenuModel): Log something, the day's next step, Open Cadence, Pause or
/// Resume, Not working today, Settings and Quit, with the items that do not apply left out rather than greyed.
/// </summary>
public sealed class StatusMenuTests
{
    private static IReadOnlyList<StatusMenuEntry> Menu(
        DayState state, PanelAction? action = null, bool showsDayOff = false, bool paused = false) =>
        StatusMenu.Items(state, action, showsDayOff, paused, "15:00");

    [Fact]
    public void AnOrdinaryDayOffersLogSomethingTheStepOpenPauseDaysOffSettingsAndQuit()
    {
        var items = Menu(DayState.InRhythm, new PanelAction(PanelActionKind.PlanDay), showsDayOff: true);

        Assert.Equal(
            [
                StatusMenuKind.LogSomething, StatusMenuKind.NextStep, StatusMenuKind.OpenCadence, StatusMenuKind.Separator,
                StatusMenuKind.Pause, StatusMenuKind.NotWorkingToday, StatusMenuKind.Separator, StatusMenuKind.Settings,
                StatusMenuKind.Quit,
            ],
            items.Select(item => item.Kind));
    }

    [Fact]
    public void PausedOffersResumeAndNeverPause()
    {
        var items = Menu(DayState.InRhythm, paused: true);
        Assert.Contains(items, item => item.Kind == StatusMenuKind.Resume);
        Assert.DoesNotContain(items, item => item.Kind == StatusMenuKind.Pause);
    }

    [Fact]
    public void AStoreProblemLeavesOutWhatWouldNeedTheStore()
    {
        // Log something and Pause both write to the store, so neither is offered when it cannot be read.
        var items = Menu(DayState.StoreProblem);
        Assert.DoesNotContain(items, item => item.Kind == StatusMenuKind.LogSomething);
        Assert.DoesNotContain(items, item => item.Kind == StatusMenuKind.Pause);
        Assert.Contains(items, item => item.Kind == StatusMenuKind.OpenCadence);
        Assert.Contains(items, item => item.Kind == StatusMenuKind.Quit);
    }

    [Fact]
    public void TheNextStepIsThePanelsOwnActionAndWrapUpIsNamedWithoutItsCount()
    {
        var plan = Menu(DayState.Morning, new PanelAction(PanelActionKind.PlanDay));
        Assert.Equal("Plan your day", plan.Single(item => item.Kind == StatusMenuKind.NextStep).Title);

        var wrap = Menu(DayState.WrapUpDue, new PanelAction(PanelActionKind.WrapUp, Open: 3));
        Assert.Equal("Wrap up", wrap.Single(item => item.Kind == StatusMenuKind.NextStep).Title);
    }

    [Fact]
    public void StepsThatAreNotTheDaysNextStepDoNotBecomeMenuItems()
    {
        // Finish setting up, Seal as empty, See last week's recap and Open Cadence to fix are panel actions, not menu ones.
        foreach (var kind in new[] { PanelActionKind.FinishSetup, PanelActionKind.SealAsEmpty, PanelActionKind.LastWeekRecap, PanelActionKind.Fix })
        {
            var items = Menu(DayState.Morning, new PanelAction(kind));
            Assert.DoesNotContain(items, item => item.Kind == StatusMenuKind.NextStep);
        }
    }

    [Fact]
    public void SickIsAPlannedLeaveLabelledSickBecauseThereIsNoSickKind()
    {
        var sick = StatusMenu.DaysOff.Single(day => day.Label == "Sick");
        Assert.Equal(DayKind.LeavePlanned, sick.Kind);
        Assert.Equal("sick", sick.DayLabel);
        Assert.Equal(["Leave", "Sick", "Holiday"], StatusMenu.DaysOff.Select(day => day.Label));
    }
}
