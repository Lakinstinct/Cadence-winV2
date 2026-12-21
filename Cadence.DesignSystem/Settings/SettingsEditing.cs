using System.Globalization;

namespace Cadence.DesignSystem.Settings;

/// <summary>
/// The wrap-up reminder times a person picks (the Mac's <c>SettingsModel.toggleWrap</c> and <c>addWrap</c>). A time is a
/// chip: picking it adds it, picking it again takes it away, and the order is the order they were added, because the config
/// file keeps them that way and the pane shows the file.
/// </summary>
public static class WrapTimes
{
    /// <summary>"HH:MM", the only shape a time is kept in.</summary>
    public static string Format(int hour, int minute) => $"{hour:D2}:{minute:D2}";

    /// <summary>True when the time is a real one, so a picker can never produce "24:00" or "17:60".</summary>
    public static bool IsValid(string at) =>
        TimeOnly.TryParseExact(at, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    /// <summary>Adds or removes one wrap-up time, "HH:MM".</summary>
    public static IReadOnlyList<string> Toggle(IReadOnlyList<string> times, string at)
    {
        ArgumentNullException.ThrowIfNull(times);
        var kept = times.Where(time => time != at).ToList();

        // Removing a time that was there takes it out; anything else appends it.
        return kept.Count != times.Count ? kept : [.. times, at];
    }

    /// <summary>From the "Add time" picker. A time already in the list is left alone rather than added twice.</summary>
    public static IReadOnlyList<string> Add(IReadOnlyList<string> times, int hour, int minute)
    {
        ArgumentNullException.ThrowIfNull(times);
        var at = Format(hour, minute);
        return times.Contains(at) ? times : [.. times, at];
    }
}

/// <summary>The three things a shortcut can do.</summary>
public enum HotkeyAction
{
    Capture,
    QuickNote,
    Discreet,
}

/// <summary>One recorded shortcut: the key, the modifiers, and the words the pane shows.</summary>
public readonly record struct HotkeyBinding(HotkeyAction Action, int KeyCode, int Modifiers, string Display);

/// <summary>What setting a shortcut did: whether it was kept, and why not when it was not.</summary>
public sealed record HotkeyResult(bool Accepted, IReadOnlyList<HotkeyBinding> Bindings, string? Clash);

/// <summary>
/// The shortcut recorder's rule (the Mac's <c>SettingsModel.setHotkey</c>): a binding that another action already uses is
/// refused, and the refusal names the action that has it. Refusing rather than keeping both is the point - two actions on one
/// key is a shortcut that does the wrong thing at random.
/// </summary>
public static class Hotkeys
{
    public static string Name(HotkeyAction action) => action switch
    {
        HotkeyAction.Capture => "Capture",
        HotkeyAction.QuickNote => "Quick note",
        HotkeyAction.Discreet => "Discreet mode",
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    public static HotkeyResult Set(IReadOnlyList<HotkeyBinding> bindings, HotkeyBinding binding)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        var taken = bindings.FirstOrDefault(existing =>
            existing.Action != binding.Action
            && existing.KeyCode == binding.KeyCode
            && existing.Modifiers == binding.Modifiers);

        // The default of a struct has KeyCode 0 and no modifiers, so a binding with neither would look like a clash with a
        // binding that is not there. Asking whether anything actually matched keeps the refusal honest.
        var clash = bindings.Any(existing =>
            existing.Action != binding.Action
            && existing.KeyCode == binding.KeyCode
            && existing.Modifiers == binding.Modifiers);

        if (clash)
        {
            return new HotkeyResult(false, bindings, $"{binding.Display} is already used by {Name(taken.Action)}.");
        }

        var updated = bindings.Where(existing => existing.Action != binding.Action).ToList();
        updated.Add(binding);
        return new HotkeyResult(true, updated, null);
    }
}
