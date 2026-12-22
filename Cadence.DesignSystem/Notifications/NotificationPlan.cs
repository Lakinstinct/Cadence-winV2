namespace Cadence.DesignSystem.Notifications;

/// <summary>The four categories the app registers (the Mac's <c>NotificationCategory</c>). The name is what the system sees.</summary>
public enum NotificationCategory
{
    Plan,
    Wrap,
    Inbox,
    Source,
}

/// <summary>A button on a notification. The name is the identifier of the action.</summary>
public enum NotificationAction
{
    PlanNow,
    PlanLater,
    PlanSkip,
    WrapUp,
    WrapLater,
    OpenSources,
}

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
public enum NotificationResponseKind
{
    Tap,
    Dismiss,
    /// <summary>A button, identified by <see cref="NotificationResponse.Action"/>.</summary>
    Action,
}

/// <summary>A tap, a dismissal, or a named button.</summary>
public sealed record NotificationResponse(NotificationResponseKind Kind, NotificationAction? Action = null)
{
    public static NotificationResponse Tap { get; } = new(NotificationResponseKind.Tap);

    public static NotificationResponse Dismiss { get; } = new(NotificationResponseKind.Dismiss);

    public static NotificationResponse Press(NotificationAction action) => new(NotificationResponseKind.Action, action);
}

/// <summary>What the app does with a reply: open something, put the notification off once, or stop prompting today.</summary>
public sealed record NotificationReply(NotificationRouteKind Route, DateOnly? Day = null, bool Snooze = false, bool SkipToday = false)
{
    public static NotificationReply To(NotificationRouteKind route, DateOnly? day = null) => new(route, day);

    public static NotificationReply Snoozed(NotificationCategory category, DateOnly day) =>
        new(category == NotificationCategory.Plan ? NotificationRouteKind.Plan : NotificationRouteKind.WrapUp, day, Snooze: true);

    public static NotificationReply Skipped(DateOnly day) => new(NotificationRouteKind.Plan, day, SkipToday: true);
}

/// <summary>One notification the app wants to exist. No <see cref="FireAt"/> means it is due now.</summary>
public sealed record PlannedNotification(
    string Id,
    NotificationCategory Category,
    DateOnly? Day,
    string Title,
    string Body,
    DateTimeOffset? FireAt = null);

/// <summary>What to change in the system's list of pending notifications.</summary>
public sealed record NotificationChanges(IReadOnlyList<PlannedNotification> Add, IReadOnlyList<string> Remove);

