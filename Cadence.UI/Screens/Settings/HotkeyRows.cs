using Cadence.Contracts;
using Cadence.DesignSystem.Settings;
using Platform = Cadence.Platform;

namespace Cadence.UI.Screens.Settings;

/// <summary>
/// Where the config's shortcut text and the recorder's key press meet the rule in <see cref="Hotkeys"/>. This is the only
/// place they meet: config.json keeps "Ctrl+Alt+L", the rule compares key codes and modifiers, and the pane shows the
/// written chord, so both sides are read and written through <see cref="Platform.Hotkeys"/> rather than the format being
/// spelled out a second time here.
/// </summary>
public static class HotkeyRows
{
    /// <summary>The three rows the Capture pane draws, from the text the config holds.</summary>
    public static IReadOnlyList<SettingsHotkeyRow> From(string capture, string quickNote, string discreet) =>
    [
        new(Binding(HotkeyAction.Capture, capture), "Capture hotkey"),
        new(Binding(HotkeyAction.QuickNote, quickNote), "Quick note"),
        new(Binding(HotkeyAction.Discreet, discreet), "Discreet mode"),
    ];

    /// <summary>
    /// A binding from the text the config holds. Text that is not a chord keeps its own words and no key code, so the pane
    /// shows what the file says and the recorder cannot mistake it for a shortcut something else is holding.
    /// </summary>
    public static HotkeyBinding Binding(HotkeyAction action, string text) =>
        Platform.Hotkeys.TryParse(text, out var chord)
            ? Chord(action, chord.VirtualKey, chord.Modifiers & ~Platform.Hotkeys.NoRepeat)
            : new HotkeyBinding(action, 0, 0, text);

    /// <summary>A binding from the recorder's key and modifiers, with the chord written the way the config writes it.</summary>
    public static HotkeyBinding Chord(HotkeyAction action, uint virtualKey, uint modifiers)
    {
        var chord = new Platform.HotkeyChord(modifiers | Platform.Hotkeys.NoRepeat, virtualKey);
        return new HotkeyBinding(action, (int)virtualKey, (int)chord.Modifiers, Platform.Hotkeys.Format(chord));
    }

    /// <summary>
    /// Whether a key press is a shortcut at all: a letter, a digit or an F-key, with Control, Alt or Win held. Shift may be
    /// held as well, but shift alone is not a shortcut. The test is the parser's own, so the recorder can only ever record
    /// something config.json can hold.
    /// </summary>
    public static bool Recordable(uint virtualKey, uint modifiers, out Platform.HotkeyChord chord)
    {
        chord = default;
        if ((modifiers & (Platform.Hotkeys.Control | Platform.Hotkeys.Alt | Platform.Hotkeys.Win)) == 0) return false;
        return Platform.Hotkeys.TryParse(Platform.Hotkeys.Format(new Platform.HotkeyChord(modifiers, virtualKey)), out chord);
    }

    /// <summary>The one config field a shortcut is written to.</summary>
    public static ConfigPatchDto Patch(HotkeyAction action, string display) => action switch
    {
        HotkeyAction.Capture => new ConfigPatchDto(HotkeyCapture: display),
        HotkeyAction.QuickNote => new ConfigPatchDto(HotkeyQuickNote: display),
        HotkeyAction.Discreet => new ConfigPatchDto(HotkeyDiscreet: display),
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };
}
