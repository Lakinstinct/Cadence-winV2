using Cadence.Contracts;

namespace Cadence.DesignSystem.Notifications;

/// <summary>
/// The two things a person does to a reminder that the core does not know about, because they are about this app's own
/// window of attention rather than about the day: putting one off for half an hour, and saying "not today" to the plan prompt.
///
/// The Mac keeps both app-side for the same reason, and its plan input carries them. Here they are a small list with a rule
/// each, so the effect of a button can be tested without a notification area:
///
/// - "In 30 min" adds the same reminder once, half an hour from now, under one fixed identifier per kind and day, so pressing it
///   twice replaces the first rather than stacking a second.
/// - "Skip today" stops the plan prompt for that day and cancels a plan reminder that was already put off.
/// - Neither survives a restart: a put-off from before the app closed is a reminder the person has already moved past, and
///   replaying it on the next launch would be worse than dropping it.
/// </summary>
public sealed class NotificationSnoozes
{
    /// <summary>How long a put-off lasts, the Mac's own half hour.</summary>
    public const int SnoozeMinutes = 30;

    private readonly List<PlannedNotificationDto> _snoozed = [];
    private readonly HashSet<DateOnly> _skippedPlanDays = [];

    /// <summary>The reminders put off and still waiting.</summary>
    public IReadOnlyList<PlannedNotificationDto> Snoozed => _snoozed;

    /// <summary>The days whose plan prompt was declined.</summary>
    public IReadOnlyCollection<DateOnly> SkippedPlanDays => _skippedPlanDays;

    /// <summary>
    /// Applies a reply that changes what should be on screen. Returns true when it did something, so a caller can say so in the
    /// log rather than leaving a press with no trace.
    /// </summary>
    public bool Apply(NotificationReply reply, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(reply);
        if (reply.Day is not { } day) return false;

        if (reply.SkipToday)
        {
            _skippedPlanDays.Add(day);
            _snoozed.RemoveAll(item => item.Category == NotificationCategory.Plan && item.Day == day);
            return true;
        }

        if (!reply.Snooze) return false;

        var category = reply.Route == NotificationRouteKind.WrapUp ? NotificationCategory.Wrap : NotificationCategory.Plan;
        var id = $"{Prefix(category)}.{day:yyyy-MM-dd}.later";
        _snoozed.RemoveAll(item => item.Id == id);
        _snoozed.Add(new PlannedNotificationDto(
            id,
            category,
            day,
            now.AddMinutes(SnoozeMinutes),
            category == NotificationCategory.Plan ? $"Plan {NotificationReplyPlan.WeekdayName(day)}" : $"Wrap up {NotificationReplyPlan.WeekdayName(day)}",
            category == NotificationCategory.Plan ? "Nothing carried over." : NotificationReplyPlan.UnknownCountsBody,
            NotificationReplyPlan.Actions(category)));
        return true;
    }

    /// <summary>
    /// The reminders that should be on screen now: the core's plan, minus a plan prompt whose day was declined, plus whatever was
    /// put off and is still ahead. A put-off that has come due is handed back to the caller once, as due now.
    /// </summary>
    public IReadOnlyList<PlannedNotificationDto> Effective(IReadOnlyList<PlannedNotificationDto> plan, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var effective = plan
            .Where(item => !(item.Category == NotificationCategory.Plan && item.Day is { } day && _skippedPlanDays.Contains(day)))
            .ToList();

        foreach (var snooze in _snoozed.ToList())
        {
            if (snooze.At <= now)
            {
                // Due: shown now, and taken off the list so the next read does not show it again.
                effective.Add(snooze with { At = now });
                _snoozed.Remove(snooze);
                continue;
            }

            effective.Add(snooze);
        }

        return effective;
    }

    /// <summary>Forgets every put-off and every skipped day, for a host that starts a new session.</summary>
    public void Clear()
    {
        _snoozed.Clear();
        _skippedPlanDays.Clear();
    }

    private static string Prefix(NotificationCategory category) => category switch
    {
        NotificationCategory.Plan => "plan",
        NotificationCategory.Wrap => "wrap",
        _ => "notice",
    };
}
