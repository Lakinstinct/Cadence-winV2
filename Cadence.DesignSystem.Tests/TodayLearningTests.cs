using Cadence.DesignSystem.Today;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The learning dots: ten workdays while learning, twenty while a backfill runs, and a caption that says how many.</summary>
public sealed class TodayLearningTests
{
    [Fact]
    public void TenDotsWhileLearningAndTwentyWhileTheFirstSyncRuns()
    {
        Assert.Equal(10, TodayLearning.DotsFor(firstSync: false));
        Assert.Equal(20, TodayLearning.DotsFor(firstSync: true));
    }

    [Fact]
    public void TheFilledDotsNeverPassTheNumberOfDots()
    {
        Assert.Equal(3, TodayLearning.DoneFor(3, firstSync: false));
        Assert.Equal(10, TodayLearning.DoneFor(14, firstSync: false));
        Assert.Equal(0, TodayLearning.DoneFor(-1, firstSync: false));
        Assert.Equal(20, TodayLearning.DoneFor(25, firstSync: true));
    }

    [Fact]
    public void TheCaptionIsTheMacsLineWithTheNumbersInIt()
    {
        Assert.Equal("3 of 10 workdays until your usual range appears", TodayLearning.Caption(3, firstSync: false));
        Assert.Equal("10 of 10 workdays until your usual range appears", TodayLearning.Caption(14, firstSync: false));
    }
}
