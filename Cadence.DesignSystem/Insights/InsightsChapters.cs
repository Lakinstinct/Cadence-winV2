using Cadence.Contracts;

namespace Cadence.DesignSystem.Insights;

/// <summary>
/// What the Insights page shows of the chapters the core sent. One chapter is a setting's to take away: the streak, which is
/// hidden with its milestones when the person turns the streak off (the Mac's <c>Insights/InsightsView.swift</c> lines 39-52
/// and 82-85). Everything else is the core's, so it is drawn as sent rather than filtered here.
/// </summary>
public static class InsightsChapters
{
    /// <summary>The chapters to draw, in the order the core sent them.</summary>
    public static IReadOnlyList<InsightsChapterDto> Shown(IReadOnlyList<InsightsChapterDto> chapters, bool showsStreak)
        => showsStreak
            ? chapters
            : chapters.Where(chapter => chapter.Id != InsightsChapter.Streak).ToList();

    /// <summary>
    /// The streak a page may report, or null when the setting hides it. Kept apart from the chapter list so a milestone is
    /// never reached by a number nobody is being shown.
    /// </summary>
    public static int? Streak(int? current, bool showsStreak) => showsStreak ? current : null;
}
