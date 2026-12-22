using Cadence.Contracts;
using Cadence.DesignSystem.Notifications;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The half of notifications the core cannot own, because it is about a window opening: which buttons a category offers, what
/// each button means, and where a tap goes. The plan itself - which notifications exist, when, and what they say - is the
/// core's, asked for with <c>notifications.plan</c>, and is not repeated here.
/// </summary>
public sealed class NotificationReplyPlanTests
{
    private static readonly DateOnly Day = new(2026, 12, 22);

    [Fact]
    public void EachCategoryOffersItsOwnButtonsAndTheInboxOffersNone()
    {
        Assert.Equal(
            [NotificationAction.PlanNow, NotificationAction.PlanLater, NotificationAction.PlanSkip],
            NotificationReplyPlan.Actions(NotificationCategory.Plan));
        Assert.Equal([NotificationAction.WrapUp, NotificationAction.WrapLater], NotificationReplyPlan.Actions(NotificationCategory.Wrap));
        Assert.Equal([NotificationAction.OpenSources], NotificationReplyPlan.Actions(NotificationCategory.Source));
        Assert.Empty(NotificationReplyPlan.Actions(NotificationCategory.Inbox));
    }

    [Fact]
    public void TheIdentifiersAreTheMacs()
    {
        Assert.Equal(
            ["PLAN", "WRAP", "INBOX", "SOURCE"],
            Enum.GetValues<NotificationCategory>().Select(NotificationReplyPlan.Identifier));
        Assert.Equal("PLAN_NOW", NotificationReplyPlan.Identifier(NotificationAction.PlanNow));
        Assert.Equal("WRAP_LATER", NotificationReplyPlan.Identifier(NotificationAction.WrapLater));
    }

    [Fact]
    public void TheButtonWordsAreTheMacs()
    {
        Assert.Equal("Plan now", NotificationReplyPlan.TitleOf(NotificationAction.PlanNow));
        Assert.Equal("In 30 min", NotificationReplyPlan.TitleOf(NotificationAction.PlanLater));
        Assert.Equal("In 30 min", NotificationReplyPlan.TitleOf(NotificationAction.WrapLater));
        Assert.Equal("Skip today", NotificationReplyPlan.TitleOf(NotificationAction.PlanSkip));
        Assert.Equal("Wrap up", NotificationReplyPlan.TitleOf(NotificationAction.WrapUp));
        Assert.Equal("Open Sources", NotificationReplyPlan.TitleOf(NotificationAction.OpenSources));
    }

    [Fact]
    public void ATapGoesWhereItsCategoryGoes()
    {
        Assert.Equal(
            new NotificationReply(NotificationRouteKind.Plan, Day),
            NotificationReplyPlan.Reply("PLAN", NotificationResponse.Tap, "2026-12-22"));
        Assert.Equal(
            new NotificationReply(NotificationRouteKind.WrapUp, Day),
            NotificationReplyPlan.Reply("WRAP", NotificationResponse.Tap, "2026-12-22"));
        Assert.Equal(
            new NotificationReply(NotificationRouteKind.Sources),
            NotificationReplyPlan.Reply("SOURCE", NotificationResponse.Tap, null));
        Assert.Equal(
            new NotificationReply(NotificationRouteKind.Inbox),
            NotificationReplyPlan.Reply("INBOX", NotificationResponse.Tap, null));
    }

    [Fact]
    public void ADismissalAndAnUnknownCategoryDoNothing()
    {
        Assert.Null(NotificationReplyPlan.Reply("PLAN", NotificationResponse.Dismiss, "2026-12-22"));
        Assert.Null(NotificationReplyPlan.Reply("NOPE", NotificationResponse.Tap, "2026-12-22"));
    }

    [Fact]
    public void TheThreePlanButtonsOpenSnoozeAndSkip()
    {
        Assert.Equal(
            new NotificationReply(NotificationRouteKind.Plan, Day),
            NotificationReplyPlan.Reply("PLAN", NotificationResponse.Press(NotificationAction.PlanNow), "2026-12-22"));
        Assert.True(NotificationReplyPlan.Reply("PLAN", NotificationResponse.Press(NotificationAction.PlanLater), "2026-12-22")!.Snooze);
        Assert.True(NotificationReplyPlan.Reply("PLAN", NotificationResponse.Press(NotificationAction.PlanSkip), "2026-12-22")!.SkipToday);
        Assert.True(NotificationReplyPlan.Reply("WRAP", NotificationResponse.Press(NotificationAction.WrapLater), "2026-12-22")!.Snooze);
    }

    [Fact]
    public void AButtonFromAnotherCategoryIsIgnored()
    {
        Assert.Null(NotificationReplyPlan.Reply("WRAP", NotificationResponse.Press(NotificationAction.PlanNow), "2026-12-22"));
        Assert.Null(NotificationReplyPlan.Reply("PLAN", NotificationResponse.Press(NotificationAction.OpenSources), "2026-12-22"));
    }

    [Fact]
    public void ADayIsNeededWhereADayIsUsed()
    {
        Assert.Null(NotificationReplyPlan.Reply("PLAN", NotificationResponse.Tap, null));
        Assert.Null(NotificationReplyPlan.Reply("WRAP", NotificationResponse.Press(NotificationAction.WrapUp), "not a day"));
    }
}

/// <summary>
/// What a press means, from the arguments a notification carried. This is the half that turns a Windows notification press
/// into something the app can act on, so it is pinned with the same care as the table it reads.
/// </summary>
public sealed class NotificationArgumentTests
{
    private static Dictionary<string, string> Args(string category, string? day = null, string? action = null)
    {
        var arguments = new Dictionary<string, string>(StringComparer.Ordinal) { ["category"] = category };
        if (day is not null) arguments["day"] = day;
        if (action is not null) arguments["action"] = action;
        return arguments;
    }

    [Fact]
    public void ATapWithNoActionGoesToTheDaysSheet()
    {
        var reply = NotificationReplyPlan.ReplyFromArguments(Args("PLAN", "2026-12-22"));
        Assert.Equal(new NotificationReply(NotificationRouteKind.Plan, new DateOnly(2026, 12, 22)), reply);
    }

    [Fact]
    public void AButtonPressIsReadAsItsAction()
    {
        var reply = NotificationReplyPlan.ReplyFromArguments(Args("WRAP", "2026-12-22", "WRAP_LATER"));
        Assert.True(reply!.Snooze);
        Assert.Equal(new DateOnly(2026, 12, 22), reply.Day);
    }

    [Fact]
    public void AnEmptyDayIsNoDayRatherThanAnUnparseableOne()
    {
        Assert.Null(NotificationReplyPlan.ReplyFromArguments(Args("PLAN", "")));
        Assert.Equal(
            new NotificationReply(NotificationRouteKind.Sources),
            NotificationReplyPlan.ReplyFromArguments(Args("SOURCE", "")));
    }

    [Fact]
    public void UnknownArgumentsDoNothing()
    {
        Assert.Null(NotificationReplyPlan.ReplyFromArguments(new Dictionary<string, string>(StringComparer.Ordinal)));
        Assert.Null(NotificationReplyPlan.ReplyFromArguments(Args("PLAN", "2026-12-22", "SOMETHING_ELSE")));
        Assert.Null(NotificationReplyPlan.ReplyFromArguments(Args("NOPE", "2026-12-22")));
    }
}
