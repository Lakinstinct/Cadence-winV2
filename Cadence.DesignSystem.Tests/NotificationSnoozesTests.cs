using Cadence.Contracts;
using Cadence.DesignSystem.Notifications;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The two things a person does to a reminder that the core does not know about: put it off for half an hour, or say not today.
/// Both are the app's own state, so both are tested here rather than discovered on a machine with a notification area.
/// </summary>
public sealed class NotificationSnoozesTests
{
    private static readonly DateOnly Day = new(2026, 12, 22);
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 9, 0, 0, TimeSpan.FromHours(5.5));

    private static PlannedNotificationDto Prompt() => new(
        "plan.2026-12-22", NotificationCategory.Plan, Day, Now, "Plan Tuesday", "1 carried", [NotificationAction.PlanNow]);

    private static PlannedNotificationDto Wrap() => new(
        "wrap.2026-12-22.17:30", NotificationCategory.Wrap, Day, Now.AddHours(8), "Wrap up Tuesday, 17:30",
        "A minute to seal the day.", [NotificationAction.WrapUp]);

    [Fact]
    public void PuttingThePlanOffAddsItBackHalfAnHourLater()
    {
        var snoozes = new NotificationSnoozes();
        Assert.True(snoozes.Apply(new NotificationReply(NotificationRouteKind.Plan, Day, Snooze: true), Now));

        var effective = snoozes.Effective([], Now);

        var item = Assert.Single(effective);
        Assert.Equal("plan.2026-12-22.later", item.Id);
        Assert.Equal(Now.AddMinutes(30), item.At);
    }

    [Fact]
    public void PuttingItOffTwiceReplacesRatherThanStacks()
    {
        var snoozes = new NotificationSnoozes();
        snoozes.Apply(new NotificationReply(NotificationRouteKind.WrapUp, Day, Snooze: true), Now);
        snoozes.Apply(new NotificationReply(NotificationRouteKind.WrapUp, Day, Snooze: true), Now.AddMinutes(5));

        var item = Assert.Single(snoozes.Effective([], Now));
        Assert.Equal(Now.AddMinutes(35), item.At);
    }

    [Fact]
    public void ADuePutOffIsShownOnceAndThenForgotten()
    {
        var snoozes = new NotificationSnoozes();
        snoozes.Apply(new NotificationReply(NotificationRouteKind.Plan, Day, Snooze: true), Now);

        var due = Now.AddMinutes(31);
        Assert.Single(snoozes.Effective([], due));
        Assert.Empty(snoozes.Effective([], due));
    }

    [Fact]
    public void SkipTodayRemovesThePlanPromptAndAnyPutOffPlanReminder()
    {
        var snoozes = new NotificationSnoozes();
        snoozes.Apply(new NotificationReply(NotificationRouteKind.Plan, Day, Snooze: true), Now);
        Assert.True(snoozes.Apply(new NotificationReply(NotificationRouteKind.Plan, Day, SkipToday: true), Now));

        Assert.Empty(snoozes.Effective([Prompt()], Now));
        Assert.Contains(Day, snoozes.SkippedPlanDays);
    }

    [Fact]
    public void AWrapUpIsNotSilencedBySkippingThePlan()
    {
        var snoozes = new NotificationSnoozes();
        snoozes.Apply(new NotificationReply(NotificationRouteKind.Plan, Day, SkipToday: true), Now);

        var effective = snoozes.Effective([Wrap()], Now);
        Assert.Equal("wrap.2026-12-22.17:30", Assert.Single(effective).Id);
    }

    [Fact]
    public void AReplyWithNothingToChangeChangesNothing()
    {
        var snoozes = new NotificationSnoozes();
        Assert.False(snoozes.Apply(new NotificationReply(NotificationRouteKind.Plan, Day), Now));
        Assert.False(snoozes.Apply(new NotificationReply(NotificationRouteKind.Sources), Now));
        Assert.Empty(snoozes.Snoozed);
    }

    [Fact]
    public void ThePlanPromptKeepsItsOwnIdentifierSoTheCoreCanTakeItBack()
    {
        var snoozes = new NotificationSnoozes();
        var effective = snoozes.Effective([Prompt()], Now);
        Assert.Equal("plan.2026-12-22", Assert.Single(effective).Id);
    }
}
