namespace Cadence.DesignSystem.Sound;

/// <summary>
/// Streak milestones (docs/SPEC.md sections 5.4 and 5.6): at 5, 10, 20, 50, 100 and 200 workdays the milestone sound plays once.
///
/// Which milestones have played is remembered, so reopening a screen, relaunching, or a later read that sees the same streak
/// again never plays it twice. A milestone counts as played whether or not the sound level let it be heard: turning the sound on
/// later must not replay a morning the person has already had.
/// </summary>
public static class StreakMilestones
{
    /// <summary>The workday counts that are worth a sound, in order.</summary>
    public static IReadOnlyList<int> All { get; } = [5, 10, 20, 50, 100, 200];

    /// <summary>
    /// The highest milestone a streak of <paramref name="streak"/> reaches that has not played yet, or null when there is none.
    /// </summary>
    public static int? Reached(int streak, IReadOnlySet<int> played)
    {
        ArgumentNullException.ThrowIfNull(played);
        var fresh = All.Where(milestone => milestone <= streak && !played.Contains(milestone)).ToList();
        return fresh.Count == 0 ? null : fresh.Max();
    }

    /// <summary>Every milestone a streak of <paramref name="streak"/> has reached, played or not.</summary>
    public static IReadOnlyList<int> ReachedBy(int streak) => All.Where(milestone => milestone <= streak).ToList();
}
