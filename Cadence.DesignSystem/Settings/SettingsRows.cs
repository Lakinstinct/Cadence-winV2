using Cadence.Contracts;
using Cadence.DesignSystem.Type;

namespace Cadence.DesignSystem.Settings;

/// <summary>
/// One row of a Settings pane (the Mac's <c>SettingsRow</c>). A row is what it draws as well as what it says, so the pane is
/// a list of these rather than a list of label and value pairs - which is what it takes for a row to be editable.
/// </summary>
public abstract record SettingsRow(string Id);

/// <summary>A switch, with the detail under it and whether it is available at all.</summary>
public sealed record SettingsToggleRow(string Key, string Title, string? Detail, bool IsOn, bool Enabled)
    : SettingsRow($"toggle.{Key}");

/// <summary>A fact the core answered. Monospaced when it is a path, a key or a time.</summary>
public sealed record SettingsValueRow(string Key, string Title, string? Detail, string Value, bool Mono = false)
    : SettingsRow($"value.{Key}");

/// <summary>The sound level, which is its own control rather than a row of words.</summary>
public sealed record SettingsSoundRow(string Level) : SettingsRow("sound");

/// <summary>
/// The sound level, as three choices rather than a sentence: off, subtle or full. It is a row of its own so the pane can offer
/// the choice where the Mac does, and so a test can see the level the config holds rather than a word about it.
/// </summary>
public sealed record SettingsLevelRow(SoundLevel Selected) : SettingsRow("soundLevel");

/// <summary>
/// Wrap-up reminder times as chips: the presets first, then any other time the config holds, and the Add time control.
/// <paramref name="Selected"/> is what the config has; <paramref name="Shown"/> is every chip the pane draws.
/// </summary>
public sealed record SettingsWrapTimesRow(IReadOnlyList<string> Selected, IReadOnlyList<string> Shown) : SettingsRow("wrapTimes");

/// <summary>A recorded shortcut, and the words the recorder shows for it.</summary>
public sealed record SettingsHotkeyRow(HotkeyBinding Binding, string Title) : SettingsRow($"hotkey.{Binding.Action}");

/// <summary>A finding in a coloured strip: good, or a problem in warn.</summary>
public sealed record SettingsStatusRow(string Key, string Text, bool Good) : SettingsRow($"status.{Key}");

/// <summary>A sentence with no control: what a pane needs to say about itself.</summary>
public sealed record SettingsHintRow(string Text) : SettingsRow($"hint.{Text}");

/// <summary>
/// A source (the Mac's <c>SourceRow</c>): its title, the exact command it would run, what it reads, where it stands, and the
/// one action it offers. The state and the action are the core's answer rather than a second reading of the rule here.
/// </summary>
public sealed record SettingsSourceRowData(
    string Name,
    string Title,
    string Command,
    string Reads,
    IReadOnlyList<string> EnvKeys,
    string State,
    CollectorState Level,
    SourceAction Action)
    : SettingsRow($"source.{Name}");

/// <summary>The buttons a pane offers, in the order it offers them.</summary>
public sealed record SettingsButtonRow(IReadOnlyList<string> Buttons) : SettingsRow("buttons");

/// <summary>About's version line, above the facts.</summary>
public sealed record SettingsAboutHeaderRow(string Version) : SettingsRow("about");

/// <summary>
/// The chips the Reminders pane draws: the presets in their own order, then any time the config holds that is not one of
/// them, in the config's order. A preset is never drawn twice and a configured time never disappears from the pane.
/// </summary>
public static class SettingsChips
{
    public static IReadOnlyList<string> Shown(IReadOnlyList<string> presets, IReadOnlyList<string> configured)
    {
        ArgumentNullException.ThrowIfNull(presets);
        ArgumentNullException.ThrowIfNull(configured);

        var shown = new List<string>(presets);
        foreach (var time in configured)
        {
            if (!shown.Contains(time)) shown.Add(time);
        }

        return shown;
    }
}
