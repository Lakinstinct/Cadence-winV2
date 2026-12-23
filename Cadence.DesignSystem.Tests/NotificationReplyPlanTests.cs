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

    // The half that was missing: the arguments a toast is actually built with. Until this existed, the words a notification
    // carried and the words a press was routed by were two separate spellings in two files, and nothing checked they agreed.
    // These press every button through the arguments the surface writes, and read the reply back with the parser the app uses.

    private static readonly DateOnly ToastDay = new(2026, 12, 22);

    private static Dictionary<string, string> ToastArguments(NotificationCategory category, DateOnly? day, NotificationAction? action = null)
    {
        var arguments = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in NotificationReplyPlan.Arguments(category, day)) arguments[pair.Key] = pair.Value;
        if (action is { } pressed)
        {
            foreach (var pair in NotificationReplyPlan.ButtonArguments(pressed)) arguments[pair.Key] = pair.Value;
        }

        return arguments;
    }

    [Fact]
    public void ATapOnEveryCategoryOpensWhatTheCategoryMeans()
    {
        foreach (var category in Enum.GetValues<NotificationCategory>())
        {
            var expected = NotificationReplyPlan.Reply(NotificationReplyPlan.Identifier(category), NotificationResponse.Tap, "2026-12-22");
            Assert.Equal(expected, NotificationReplyPlan.ReplyFromArguments(ToastArguments(category, ToastDay)));
        }
    }

    [Fact]
    public void EveryButtonCarriesItsOwnActionSoEachPressRoutesToItself()
    {
        foreach (var category in Enum.GetValues<NotificationCategory>())
        {
            foreach (var action in NotificationReplyPlan.Actions(category))
            {
                var expected = NotificationReplyPlan.Reply(
                    NotificationReplyPlan.Identifier(category),
                    NotificationResponse.Press(action),
                    "2026-12-22");
                Assert.Equal(expected, NotificationReplyPlan.ReplyFromArguments(ToastArguments(category, ToastDay, action)));
            }
        }
    }

    [Fact]
    public void TwoButtonsOnOneToastDoNotShareAnArgument()
    {
        foreach (var category in Enum.GetValues<NotificationCategory>())
        {
            var identifiers = NotificationReplyPlan.Actions(category)
                .Select(action => NotificationReplyPlan.ButtonArguments(action)["action"])
                .ToList();
            Assert.Equal(identifiers.Count, identifiers.Distinct(StringComparer.Ordinal).Count());
        }
    }

    [Fact]
    public void TheDaySurvivesAMachineWhoseCalendarIsNotGregorian()
    {
        // The arguments are written and read by two different pieces of code, so the day has to mean the same thing on a
        // machine whose own culture is not Gregorian. This is the check that would have caught a culture-dependent write.
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("ar-SA");
            var arguments = ToastArguments(NotificationCategory.Plan, ToastDay, NotificationAction.PlanNow);
            Assert.Equal("2026-12-22", arguments["day"]);
            var reply = NotificationReplyPlan.ReplyFromArguments(arguments);
            Assert.Equal(ToastDay, reply?.Day);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = culture;
        }
    }
}
