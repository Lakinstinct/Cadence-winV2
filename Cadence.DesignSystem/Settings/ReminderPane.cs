using System.Globalization;

namespace Cadence.DesignSystem.Settings;

/// <summary>
/// The Reminders pane (the Mac's <c>SettingsRows.reminders</c>): the sentence about what reminders never do, the wrap-time
/// chips, the switch for task titles, and where the day ends. The Mac's plan-prompt row and its weekend switch are not here:
/// this build has no plan prompt to show and no weekend rule to honour, and a row that changed nothing would be worse than
/// no row.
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
    public static IReadOnlyList<SettingsRow> Rows(
        IReadOnlyList<string> wrapTimes,
        IReadOnlyList<string> shown,
        bool? titles,
        int? dayBoundaryHour,
        int? dayBoundaryMinute)
    {
        ArgumentNullException.ThrowIfNull(wrapTimes);
        ArgumentNullException.ThrowIfNull(shown);

        return
        [
            new SettingsHintRow(NeverMentions),
            new SettingsWrapTimesRow(wrapTimes, shown),
            // A switch only when the core answered, and it says what it will do rather than what the file calls it.
            new SettingsToggleRow(
                "notificationTitles",
                "Show task titles in notifications",
                TitlesDetail,
                titles ?? false,
                Enabled: titles is not null),
            new SettingsValueRow("dayEnds", "Day ends at", DayEndsDetail, Clock(dayBoundaryHour, dayBoundaryMinute)),
        ];
    }

    /// <summary>The boundary as a clock time, or a dash when the core did not say. Never a plausible default.</summary>
    public static string Clock(int? hour, int? minute)
    {
        if (hour is not { } h || minute is not { } m) return "-";
        if (h is < 0 or > 23 || m is < 0 or > 59) return "-";
        return new TimeOnly(h, m).ToString("HH:mm", CultureInfo.InvariantCulture);
    }
}
