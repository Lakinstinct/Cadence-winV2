using Cadence.DesignSystem.Today;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Stepping through earlier days in Today, pinned against the Mac's <c>Window/Today/DayBrowser.swift</c> (docs/SPEC.md 4.8).
/// The rule that matters is the one a person would notice: the arrows stop at today, and an earlier day does not follow you
/// into the next day.
/// </summary>
public class DayBrowserTests
{
    private static readonly DateOnly Today = new(2026, 10, 29);
    private static readonly DateOnly Yesterday = new(2026, 10, 28);

    [Fact]
    public void TheLiveDayShowsNothingUntilADayIsPicked()
    {
        Assert.Null(new DayBrowser().Shown(Today));
    }

    [Fact]
    public void OneStepBackShowsYesterday()
    {
        var browser = new DayBrowser();
        Assert.True(browser.Step(-1, Today));
        Assert.Equal(Yesterday, browser.Shown(Today));
    }

    [Fact]
    public void TwoStepsBackShowsTheDayBeforeThat()
    {
        var browser = new DayBrowser();
        browser.Step(-1, Today);
        browser.Step(-1, Today);
        Assert.Equal(new DateOnly(2026, 10, 27), browser.Shown(Today));
    }

    [Fact]
    public void SteppingForwardFromYesterdayReturnsToTheLiveDay()
    {
        var browser = new DayBrowser();
        browser.Step(-1, Today);
        Assert.True(browser.Step(1, Today));
        Assert.Null(browser.Shown(Today));
    }

    [Fact]
    public void TheArrowsNeverGoPastToday()
    {
        var browser = new DayBrowser();
        Assert.False(browser.Step(1, Today));
        Assert.Null(browser.Shown(Today));
    }

    [Fact]
    public void WithoutAReadNoDayIsShownAndNoStepIsTaken()
    {
        var browser = new DayBrowser { CanStep = false };
        Assert.False(browser.Step(-1, Today));
        Assert.Null(browser.Shown(Today));
    }

    [Fact]
    public void AnEarlierDayDoesNotFollowYouIntoTheNextDay()
    {
        var browser = new DayBrowser();
        browser.Step(-1, Today);
        browser.Follow(Today);
        Assert.Equal(Yesterday, browser.Shown(Today));
        browser.Follow(Today.AddDays(1));
        Assert.Null(browser.Shown(Today.AddDays(1)));
    }

    [Fact]
    public void EscapePutsTheLiveDayBack()
    {
        var browser = new DayBrowser();
        browser.Step(-1, Today);
        browser.BackToToday();
        Assert.Null(browser.Shown(Today));
    }
}
