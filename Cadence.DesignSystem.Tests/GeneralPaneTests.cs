using Cadence.Contracts;
using Cadence.DesignSystem.Settings;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The General pane, pinned against the Mac's <c>SettingsRows.general</c> with one deliberate difference: a setting this
/// build has no surface for is stated as a fact rather than drawn as a switch that would change nothing.
/// </summary>
public sealed class GeneralPaneTests
{
    private static GeneralSnapshot Snapshot(
        bool? openAtLogin = true,
        bool showTempo = true,
        bool showStreak = true,
        bool agentSound = false,
        bool discreet = false) =>
        new(openAtLogin, showTempo, showStreak, agentSound, discreet, SoundLevel.Subtle);

    [Fact]
    public void OpenAtLoginIsASwitchThatReadsTheLoginItem()
    {
        var row = Assert.IsType<SettingsToggleRow>(GeneralPane.Rows(Snapshot(openAtLogin: true))[0]);
        Assert.Equal("Open Cadence at login", row.Title);
        Assert.True(row.IsOn);
        Assert.True(row.Enabled);
        Assert.Equal("Cadence keeps your day running in the background.", row.Detail);
    }

    [Fact]
    public void ALoginItemWindowsCouldNotAnswerIsOffAndSaysWhy()
    {
        var row = Assert.IsType<SettingsToggleRow>(GeneralPane.Rows(Snapshot(openAtLogin: null))[0]);
        Assert.False(row.IsOn);
        Assert.False(row.Enabled);
        Assert.Equal("Windows did not say whether Cadence starts at login.", row.Detail);
    }

    [Fact]
    public void TheStreakIsASwitchThatFollowsThePreference()
    {
        var off = Assert.IsType<SettingsToggleRow>(GeneralPane.Rows(Snapshot(showStreak: false))[1]);
        Assert.Equal("Show my streak", off.Title);
        Assert.False(off.IsOn);
        Assert.True(off.Enabled);
    }

    [Fact]
    public void TheSettingsWithNoSurfaceHereAreSentencesRatherThanDeadSwitches()
    {
        var rows = GeneralPane.Rows(Snapshot());

        // Three hints after the three switches, and no toggle or value row carrying their keys.
        Assert.Equal(3, rows.Count(row => row is SettingsHintRow));
        Assert.DoesNotContain(rows, row => row.Id is "toggle.agentSound" or "toggle.discreet");
        Assert.Contains(rows, row => row is SettingsHintRow hint && hint.Text.StartsWith("Sound when an agent logs work", StringComparison.Ordinal));
        Assert.Contains(rows, row => row is SettingsHintRow hint && hint.Text.StartsWith("Discreet mode is a Mac setting", StringComparison.Ordinal));
        Assert.Contains(rows, row => row is SettingsHintRow hint && hint.Text.StartsWith("The sound level is a Mac setting", StringComparison.Ordinal));
    }

    [Fact]
    public void ShowTempoIsASwitchNowThatThePanelDrawsTheCharacter()
    {
        var off = Assert.IsType<SettingsToggleRow>(GeneralPane.Rows(Snapshot(showTempo: false))[2]);
        Assert.Equal("showTempo", off.Key);
        Assert.Equal("Show Tempo", off.Title);
        Assert.False(off.IsOn);
        Assert.True(off.Enabled);
    }

    [Fact]
    public void TempoDrawsOnlyWhenItWasAskedForAndTheCoreNamedAPose()
    {
        Assert.True(GeneralPane.TempoVisible(showTempo: true, "sleep"));
        Assert.False(GeneralPane.TempoVisible(showTempo: false, "sleep"));
        Assert.False(GeneralPane.TempoVisible(showTempo: true, ""));
        Assert.False(GeneralPane.TempoVisible(showTempo: true, null));
    }

    [Fact]
    public void TheTrayIconIsStatedTheWayTheMacStatesItsMenuBarIcon()
    {
        var row = Assert.IsType<SettingsValueRow>(GeneralPane.Rows(Snapshot())[^1]);
        Assert.Equal("value.trayIcon", row.Id);
        Assert.Equal("Icon only", row.Value);
    }

    [Fact]
    public void AStreakShowsOnlyWhenItWasAskedForAndThereIsOne()
    {
        var streak = new StreakDto(3, DateOnly.FromDateTime(DateTime.UtcNow));

        Assert.True(GeneralPane.StreakVisible(showStreak: true, streak));
        Assert.False(GeneralPane.StreakVisible(showStreak: false, streak));
        Assert.False(GeneralPane.StreakVisible(showStreak: true, null));
    }

    [Fact]
    public void ALoginItemThatCouldNotBeSetIsSaidOutLoud()
    {
        Assert.Equal(
            "Cadence could not change whether it starts at login: schtasks exited 1: access denied",
            GeneralPane.LoginFailure("schtasks exited 1: access denied"));
        Assert.Equal("Cadence could not change whether it starts at login.", GeneralPane.LoginFailure(null));
    }
}
