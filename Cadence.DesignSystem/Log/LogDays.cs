using Cadence.Contracts;

namespace Cadence.DesignSystem.Log;

/// <summary>One day of the Log: the day, and that day's entries newest first.</summary>
public sealed record LogDayGroup(DateOnly Day, IReadOnlyList<EntryDto> Entries);

/// <summary>
/// The Log's ordering rule (the Mac's <c>LogList</c>): the days newest first, and inside a day the entries newest first. It
/// lived inside the view's drawing loop, where nothing could check it - the row asks for an ordering assertion and had only a
/// picture. Here it is a value, so the order is asserted rather than inferred from how a screenshot happens to look.
///
/// An entry with no time sorts after the ones that have one within its day, because a line logged without a time is the day's
/// least specific fact and putting it first would move every timed row down when one is added.
/// </summary>
public static class LogDays
{
    public static IReadOnlyList<LogDayGroup> Group(IReadOnlyList<EntryDto> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        return entries
            .OrderByDescending(entry => entry.Day)
            .ThenByDescending(entry => entry.OccurredAt ?? DateTimeOffset.MinValue)
            .GroupBy(entry => entry.Day)
            .Select(group => new LogDayGroup(group.Key, group.ToList()))
            .ToList();
    }
}
