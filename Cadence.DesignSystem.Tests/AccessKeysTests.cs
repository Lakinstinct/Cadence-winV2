using Cadence.DesignSystem.Panel;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The access keys. The rule is the one a keyboard user feels: on one surface, no two controls answer to the same letter, and a
/// key is a single letter rather than a word.
/// </summary>
public sealed class AccessKeysTests
{
    [Fact]
    public void NoSurfaceGivesTwoControlsTheSameLetter()
    {
        foreach (var surface in AccessKeys.Surfaces)
        {
            var keys = AccessKeys.For(surface);
            Assert.Equal(keys.Count, keys.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }
    }

    [Fact]
    public void EveryKeyIsOneLetter()
    {
        foreach (var surface in AccessKeys.Surfaces)
        {
            foreach (var key in AccessKeys.For(surface))
            {
                Assert.Single(key);
                Assert.True(char.IsLetter(key[0]));
            }
        }
    }

    [Fact]
    public void TheTwoTypingSurfacesBothReachTheirFieldAndTheirAction()
    {
        Assert.Contains(AccessKeys.PanelLog, AccessKeys.For("Panel"));
        Assert.Contains(AccessKeys.PanelAction, AccessKeys.For("Panel"));
        Assert.Contains(AccessKeys.TodayLog, AccessKeys.For("Today"));
        Assert.Contains(AccessKeys.TodayAction, AccessKeys.For("Today"));
    }

    [Fact]
    public void ASurfaceWithNoKeysSaysSoRatherThanBorrowingAnothers()
    {
        Assert.Empty(AccessKeys.For("Log"));
        Assert.Empty(AccessKeys.For("Insights"));
    }
}