/// <summary>
/// What the app tells you and when (docs/SPEC.md section 4.7), as pure data: no clock, no store, no notification API. The
/// categories, the buttons, what a reply means and what changes in the pending list are all decided here, so they can be
/// tested without a system that shows anything.
///
/// What is not here yet: the scheduling itself - which workdays to plan for, and what today's counts are - because those come
/// from the core's own day rules and reading them here would be a second copy of a rule the core already owns.
/// </summary>
public static class NotificationPlan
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

    /// <summary>The button's own words.</summary>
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
    /// What a tap or a button does, from the category's identifier and the day the notification carried. Null for a
    /// dismissal, a button that is not the category's, or a day that is missing where one is needed.
    /// </summary>
    public static NotificationReply? Reply(string category, NotificationResponse response, string? day)
    {
        if (!TryCategory(category, out var parsed)) return null;
        var parsedDay = DateOnly.TryParse(day, out var value) ? value : (DateOnly?)null;

        return response.Kind switch
        {
            NotificationResponseKind.Dismiss => null,
            NotificationResponseKind.Tap => parsed switch
            {
                NotificationCategory.Plan => parsedDay is { } plan ? NotificationReply.To(NotificationRouteKind.Plan, plan) : null,
                NotificationCategory.Wrap => parsedDay is { } wrap ? NotificationReply.To(NotificationRouteKind.WrapUp, wrap) : null,
                NotificationCategory.Source => NotificationReply.To(NotificationRouteKind.Sources),
                NotificationCategory.Inbox => NotificationReply.To(NotificationRouteKind.Inbox),
                _ => null,
            },
            _ => FromAction(parsed, response.Action, parsedDay),
        };
    }

    /// <summary>
    /// What to add and remove so the pending list becomes <paramref name="desired"/>. An item whose words or time did not
    /// change is left alone, so a busy day does not rewrite the list at every item logged.
    /// </summary>
    public static NotificationChanges Changes(IReadOnlyList<PlannedNotification> current, IReadOnlyList<PlannedNotification> desired)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(desired);

        var have = current.GroupBy(item => item.Id, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Last(), StringComparer.Ordinal);
        var want = desired.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);

        return new NotificationChanges(
            desired.Where(item => !have.TryGetValue(item.Id, out var existing) || existing != item).ToList(),
            current.Select(item => item.Id).Where(id => !want.Contains(id)).ToList());
    }

    /// <summary>"2 carried, and 1 review waiting on you". Counts only, unless titles are on.</summary>
    public static string PlanBody(IReadOnlyList<string>? carried, int? reviewsWaiting, bool showTitles)
    {
        var parts = new List<string>();
        if (carried is { Count: > 0 })
        {
            parts.Add($"{carried.Count} carried{Listing(carried, showTitles)}");
        }
        if (reviewsWaiting is > 0)
        {
            parts.Add($"{Noun(reviewsWaiting.Value, "review")} waiting on you");
        }
        return parts.Count == 0 ? "Nothing carried over." : string.Join(", and ", parts);
    }

    /// <summary>"2 tasks open, and 7 items logged". What could not be read is left out, not written as 0.</summary>
    public static string WrapBody(IReadOnlyList<string>? open, int? items, bool showTitles)
    {
        var parts = new List<string>();
        if (open is not null)
        {
            parts.Add($"{Noun(open.Count, "task")} open{Listing(open, showTitles)}");
        }
        if (items is { } count)
        {
            parts.Add($"{Noun(count, "item")} logged");
        }
        return parts.Count == 0 ? UnknownCountsBody : string.Join(", and ", parts);
    }

    /// <summary>A day other than today has no counts yet, and a count read hours ago would be wrong by then.</summary>
    public const string UnknownCountsBody = "A minute to seal the day.";

    /// <summary>" (A and B)", " (A, B and 3 more)", or nothing when titles are off.</summary>
    public static string Listing(IReadOnlyList<string> titles, bool showTitles)
    {
        if (!showTitles || titles.Count == 0) return "";
        var shown = titles.Take(2).Select(Clip).ToList();
        var rest = titles.Count - shown.Count;
        return rest > 0 ? $" ({string.Join(", ", shown)} and {rest} more)" : $" ({string.Join(" and ", shown)})";
    }

    /// <summary>One line of at most 40 characters: whitespace collapses, a long title ends in an ellipsis.</summary>
    public static string Clip(string title)
    {
        var line = string.Join(' ', title.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length > 40 ? string.Concat(line.AsSpan(0, 39), "\u2026") : line;
    }

    private static string Noun(int count, string singular) => $"{count} {singular}{(count == 1 ? "" : "s")}";

    private static NotificationReply? FromAction(NotificationCategory category, NotificationAction? action, DateOnly? day)
    {
        if (action is not { } pressed) return null;
        if (CategoryOf(pressed) != category) return null;

        return pressed switch
        {
            NotificationAction.PlanNow => day is { } plan ? NotificationReply.To(NotificationRouteKind.Plan, plan) : null,
            NotificationAction.PlanLater => day is { } later ? NotificationReply.Snoozed(NotificationCategory.Plan, later) : null,
            NotificationAction.PlanSkip => day is { } skip ? NotificationReply.Skipped(skip) : null,
            NotificationAction.WrapUp => day is { } wrap ? NotificationReply.To(NotificationRouteKind.WrapUp, wrap) : null,
            NotificationAction.WrapLater => day is { } snooze ? NotificationReply.Snoozed(NotificationCategory.Wrap, snooze) : null,
            NotificationAction.OpenSources => NotificationReply.To(NotificationRouteKind.Sources),
            _ => null,
        };
    }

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
