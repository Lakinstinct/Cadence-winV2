using System.Globalization;

namespace Cadence.DesignSystem.Sheets;

/// <summary>
/// The date as a sheet says it, from the Mac's <c>SheetDate</c>: "Thursday 29 Oct" above the title, and the weekday alone
/// where a sheet needs only that. Built from a template so a culture's own order is kept rather than assumed.
/// </summary>
public static class SheetDate
{
    public static string Kicker(DateOnly date, CultureInfo? culture = null) =>
        date.ToDateTime(TimeOnly.MinValue).ToString("dddd d MMM", culture ?? CultureInfo.CurrentCulture);

    public static string Weekday(DateOnly date, CultureInfo? culture = null) =>
        date.ToDateTime(TimeOnly.MinValue).ToString("dddd", culture ?? CultureInfo.CurrentCulture);
}
