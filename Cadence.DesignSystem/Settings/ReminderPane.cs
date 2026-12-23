using System.Globalization;
using Cadence.Contracts;

namespace Cadence.DesignSystem.Settings;

/// <summary>
/// The Reminders pane (the Mac's <c>SettingsRows.reminders</c>): the sentence about what reminders never do, the wrap-time
/// chips, the switch for task titles, and where the day ends. The Mac's weekend switch is not here: the Mac stores it and
/// nothing reads it, so drawing it would copy a switch that changes nothing.
/// </summary>
public static class ReminderPane
{
    /// <summary>The Mac's opening sentence, in its words.</summary>
    public const string NeverMentions = "Reminders never mention your streak, and never use titles unless you ask.";

    public const string TitlesDetail = "Off shows counts only.";

    public const string DayEndsDetail = "Work after midnight still counts for the day before.";

    /// <param name="wrapTimes">The wrap times the config holds.</param>
    /// <param name="shown">The chips to draw: the presets, then any time the config holds that is not one of them.</param>
    /// <param name="titles">Whether a reminder may name a task, from the config. Null when the core did not answer.</param>
    /// <param name="dayBoundaryHour">The hour the day ends at, from the config.</param>
    /// <param name="dayBoundaryMinute">The minute the day ends at, from the config.</param>
    /// <param name="reminders">Every reminder the config holds, so the plan prompt can be said the way the Mac says it.</param>
    public static IReadOnlyList<SettingsRow> Rows(
        IReadOnlyList<string> wrapTimes,
        IReadOnlyList<string> shown,
        bool? titles,
        int? dayBoundaryHour,
        int? dayBoundaryMinute,
        IReadOnlyList<ReminderDto>? reminders = null)
    {
        ArgumentNullException.ThrowIfNull(wrapTimes);
        ArgumentNullException.ThrowIfNull(shown);

        return
        [
            new SettingsHintRow(NeverMentions),
            new SettingsValueRow("planPrompt", "Plan prompt", null, PlanPrompt(reminders)),
            new SettingsWrapTimesRow(wrapTimes, shown),
            // A switch only when the core answered, and it says what it will do rather than what the file calls it.
            new SettingsToggleRow(
                "notificationTitles",
                "Show task titles in notifications",
                TitlesDetail,
                titles ?? false,
                Enabled: titles is not null),
            new SettingsValueRow("dayEnds", "Day ends at", DayEndsDetail, Clock(dayBoundaryHour, dayBoundaryMinute)),
            // The pane's own sentence about saving, in the pane's own rows. The Mac's reminders pane returns its hints from
            // the pane function itself (Settings/SettingsRows.swift, reminders(_:) opens with its hint), so a row list that
            // stops short of the hints is a fragment of the pane - and a sheet that draws it cannot show what the pane shows.
            // This sentence is this build's own: the Mac says "Changes are saved as you pick them", which promised more than
            // the code does, and what is true here is the chips.
            new SettingsHintRow("Times you add are saved when you add them."),
        ];
    }

    /// <summary>The boundary as a clock time, or a dash when the core did not say. Never a plausible default.</summary>
    public static string Clock(int? hour, int? minute)
    {
        if (hour is not { } h || minute is not { } m) return "-";
        if (h is < 0 or > 23 || m is < 0 or > 59) return "-";
        return new TimeOnly(h, m).ToString("HH:mm", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// When the plan prompt fires, in the Mac's own words (Settings/SettingsRows.swift, <c>planPrompt</c>): "Off" when the
    /// config has no plan reminder, a clock when it holds a time, "N hours after your day starts" when it is relative to the
    /// day's start, and "When your day starts" for anything else. The core validates the shape, so a string that parses here
    /// is one the core wrote.
    /// </summary>
    public static string PlanPrompt(IReadOnlyList<ReminderDto>? reminders)
    {
        var plan = reminders?.FirstOrDefault(reminder => reminder.Kind == ReminderKind.Plan);
        if (plan is null) return "Off";

        if (plan.At is { Length: > 0 } at && TryClock(at, out var hour, out var minute)) return Clock(hour, minute);

        const string prefix = "dayStart+";
        if (plan.After is { Length: > 0 } after && after.StartsWith(prefix, StringComparison.Ordinal))
        {
            var amount = after[prefix.Length..];
            if (amount.Length > 1 && amount[^1] == 'h' && int.TryParse(amount[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var hours))
            {
                return hours == 1 ? "1 hour after your day starts" : $"{hours} hours after your day starts";
            }

            if (amount.Length > 1 && amount[^1] == 'm' && int.TryParse(amount[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var minutes))
            {
                return $"{minutes} min after your day starts";
            }
        }

        return "When your day starts";
    }

    private static bool TryClock(string text, out int hour, out int minute)
    {
        hour = 0;
        minute = 0;
        var parts = text.Split(':');
        return parts.Length == 2
            && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out hour)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out minute)
            && hour is >= 0 and <= 23
            && minute is >= 0 and <= 59;
    }
}
