namespace Cadence.DesignSystem.Today;

/// <summary>
/// The learning dots at the bottom of Today's hero (the Mac's <c>HeroChart.learning</c>): a dot per workday until the usual
/// range can be shown, and a caption that says how many are left. The numbers are the core's - <c>UsualRange.minimumDays</c>
/// is 10 and <c>UsualRange.windowDays</c> is 20, so the same ten or twenty the Mac counts.
/// </summary>
public static class TodayLearning
{
    /// <summary>Counted workdays before the usual range appears (<c>UsualRange.minimumDays</c>).</summary>
    public const int MinimumDays = 10;

    /// <summary>The window a backfill fills (<c>UsualRange.windowDays</c>).</summary>
    public const int WindowDays = 20;

    /// <summary>How many dots a state shows: ten while learning, twenty while the first sync runs.</summary>
    public static int DotsFor(bool firstSync) => firstSync ? WindowDays : MinimumDays;

    /// <summary>How many of them are filled, never more than there are dots.</summary>
    public static int DoneFor(int countedWorkdays, bool firstSync) =>
        Math.Clamp(countedWorkdays, 0, DotsFor(firstSync));

    /// <summary>
    /// The caption under the dots, in the Mac's words: "3 of 10 workdays until your usual range appears" while learning. The
    /// first sync has its own line, which the core sends as the backfill's own label, so it is not worded here.
    /// </summary>
    public static string Caption(int done, bool firstSync)
    {
        var of = DotsFor(firstSync);
        var capped = Math.Clamp(done, 0, of);
        return $"{capped} of {of} workdays until your usual range appears";
    }
}
