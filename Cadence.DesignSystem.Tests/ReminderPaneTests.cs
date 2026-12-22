using Cadence.Contracts;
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
        ReminderPane.Rows(["17:30"], ["17:30", "18:00"], titles, hour, minute, [new ReminderDto(ReminderKind.Plan, At: "09:15")]);

    [Fact]
    public void TheRowsAreTheMacsOrder()
    {
        var rows = Pane();

        Assert.IsType<SettingsHintRow>(rows[0]);
        Assert.Equal("planPrompt", Assert.IsType<SettingsValueRow>(rows[1]).Key);
        Assert.IsType<SettingsWrapTimesRow>(rows[2]);
        Assert.IsType<SettingsToggleRow>(rows[3]);
        var dayEnds = Assert.IsType<SettingsValueRow>(rows[4]);
        Assert.Equal("dayEnds", dayEnds.Key);
    }

    [Theory]
    [InlineData(null, "Off")]
    [InlineData("at:09:15", "09:15")]
    [InlineData("after:dayStart+2h", "2 hours after your day starts")]
    [InlineData("after:dayStart+1h", "1 hour after your day starts")]
    [InlineData("after:dayStart+30m", "30 min after your day starts")]
    [InlineData("after:dayStart+", "When your day starts")]
    [InlineData("neither:", "When your day starts")]
    public void ThePlanPromptIsSaidInTheMacsWords(string? reminder, string expected)
    {
        IReadOnlyList<ReminderDto>? reminders = reminder switch
        {
            null => [],
            "neither:" => [new ReminderDto(ReminderKind.Plan)],
            _ when reminder.StartsWith("at:", StringComparison.Ordinal) =>
                [new ReminderDto(ReminderKind.Plan, At: reminder[3..])],
            _ => [new ReminderDto(ReminderKind.Plan, After: reminder["after:".Length..])],
        };

        Assert.Equal(expected, ReminderPane.PlanPrompt(reminders));
    }

    [Fact]
    public void ThePlanRowCarriesThePlanReminderAndIgnoresTheWrapOnes()
    {
        var rows = ReminderPane.Rows(
            ["17:30"], ["17:30"], titles: false, dayBoundaryHour: 4, dayBoundaryMinute: 0,
            reminders: [new ReminderDto(ReminderKind.Wrap, At: "17:30"), new ReminderDto(ReminderKind.Plan, After: "dayStart+2m")]);

        Assert.Equal("2 min after your day starts", Assert.IsType<SettingsValueRow>(rows[1]).Value);
    }

    [Fact]
    public void TheSwitchIsTheCoresAnswerAndSaysWhatOffMeans()
    {
        var on = Assert.IsType<SettingsToggleRow>(Pane(titles: true)[3]);
        Assert.Equal("notificationTitles", on.Key);
        Assert.Equal("Show task titles in notifications", on.Title);
        Assert.Equal("Off shows counts only.", on.Detail);
        Assert.True(on.IsOn);
        Assert.True(on.Enabled);

        var off = Assert.IsType<SettingsToggleRow>(Pane(titles: false)[3]);
        Assert.False(off.IsOn);
    }

    [Fact]
    public void ASwitchTheCoreDidNotAnswerIsOffAndDisabledRatherThanGuessed()
    {
        var row = Assert.IsType<SettingsToggleRow>(Pane(titles: null)[3]);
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
