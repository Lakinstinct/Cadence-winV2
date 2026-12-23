using Cadence.Contracts;

namespace Cadence.DesignSystem.Notifications;

/// <summary>Where a notification sends you, for the panel and the sheets to open.</summary>
public enum NotificationRouteKind
{
    /// <summary>The morning plan sheet for the day the notification carried.</summary>
    Plan,
    /// <summary>The wrap-up sheet for the day the notification carried.</summary>
    WrapUp,
    Sources,
    Inbox,
}

/// <summary>What the person did to a notification.</summary>
public sealed record NotificationResponse(bool Dismissed = false, NotificationAction? Action = null)
{
    public static NotificationResponse Tap { get; } = new();

    public static NotificationResponse Dismiss { get; } = new(Dismissed: true);

    public static NotificationResponse Press(NotificationAction action) => new(Action: action);
}

/// <summary>What the app does with a reply: open something, put the notification off once, or stop prompting today.</summary>
public sealed record NotificationReply(
    NotificationRouteKind? Route = null,
    DateOnly? Day = null,
    bool Snooze = false,
    bool SkipToday = false);

/// <summary>
/// What a notification's buttons mean and where its tap goes (the Mac's <c>NotificationPlan.reply</c>). The plan itself - which
/// notifications exist, when they fire, and what they say - is the core's, asked for with <c>notifications.plan</c>; this is
/// only the half the core cannot own, because it is about a window opening.
///
/// Two things the core's plan does not yet carry, and this needs both: the day a notification is about, and an identifier for
/// the notification itself. Until they are in the plan, a tap can be routed by category but not to the right day.
/// </summary>
public static class NotificationReplyPlan
{
    /// <summary>The buttons a category offers, in the spec's order. The inbox has none.</summary>
    public static IReadOnlyList<NotificationAction> Actions(NotificationCategory category) =>
        AllActions.Where(action => CategoryOf(action) == category).ToList();

    /// <summary>Every action, in the spec's order.</summary>
    public static IReadOnlyList<NotificationAction> AllActions { get; } =
    [
        NotificationAction.PlanNow,
        NotificationAction.PlanLater,
        NotificationAction.PlanSkip,
        NotificationAction.WrapUp,
        NotificationAction.WrapLater,
        NotificationAction.OpenSources,
    ];

