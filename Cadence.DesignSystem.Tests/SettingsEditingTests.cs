using Cadence.Contracts;
using Cadence.DesignSystem.Settings;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Settings' two editing rules, pinned against the Mac's <c>SettingsModel</c>: the wrap-up time chips and the shortcut
/// recorder. These are the controls that write, which is where a quiet mistake costs a person their settings.
/// </summary>
public sealed class SettingsEditingTests
{
    [Fact]
    public void AToggledTimeIsAddedOrTakenAwayInTheOrderItWasAdded()
    {
        var times = WrapTimes.Add([], 17, 30);
        Assert.Equal(["17:30"], times);

        times = WrapTimes.Add(times, 18, 0);
        Assert.Equal(["17:30", "18:00"], times);

        times = WrapTimes.Toggle(times, "17:30");
        Assert.Equal(["18:00"], times);

        times = WrapTimes.Toggle(times, "18:00");
        Assert.Empty(times);
    }

    [Fact]
    public void AddingATimeThatIsAlreadyThereDoesNotAddItTwice()
    {
        var times = WrapTimes.Add([], 17, 30);
        var again = WrapTimes.Add(times, 17, 30);
        Assert.Single(again);
        Assert.Equal(["17:30"], again);
    }

    [Fact]
    public void ATimesShapeIsTheOnlyShapeKept()
    {
        Assert.Equal("07:05", WrapTimes.Format(7, 5));
        Assert.Equal("00:00", WrapTimes.Format(0, 0));
        Assert.Equal("23:59", WrapTimes.Format(23, 59));

        Assert.True(WrapTimes.IsValid("17:30"));
        Assert.False(WrapTimes.IsValid("24:00"));
        Assert.False(WrapTimes.IsValid("17:60"));
        Assert.False(WrapTimes.IsValid("5:30 pm"));
    }

    [Fact]
    public void AShortcutAnotherActionAlreadyUsesIsRefusedAndNamesIt()
    {
        HotkeyBinding[] bindings =
        [
            new(HotkeyAction.Capture, 37, 1 << 18 | 1 << 19, "Ctrl+Alt+L"),
            new(HotkeyAction.QuickNote, 38, 1 << 18, "Ctrl+K"),
        ];

        var refused = Hotkeys.Set(bindings, new HotkeyBinding(HotkeyAction.Discreet, 37, 1 << 18 | 1 << 19, "Ctrl+Alt+L"));

        Assert.False(refused.Accepted);
        Assert.Equal("Ctrl+Alt+L is already used by Capture.", refused.Clash);
        Assert.Equal(bindings, refused.Bindings);
    }

    [Fact]
    public void AFreeShortcutIsKeptAndReplacesTheOneItBelongsTo()
    {
        HotkeyBinding[] bindings =
        [
            new(HotkeyAction.Capture, 37, 1 << 18 | 1 << 19, "Ctrl+Alt+L"),
            new(HotkeyAction.QuickNote, 38, 1 << 18, "Ctrl+K"),
        ];

        var kept = Hotkeys.Set(bindings, new HotkeyBinding(HotkeyAction.Capture, 40, 1 << 18, "Ctrl+O"));

        Assert.True(kept.Accepted);
        Assert.Null(kept.Clash);
        Assert.Equal(2, kept.Bindings.Count);
        Assert.Contains(kept.Bindings, binding => binding.Action == HotkeyAction.Capture && binding.Display == "Ctrl+O");
    }

    [Fact]
    public void TheSameActionMayKeepItsOwnKey()
    {
        HotkeyBinding[] bindings = [new(HotkeyAction.Capture, 37, 1, "Ctrl+L")];
        var kept = Hotkeys.Set(bindings, new HotkeyBinding(HotkeyAction.Capture, 37, 1, "Ctrl+L"));

        Assert.True(kept.Accepted);
        Assert.Single(kept.Bindings);
    }

    [Fact]
    public void TheThreeActionsSayTheirOwnNames()
    {
        Assert.Equal("Capture", Hotkeys.Name(HotkeyAction.Capture));
        Assert.Equal("Quick note", Hotkeys.Name(HotkeyAction.QuickNote));
        Assert.Equal("Discreet mode", Hotkeys.Name(HotkeyAction.Discreet));
    }
}

/// <summary>
/// The rows a Settings pane is made of, pinned against the Mac's <c>SettingsRow</c>: every kind has a stable id, because the
/// id is what a capture and a test can name a row by.
/// </summary>
public sealed class SettingsRowsTests
{
    [Fact]
    public void EveryKindHasItsOwnStableId()
    {
        Assert.Equal("toggle.sounds", new SettingsToggleRow("sounds", "Sounds", null, true, true).Id);
        Assert.Equal("value.folder", new SettingsValueRow("folder", "Folder", null, "~/Cadence", Mono: true).Id);
        Assert.Equal("sound", new SettingsSoundRow("Subtle").Id);
        Assert.Equal("wrapTimes", new SettingsWrapTimesRow([], []).Id);
        Assert.Equal("hotkey.Capture", new SettingsHotkeyRow(new HotkeyBinding(HotkeyAction.Capture, 37, 1, "Ctrl+L"), "Capture").Id);
        Assert.Equal("status.fileVault", new SettingsStatusRow("fileVault", "FileVault is on", true).Id);
        Assert.Equal("hint.Changes are saved as you make them.", new SettingsHintRow("Changes are saved as you make them.").Id);
        Assert.Equal(
            "source.GitHub",
            new SettingsSourceRowData("GitHub", "GitHub", "gh pr list", "Pull requests", [], "Needs approval", CollectorState.NeedsApproval, SourceAction.Approve).Id);
        Assert.Equal("buttons", new SettingsButtonRow(["Export", "Delete"]).Id);
        Assert.Equal("about", new SettingsAboutHeaderRow("Cadence 0.1").Id);
    }

    [Fact]
    public void TheReminderChipsAreThePresetsThenWhateverElseTheConfigHolds()
    {
        string[] presets = ["17:00", "17:30", "18:00"];

        Assert.Equal(
            ["17:00", "17:30", "18:00", "19:15", "20:45"],
            SettingsChips.Shown(presets, ["17:30", "19:15", "20:45"]));

        Assert.Equal(["17:00", "17:30", "18:00"], SettingsChips.Shown(presets, ["17:00", "17:00"]));

        Assert.Equal(presets, SettingsChips.Shown(presets, []));
    }
}
