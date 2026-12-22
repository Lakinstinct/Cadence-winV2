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

        // Two hints after the four switches, and no row carrying the keys of the settings that have no surface here.
        //
        // This expectation changed on 22 December, deliberately: the agent-sound row used to be a sentence saying nothing on
        // this side played a sound for an agent's entry. That stopped being true when the panel started playing the cue on
        // the read that sees a new agent entry, so the row became a switch that changes what the app does. Discreet mode and
        // the level picker are still sentences, because neither has a surface here yet.
        // Three hints on 23 December: the tray's count option joined discreet mode and the level picker as a thing this build
        // does not offer, said in a sentence rather than offered as a control that does nothing.
        Assert.Equal(3, rows.Count(row => row is SettingsHintRow));
        // The sound level is a row of choices now, not a sentence about the Mac's.
        var level = Assert.IsType<SettingsLevelRow>(rows.Single(row => row is SettingsLevelRow));
        Assert.Equal(Snapshot().Sounds, level.Selected);
        Assert.DoesNotContain(rows, row => row.Id is "toggle.discreet");
        Assert.Contains(rows, row => row is SettingsToggleRow toggle && toggle.Key == "agentSound" && toggle.Enabled);
        Assert.Contains(rows, row => row is SettingsHintRow hint && hint.Text.StartsWith("Discreet mode is a Mac setting", StringComparison.Ordinal));
        Assert.Contains(rows, row => row is SettingsHintRow hint && hint.Text.StartsWith("Sound plays for all six of the Mac's moments", StringComparison.Ordinal));

        // The sentences about what this build does not offer sit at the foot of the pane, after the rows they explain. On 23
        // December the tray's count option became the third of them, so the check is now "both sentences come after the level
        // row and the last row is one of them" rather than "the discreet sentence is last".
        var list = rows.ToList();
        var levelRow = list.FindIndex(row => row is SettingsLevelRow);
        var discreet = list.FindIndex(row => row is SettingsHintRow hint && hint.Text.StartsWith("Discreet mode is a Mac setting", StringComparison.Ordinal));
        var tray = list.FindIndex(row => row is SettingsHintRow hint && hint.Text.StartsWith("The tray shows the day's mark", StringComparison.Ordinal));
        Assert.True(discreet > levelRow && tray > levelRow, $"the sentences are at {discreet} and {tray}, the level row at {levelRow}");
        Assert.True(list[^1] is SettingsHintRow, "the pane ends with a sentence, not a control");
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
    public void TheTrayIconIsASentenceRatherThanARowThatCannotChange()
    {
        // Changed deliberately on 23 December: the pane carried a value row reading "Tray icon - Icon only". It looked like a
        // setting and was not one - the Windows tray draws the mark and nothing else, and no control could change it. A row that
        // states a fixed value is a dead control, so the row is gone and a sentence says what this build offers.
        var rows = GeneralPane.Rows(Snapshot());
        Assert.DoesNotContain(rows, row => row is SettingsValueRow value && value.Key == "trayIcon");
        Assert.Contains(rows, row => row is SettingsHintRow hint && hint.Text.Contains("tray shows the day's mark"));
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
