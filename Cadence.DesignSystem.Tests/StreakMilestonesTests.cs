using Cadence.DesignSystem.Sound;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The six streak milestones and when one has been reached. The rule that matters is the once-only one: a milestone that has
/// played never plays again, whatever the streak does afterwards.
/// </summary>
public sealed class StreakMilestonesTests
{
    [Fact]
    public void TheSixMilestonesAreTheSpecs()
    {
        Assert.Equal([5, 10, 20, 50, 100, 200], StreakMilestones.All);
    }

    [Fact]
    public void AStreakBelowTheFirstReachesNothing()
    {
        Assert.Null(StreakMilestones.Reached(4, new HashSet<int>()));
        Assert.Empty(StreakMilestones.ReachedBy(4));
    }

    [Fact]
    public void AStreakReachesTheHighestMilestoneItPasses()
    {
        Assert.Equal(5, StreakMilestones.Reached(5, new HashSet<int>()));
        Assert.Equal(10, StreakMilestones.Reached(12, new HashSet<int>()));
        Assert.Equal(200, StreakMilestones.Reached(365, new HashSet<int>()));
    }

    [Fact]
    public void AMilestoneAlreadyPlayedIsNotReachedAgain()
    {
        var played = new HashSet<int> { 5 };
        Assert.Null(StreakMilestones.Reached(5, played));
        Assert.Equal(10, StreakMilestones.Reached(10, played));
    }

    [Fact]
    public void AStreakThatPassesSeveralAtOnceReachesTheHighest()
    {
        // A first read at 23 workdays: 5, 10 and 20 are all behind it, and the sound plays once.
        Assert.Equal(20, StreakMilestones.Reached(23, new HashSet<int>()));
        Assert.Equal([5, 10, 20], StreakMilestones.ReachedBy(23));
    }

    [Fact]
    public void EveryMilestoneBehindTheStreakIsRecordedSoNoneCanReplay()
    {
        var played = new HashSet<int>(StreakMilestones.ReachedBy(23));
        Assert.Null(StreakMilestones.Reached(23, played));
        Assert.Null(StreakMilestones.Reached(21, played));
        Assert.Equal(50, StreakMilestones.Reached(50, played));
    }
}
