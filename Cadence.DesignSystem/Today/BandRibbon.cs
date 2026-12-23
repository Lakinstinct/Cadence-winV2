using Cadence.Contracts;

namespace Cadence.DesignSystem.Today;

/// <summary>
/// The usual range as it stood on each date, which the band draws as a ribbon behind its dots (the Mac's <c>ribbon</c> in
/// TodayBandView.swift:114-137): the high to the median in one tone, the median to the low in the other, and the whole thing
/// stroked when contrast is increased.
///
/// The values are the core's: each point carries the usual range as the core computed it for that date, and today carries its own.
/// This decides which points have a range and which half of it each band takes, so the drawing is arithmetic that a test can check
/// rather than a shape that merely looks plausible - a two-tone fill with the split in the wrong place is wrong and looks fine.
/// </summary>
public static class BandRibbon
{
    /// <summary>One step of a ribbon: the point it belongs to and the two values that bound this band there.</summary>
    public sealed record Step(int Index, int Upper, int Lower);

    /// <summary>
    /// The two bands over the run of dates that have a usual range, or null when none does. The run starts at the first date with a
    /// range and runs to today, which is the Mac's rule: a range is drawn from the day it could first be read, and today's own range
    /// is the last step.
    /// </summary>
    public static (IReadOnlyList<Step> High, IReadOnlyList<Step> Low)? Bands(TodayBandDto band)
    {
        ArgumentNullException.ThrowIfNull(band);

        // History, then today: the Mac maps `history.map(\.usual) + [band.usual]`.
        var steps = new List<(int? Low, int? Median, int? High)>(band.History.Count + 1);
        foreach (var point in band.History) steps.Add((point.UsualLow, point.UsualMedian, point.UsualHigh));
        steps.Add((band.UsualLow, band.UsualMedian, band.UsualHigh));

        var start = steps.FindIndex(step => step.Low is not null);
        if (start < 0) return null;

        var high = new List<Step>();
        var low = new List<Step>();
        for (var index = start; index < steps.Count; index++)
        {
            var step = steps[index];
            // A date whose range the core did not send cannot be split, so the run stops there rather than inventing a middle.
            if (step is not { Low: { } lowValue, Median: { } median, High: { } highValue }) break;
            high.Add(new Step(index, highValue, median));
            low.Add(new Step(index, median, lowValue));
        }

        return high.Count == 0 ? null : (high, low);
    }
}
