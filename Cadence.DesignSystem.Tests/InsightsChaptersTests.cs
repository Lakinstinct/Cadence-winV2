using Cadence.Contracts;
using Cadence.DesignSystem.Insights;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The one chapter a setting owns (InsightsView.swift:39-52, 82-85): the streak is hidden with its milestones, and the other
/// eight chapters are the core's to send.
/// </summary>
public class InsightsChaptersTests
{
    private static InsightsChapterDto Chapter(InsightsChapter id, string number = "3") =>
        new(id, id.ToString(), number, null, "A claim.", "A comparison.", null, null, []);

    private static IReadOnlyList<InsightsChapterDto> All =>
        [Chapter(InsightsChapter.Plan), Chapter(InsightsChapter.Streak, "12"), Chapter(InsightsChapter.Delivery)];

    [Fact]
    public void WithTheStreakOnEveryChapterIsDrawn()
    {
        Assert.Equal(3, InsightsChapters.Shown(All, showsStreak: true).Count);
    }

    [Fact]
    public void WithTheStreakOffOnlyThatChapterGoes()
    {
        var shown = InsightsChapters.Shown(All, showsStreak: false);
        Assert.Equal(2, shown.Count);
        Assert.DoesNotContain(shown, chapter => chapter.Id == InsightsChapter.Streak);
        Assert.Equal([InsightsChapter.Plan, InsightsChapter.Delivery], shown.Select(chapter => chapter.Id));
    }

    [Fact]
    public void AHiddenStreakIsNotReported()
    {
        Assert.Equal(12, InsightsChapters.Streak(12, showsStreak: true));
        Assert.Null(InsightsChapters.Streak(12, showsStreak: false));
        Assert.Null(InsightsChapters.Streak(null, showsStreak: true));
    }
}