    /// <summary>The category an action belongs to.</summary>
    public static NotificationCategory CategoryOf(NotificationAction action) => action switch
    {
        NotificationAction.PlanNow or NotificationAction.PlanLater or NotificationAction.PlanSkip => NotificationCategory.Plan,
        NotificationAction.WrapUp or NotificationAction.WrapLater => NotificationCategory.Wrap,
        NotificationAction.OpenSources => NotificationCategory.Source,
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    /// <summary>The button's own words, as the Mac writes them.</summary>
    public static string TitleOf(NotificationAction action) => action switch
    {
        NotificationAction.PlanNow => "Plan now",
        NotificationAction.PlanLater or NotificationAction.WrapLater => "In 30 min",
        NotificationAction.PlanSkip => "Skip today",
        NotificationAction.WrapUp => "Wrap up",
        NotificationAction.OpenSources => "Open Sources",
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    /// <summary>The identifier the system sees for a category or an action.</summary>
    public static string Identifier(NotificationCategory category) => category switch
    {
        NotificationCategory.Plan => "PLAN",
        NotificationCategory.Wrap => "WRAP",
        NotificationCategory.Inbox => "INBOX",
        NotificationCategory.Source => "SOURCE",
        _ => throw new ArgumentOutOfRangeException(nameof(category)),
    };

    public static string Identifier(NotificationAction action) => action switch
    {
        NotificationAction.PlanNow => "PLAN_NOW",
        NotificationAction.PlanLater => "PLAN_LATER",
        NotificationAction.PlanSkip => "PLAN_SKIP",
        NotificationAction.WrapUp => "WRAP_UP",
        NotificationAction.WrapLater => "WRAP_LATER",
        NotificationAction.OpenSources => "OPEN_SOURCES",
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    /// <summary>
    /// What a tap or a button does, from the category's identifier and the day the notification carried. Null for a dismissal,
    /// a button that is not the category's, or a day that is missing where one is needed.
    /// </summary>
    public static NotificationReply? Reply(string category, NotificationResponse response, string? day)
    {
        ArgumentNullException.ThrowIfNull(response);
        if (!TryCategory(category, out var parsed)) return null;
        // The day is written as an invariant yyyy-MM-dd and read the same way: a machine whose own culture is not Gregorian
        // would otherwise write one date and read back another, and a reminder pressed would open the wrong day.
        var parsedDay = DateOnly.TryParse(day, System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : (DateOnly?)null;

        if (response.Dismissed) return null;

        if (response.Action is not { } pressed)
        {
            return parsed switch
            {
                NotificationCategory.Plan => parsedDay is { } plan ? new NotificationReply(NotificationRouteKind.Plan, plan) : null,
                NotificationCategory.Wrap => parsedDay is { } wrap ? new NotificationReply(NotificationRouteKind.WrapUp, wrap) : null,
                NotificationCategory.Source => new NotificationReply(NotificationRouteKind.Sources),
                NotificationCategory.Inbox => new NotificationReply(NotificationRouteKind.Inbox),
                _ => null,
            };
        }

        if (CategoryOf(pressed) != parsed) return null;

        return pressed switch
        {
            NotificationAction.PlanNow => parsedDay is { } plan ? new NotificationReply(NotificationRouteKind.Plan, plan) : null,
            NotificationAction.PlanLater => parsedDay is { } later ? new NotificationReply(NotificationRouteKind.Plan, later, Snooze: true) : null,
            NotificationAction.PlanSkip => parsedDay is { } skip ? new NotificationReply(NotificationRouteKind.Plan, skip, SkipToday: true) : null,
            NotificationAction.WrapUp => parsedDay is { } wrap ? new NotificationReply(NotificationRouteKind.WrapUp, wrap) : null,
            NotificationAction.WrapLater => parsedDay is { } snooze ? new NotificationReply(NotificationRouteKind.WrapUp, snooze, Snooze: true) : null,
            NotificationAction.OpenSources => new NotificationReply(NotificationRouteKind.Sources),
            _ => null,
        };
    }

    /// <summary>
    /// The arguments a toast carries about itself: its category and the day it is about. The day is written invariantly,
    /// because it is read back on a machine that may not share this one's culture.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Arguments(NotificationCategory category, DateOnly? day) =>
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["category"] = Identifier(category),
            ["day"] = day?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? "",
        };

    /// <summary>
    /// The one argument a button adds to the toast's own: which action was pressed. A toast whose buttons all carried the same
    /// argument would route every press the same way, which is why the argument names the action rather than the category.
    /// </summary>
    public static IReadOnlyDictionary<string, string> ButtonArguments(NotificationAction action) =>
        new Dictionary<string, string>(StringComparer.Ordinal) { ["action"] = Identifier(action) };

    /// <summary>
    /// What a press means, from the arguments a notification carried: the category, the day, and - when a button was pressed -
    /// the action. Unknown or missing arguments do nothing, so a notification from an older build cannot open a sheet for a day
    /// it does not know.
    /// </summary>
    public static NotificationReply? ReplyFromArguments(IReadOnlyDictionary<string, string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        if (!arguments.TryGetValue("category", out var category)) return null;
        var day = arguments.TryGetValue("day", out var value) && value.Length > 0 ? value : null;

        if (arguments.TryGetValue("action", out var identifier) && identifier.Length > 0)
        {
            foreach (var candidate in AllActions)
            {
                if (Identifier(candidate) == identifier) return Reply(category, NotificationResponse.Press(candidate), day);
            }
            return null;
        }

        return Reply(category, NotificationResponse.Tap, day);
    }

    /// <summary>
    /// What a reminder about a day other than today says instead of counts: a count read hours ago would be wrong by then, and a
    /// day that has not happened has none.
    /// </summary>
    public const string UnknownCountsBody = "A minute to seal the day.";

    /// <summary>The day's name, for a reminder's title.</summary>
    public static string WeekdayName(DateOnly day) => day.DayOfWeek switch
    {
        DayOfWeek.Monday => "Monday",
        DayOfWeek.Tuesday => "Tuesday",
        DayOfWeek.Wednesday => "Wednesday",
        DayOfWeek.Thursday => "Thursday",
        DayOfWeek.Friday => "Friday",
        DayOfWeek.Saturday => "Saturday",
        _ => "Sunday",
    };

    private static bool TryCategory(string identifier, out NotificationCategory category)
    {
        foreach (var candidate in Enum.GetValues<NotificationCategory>())
        {
            if (Identifier(candidate) == identifier)
            {
                category = candidate;
                return true;
            }
        }
        category = default;
        return false;
    }
}
