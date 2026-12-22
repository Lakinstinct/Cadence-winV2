using Cadence.DesignSystem.Notifications;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The notification table, pinned against the Mac's: four categories, the buttons each offers, what a reply does, what changes
/// in the pending list, and the words. Every rule here is the Mac's, so the two platforms cannot disagree about what a
/// notification says or where a tap goes.
/// </summary>
public sealed class NotificationPlanTests
{
    private static readonly DateOnly Day = new(2026, 12, 22);

    [Fact]
    public void TheFourCategoriesAreTheSystemsIdentifiers()
    {
        Assert.Equal(
            ["PLAN", "WRAP", "INBOX", "SOURCE"],
            Enum.GetValues<NotificationCategory>().Select(NotificationPlan.Identifier));
    }

    [Fact]
    public void EachCategoryOffersItsOwnButtonsAndTheInboxOffersNone()
    {
        Assert.Equal(
            [NotificationAction.PlanNow, NotificationAction.PlanLater, NotificationAction.PlanSkip],
            NotificationPlan.Actions(NotificationCategory.Plan));
        Assert.Equal([NotificationAction.WrapUp, NotificationAction.WrapLater], NotificationPlan.Actions(NotificationCategory.Wrap));
        Assert.Equal([NotificationAction.OpenSources], NotificationPlan.Actions(NotificationCategory.Source));
        Assert.Empty(NotificationPlan.Actions(NotificationCategory.Inbox));
    }

    [Fact]
    public void TheButtonWordsAreTheMacs()
    {
        Assert.Equal("Plan now", NotificationPlan.TitleOf(NotificationAction.PlanNow));
        Assert.Equal("In 30 min", NotificationPlan.TitleOf(NotificationAction.PlanLater));
        Assert.Equal("In 30 min", NotificationPlan.TitleOf(NotificationAction.WrapLater));
        Assert.Equal("Skip today", NotificationPlan.TitleOf(NotificationAction.PlanSkip));
        Assert.Equal("Wrap up", NotificationPlan.TitleOf(NotificationAction.WrapUp));
        Assert.Equal("Open Sources", NotificationPlan.TitleOf(NotificationAction.OpenSources));
    }

    [Fact]
    public void ATapGoesWhereItsCategoryGoes()
    {
        Assert.Equal(NotificationReply.To(NotificationRouteKind.Plan, Day), NotificationPlan.Reply("PLAN", NotificationResponse.Tap, "2026-12-22"));
        Assert.Equal(NotificationReply.To(NotificationRouteKind.WrapUp, Day), NotificationPlan.Reply("WRAP", NotificationResponse.Tap, "2026-12-22"));
        Assert.Equal(NotificationReply.To(NotificationRouteKind.Sources), NotificationPlan.Reply("SOURCE", NotificationResponse.Tap, null));
        Assert.Equal(NotificationReply.To(NotificationRouteKind.Inbox), NotificationPlan.Reply("INBOX", NotificationResponse.Tap, null));
    }

    [Fact]
    public void ADismissalAndAnUnknownCategoryDoNothing()
    {
        Assert.Null(NotificationPlan.Reply("PLAN", NotificationResponse.Dismiss, "2026-12-22"));
        Assert.Null(NotificationPlan.Reply("NOPE", NotificationResponse.Tap, "2026-12-22"));
    }

    [Fact]
    public void TheThreePlanButtonsOpenSnoozeAndSkip()
    {
        Assert.Equal(NotificationReply.To(NotificationRouteKind.Plan, Day), NotificationPlan.Reply("PLAN", NotificationResponse.Press(NotificationAction.PlanNow), "2026-12-22"));
        Assert.True(NotificationPlan.Reply("PLAN", NotificationResponse.Press(NotificationAction.PlanLater), "2026-12-22")!.Snooze);
        Assert.True(NotificationPlan.Reply("PLAN", NotificationResponse.Press(NotificationAction.PlanSkip), "2026-12-22")!.SkipToday);
        Assert.True(NotificationPlan.Reply("WRAP", NotificationResponse.Press(NotificationAction.WrapLater), "2026-12-22")!.Snooze);
    }

