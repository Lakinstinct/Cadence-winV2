using Cadence.DesignSystem.Settings;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The Reminders pane, in the Mac's order (Settings/SettingsRows.swift, <c>reminders</c> at b720f22): the sentence about what
/// reminders never do, the wrap-time chips, the titles switch, then where the day ends.
/// </summary>
public sealed class ReminderPaneTests
{
    private static IReadOnlyList<SettingsRow> Pane(bool? titles = false, int? hour = 4, int? minute = 0) =>
        ReminderPane.Rows(["17:30"], ["17:30", "18:00"], titles, hour, minute);

    [Fact]
    public void TheRowsAreTheMacsOrder()
    {
        var rows = Pane();

        Assert.IsType<SettingsHintRow>(rows[0]);
        Assert.IsType<SettingsWrapTimesRow>(rows[1]);
        Assert.IsType<SettingsToggleRow>(rows[2]);
        var dayEnds = Assert.IsType<SettingsValueRow>(rows[3]);
        Assert.Equal("dayEnds", dayEnds.Key);
    }

    [Fact]
    public void TheSwitchIsTheCoresAnswerAndSaysWhatOffMeans()
    {
        var on = Assert.IsType<SettingsToggleRow>(Pane(titles: true)[2]);
        Assert.Equal("notificationTitles", on.Key);
        Assert.Equal("Show task titles in notifications", on.Title);
        Assert.Equal("Off shows counts only.", on.Detail);
        Assert.True(on.IsOn);
        Assert.True(on.Enabled);

        var off = Assert.IsType<SettingsToggleRow>(Pane(titles: false)[2]);
        Assert.False(off.IsOn);
    }

    [Fact]
    public void ASwitchTheCoreDidNotAnswerIsOffAndDisabledRatherThanGuessed()
    {
        var row = Assert.IsType<SettingsToggleRow>(Pane(titles: null)[2]);
        Assert.False(row.IsOn);
        Assert.False(row.Enabled);
    }

    [Fact]
    public void TheDayBoundaryIsAClockTimeOrADash()
    {
        Assert.Equal("04:00", ReminderPane.Clock(4, 0));
        Assert.Equal("23:59", ReminderPane.Clock(23, 59));
        // A dash where a value belongs, rather than a plausible default: the core did not answer.
        Assert.Equal("-", ReminderPane.Clock(null, 30));
        Assert.Equal("-", ReminderPane.Clock(24, 0));
        Assert.Equal("-", ReminderPane.Clock(4, 60));
    }

    [Fact]
    public void TheOpeningSentenceIsTheMacsOwnLine()
    {
        Assert.Equal("Reminders never mention your streak, and never use titles unless you ask.", ReminderPane.NeverMentions);
        Assert.Equal(
            ReminderPane.NeverMentions,
            Assert.IsType<SettingsHintRow>(Pane()[0]).Text);
    }
}
