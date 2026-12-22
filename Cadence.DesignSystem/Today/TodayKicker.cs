using System.Globalization;

namespace Cadence.DesignSystem.Today;

/// <summary>
/// The line above the hero's headline: the date, the day's first activity and whether it is on call, in the Mac's own words
/// (<c>TodayInput.kicker</c>: "Thursday 29 Oct, first activity 09:41, on call"). It is a model rather than a string built in the
/// view so the format is tested where it can be, including the day a person would notice being wrong.
/// </summary>
public static class TodayKicker
{
    /// <summary>The date as the Mac writes it: the weekday's full name, the day of the month, the short month.</summary>
    public static string Date(DateOnly date) =>
        $"{date.DayOfWeek.ToString()}, {date.Day.ToString(CultureInfo.InvariantCulture)} {Month(date.Month)}";

    /// <summary>
    /// The whole line. A missing first activity is left out rather than shown as a zero, and on call is added only when it is
    /// true, so the line never says something the day has not.
    /// </summary>
    public static string For(DateOnly date, TimeOnly? firstActivity = null, bool onCall = false)
    {
        var parts = new List<string> { Date(date) };
        if (firstActivity is { } start) parts.Add($"first activity {start.ToString("HH:mm", CultureInfo.InvariantCulture)}");
        if (onCall) parts.Add("on call");
        return string.Join(", ", parts);
    }

    /// <summary>The Mac's short month names, which are the same eleven in any locale it ships: the format is fixed on purpose.</summary>
    private static string Month(int month) => month switch
    {
        1 => "Jan", 2 => "Feb", 3 => "Mar", 4 => "Apr", 5 => "May", 6 => "Jun",
        7 => "Jul", 8 => "Aug", 9 => "Sep", 10 => "Oct", 11 => "Nov", 12 => "Dec",
        _ => throw new ArgumentOutOfRangeException(nameof(month), month, "There is no such month."),
    };
}
