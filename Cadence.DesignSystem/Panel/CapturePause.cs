using System.Globalization;

namespace Cadence.DesignSystem.Panel;

/// <summary>
/// When "Pause capture" pauses until (the Mac's <c>CapturePause.suggestedEnd</c>): the top of the hour after next, so a pause
/// taken at 13:32 runs to 15:00 and a pause taken at 14:59 runs to 16:00. Never a fixed number of minutes, because a pause that
/// ends mid-meeting is worse than no pause at all.
/// </summary>
public static class CapturePause
{
    /// <summary>The end a pause taken now would have: the start of this hour plus two hours.</summary>
    public static DateTimeOffset SuggestedEnd(DateTimeOffset now)
    {
        var hourStart = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, 0, 0, now.Offset);
        return hourStart.AddHours(2);
    }

    /// <summary>The end as the menu says it: a clock time in the machine's own zone.</summary>
    public static string ClockText(DateTimeOffset until) =>
        until.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
}
