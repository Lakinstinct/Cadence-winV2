using Cadence.DesignSystem.Settings;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The shortcut recorder's rule (the Mac's <c>SettingsModel.setHotkey</c>, SettingsModel.swift:124-138): a chord another
/// action already uses is refused, the refusal names the action that has it, and a chord that is kept replaces that action's
/// own previous chord rather than adding a second one. The rule existed in code with nothing checking it, so UI-SET-12's third
/// part - the recorder with its clash warnings - had no evidence at all.
/// </summary>
public sealed class HotkeyTests
{
    private const int CtrlAltC = 0x43;
    private const int CtrlAltL = 0x4C;
    private const int CtrlAltD = 0x44;
    private const int ControlAlt = 0x0003;

    private static HotkeyBinding CaptureKey(int key = CtrlAltC) =>
        new(HotkeyAction.Capture, key, ControlAlt, "Ctrl+Alt+C");

    private static HotkeyBinding QuickNoteKey(int key = CtrlAltL) =>
        new(HotkeyAction.QuickNote, key, ControlAlt, "Ctrl+Alt+L");

    private static HotkeyBinding DiscreetKey(int key = CtrlAltD, string display = "Ctrl+Alt+D") =>
        new(HotkeyAction.Discreet, key, ControlAlt, display);

    [Fact]
    public void AChordAnotherActionUsesIsRefusedAndTheRefusalNamesThatAction()
    {
        // The chord, not just the display, is what clashes: this is the discreet action reaching for Capture's chord, and the
        // words it carries are the ones the pane would show for it.
        var result = Hotkeys.Set([CaptureKey(), QuickNoteKey()], DiscreetKey(key: CtrlAltC, display: "Ctrl+Alt+C"));

        Assert.False(result.Accepted);
        Assert.Equal("Ctrl+Alt+C is already used by Capture.", result.Clash);
        // Nothing was kept: the list comes back as it went in, so a refused chord cannot half-apply.
        Assert.Equal([CaptureKey(), QuickNoteKey()], result.Bindings);
    }

    [Fact]
    public void TheSameChordOnTheSameActionIsNotAClashWithItself()
    {
        var result = Hotkeys.Set([CaptureKey(), QuickNoteKey()], CaptureKey());

        Assert.True(result.Accepted);
        Assert.Null(result.Clash);
        Assert.Equal([QuickNoteKey(), CaptureKey()], result.Bindings);
    }

    [Fact]
    public void AKeptChordReplacesThatActionsOwnChordRatherThanAddingASecond()
    {
        var result = Hotkeys.Set([CaptureKey(), QuickNoteKey()], CaptureKey(key: CtrlAltD));

        Assert.True(result.Accepted);
        Assert.Equal(2, result.Bindings.Count);
        Assert.Single(result.Bindings, binding => binding.Action == HotkeyAction.Capture);
        Assert.Equal(CtrlAltD, result.Bindings.Single(binding => binding.Action == HotkeyAction.Capture).KeyCode);
    }

    [Fact]
    public void ABindingWithNoKeyAndNoModifiersDoesNotClashWithAnEmptyList()
    {
        // The default of the struct is KeyCode 0 and no modifiers. A recorder that treated that as a match would refuse the
        // first shortcut a person sets, so the guard is checked rather than assumed.
        var empty = new HotkeyBinding(HotkeyAction.Capture, 0, 0, "");
        var result = Hotkeys.Set([QuickNoteKey()], empty);

        Assert.True(result.Accepted);
        Assert.Null(result.Clash);
    }

    [Fact]
    public void TheThreeActionsAreNamedAsTheMacNamesThem()
    {
        Assert.Equal("Capture", Hotkeys.Name(HotkeyAction.Capture));
        Assert.Equal("Quick note", Hotkeys.Name(HotkeyAction.QuickNote));
        Assert.Equal("Discreet mode", Hotkeys.Name(HotkeyAction.Discreet));
    }
}