    [Fact]
    public void AButtonFromAnotherCategoryIsIgnored()
    {
        Assert.Null(NotificationPlan.Reply("WRAP", NotificationResponse.Press(NotificationAction.PlanNow), "2026-12-22"));
        Assert.Null(NotificationPlan.Reply("PLAN", NotificationResponse.Press(NotificationAction.OpenSources), "2026-12-22"));
    }

    [Fact]
    public void ADayIsNeededWhereADayIsUsed()
    {
        Assert.Null(NotificationPlan.Reply("PLAN", NotificationResponse.Tap, null));
        Assert.Null(NotificationPlan.Reply("WRAP", NotificationResponse.Press(NotificationAction.WrapUp), "not a day"));
    }

    [Fact]
    public void ChangesAddWhatIsMissingAndRemoveWhatIsNoLongerWanted()
    {
        var kept = new PlannedNotification("wrap.1", NotificationCategory.Wrap, Day, "Wrap up", "A minute to seal the day.");
        var changed = kept with { Body = "3 tasks open" };
        var gone = new PlannedNotification("wrap.2", NotificationCategory.Wrap, Day, "Wrap up", "A minute to seal the day.");

        var changes = NotificationPlan.Changes([kept, gone], [kept, changed]);

        Assert.Equal([changed], changes.Add);
        Assert.Equal(["wrap.2"], changes.Remove);
    }

    [Fact]
    public void AnUnchangedItemIsNotRewritten()
    {
        var item = new PlannedNotification("plan.1", NotificationCategory.Plan, Day, "Plan Tuesday", "Nothing carried over.");
        Assert.Empty(NotificationPlan.Changes([item], [item]).Add);
    }

    [Fact]
    public void ThePlanBodyCountsAndOnlyNamesTitlesWhenAsked()
    {
        Assert.Equal("2 carried", NotificationPlan.PlanBody(["Write ADR", "Review RFC"], null, showTitles: false));
        Assert.Equal("2 carried (Write ADR and Review RFC)", NotificationPlan.PlanBody(["Write ADR", "Review RFC"], null, showTitles: true));
        Assert.Equal("Nothing carried over.", NotificationPlan.PlanBody([], null, showTitles: false));
        Assert.Equal("1 carried, and 2 reviews waiting on you", NotificationPlan.PlanBody(["Write ADR"], 2, showTitles: false));
    }

    [Fact]
    public void TheWrapBodyLeavesOutWhatCouldNotBeRead()
    {
        Assert.Equal("2 tasks open, and 7 items logged", NotificationPlan.WrapBody(["A", "B"], 7, showTitles: false));
        Assert.Equal("2 tasks open", NotificationPlan.WrapBody(["A", "B"], null, showTitles: false));
        Assert.Equal("7 items logged", NotificationPlan.WrapBody(null, 7, showTitles: false));
        Assert.Equal(NotificationPlan.UnknownCountsBody, NotificationPlan.WrapBody(null, null, showTitles: false));
    }

    [Fact]
    public void ATitleListShowsTwoAndCountsTheRest()
    {
        Assert.Equal(" (A and B)", NotificationPlan.Listing(["A", "B"], true));
        Assert.Equal(" (A, B and 3 more)", NotificationPlan.Listing(["A", "B", "C", "D", "E"], true));
        Assert.Equal("", NotificationPlan.Listing(["A"], false));
    }

    [Fact]
    public void ATitleIsOneLineOfAtMostFortyCharacters()
    {
        Assert.Equal("Ship retry budget for capture path", NotificationPlan.Clip("Ship   retry budget\nfor capture path"));
        var long_ = NotificationPlan.Clip(new string('x', 60));
        Assert.Equal(40, long_.Length);
        Assert.EndsWith("\u2026", long_, StringComparison.Ordinal);
    }
}
