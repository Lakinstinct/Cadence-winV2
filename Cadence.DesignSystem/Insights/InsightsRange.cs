using Cadence.Contracts;

namespace Cadence.DesignSystem.Insights;

/// <summary>
/// The three ranges Insights offers (the Mac's <c>InsightsRange</c>, docs/SPEC.md section 5.4): Week, Month, Cycle.
/// </summary>
public enum InsightsRange { Week, Month, Cycle }

/// <summary>
/// The days each range covers, ported from the core's own <c>SummaryRange.resolve</c>. Pure, so the dates are checked without a
/// store or a window: a week starts on Monday, a month on the first, and a cycle at the review cycle's start, falling back to
/// the first of October on or before today when the config has no usable start.
/// </summary>
public static class InsightsRanges
{
    /// <summary>
    /// The segment a range kind belongs to, or null for the two kinds that have no segment of their own - Custom and
    /// SinceDate - which is what keeps the page showing the range it was showing rather than an empty bar. The rule lived as a
    /// private switch inside the view, where nothing could check it; here it is a value that can.
    /// </summary>
    public static InsightsRange? Segment(RangeKind kind) => kind switch
    {
        RangeKind.Week => InsightsRange.Week,
        RangeKind.Month => InsightsRange.Month,
        RangeKind.Cycle => InsightsRange.Cycle,
        _ => null,
    };

    /// <summary>The three ranges in the Mac's own order: Week, Month, Cycle.</summary>
    public static IReadOnlyList<InsightsRange> All { get; } = [InsightsRange.Week, InsightsRange.Month, InsightsRange.Cycle];

    public static string Title(this InsightsRange range) => range switch
    {
        InsightsRange.Week => "Week",
        InsightsRange.Month => "Month",
        _ => "Cycle",
    };

    /// <summary>The first and last day of a range.</summary>
    public static (DateOnly From, DateOnly To) Resolve(this InsightsRange range, DateOnly today, DateOnly? cycleStart = null) =>
        range switch
        {
            InsightsRange.Week => (MondayOf(today), today),
            InsightsRange.Month => (new DateOnly(today.Year, today.Month, 1), today),
            _ => (CycleStart(today, cycleStart), today),
        };

    /// <summary>The Monday of the week a day falls in, which is the Mac's own week.</summary>
    public static DateOnly MondayOf(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    /// <summary>
    /// The review cycle's start: the one the config gives when it is usable, and otherwise the 1st of October on or before
    /// today, which is the financial year start.
    /// </summary>
    public static DateOnly CycleStart(DateOnly today, DateOnly? configured = null)
    {
        if (configured is { } start && start <= today) return start;
        var year = today.Month >= 10 ? today.Year : today.Year - 1;
        return new DateOnly(year, 10, 1);
    }

    /// <summary>The range as the bridge takes it, with the label the page shows above its chapters.</summary>
    public static RangeDto ToRange(this InsightsRange range, DateOnly today, DateOnly? cycleStart = null)
    {
        var (from, to) = range.Resolve(today, cycleStart);
        var kind = range switch
        {
            InsightsRange.Week => RangeKind.Week,
            InsightsRange.Month => RangeKind.Month,
            _ => RangeKind.Cycle,
        };

        return new RangeDto(kind, from, to, $"{from:d MMM} to {to:d MMM}");
    }
}
