using System.Runtime.InteropServices;

namespace Cadence.Platform;

/// <summary>A shortcut as Windows wants it: modifier flags and a virtual key code.</summary>
public readonly record struct HotkeyChord(uint Modifiers, uint VirtualKey)
{
    public bool IsValid => VirtualKey != 0;
}

/// <summary>
/// The three global shortcuts. Parsing is separate from registering so a clash can be found before anything is grabbed,
/// and so the same parser feeds the recorder in Settings. Windows needs no accessibility permission for RegisterHotKey,
/// which is why the Mac's three shortcuts map onto it directly.
/// </summary>
public static class Hotkeys
{
    public const uint Alt = 0x0001;
    public const uint Control = 0x0002;
    public const uint Shift = 0x0004;
    public const uint Win = 0x0008;
    public const uint NoRepeat = 0x4000;

    /// <summary>Parses "Ctrl+Alt+L". Accepts Control, Ctrl, Alt, Option, Shift, Win and Cmd, in any order, with a letter, digit or F-key at the end.</summary>
    public static bool TryParse(string? text, out HotkeyChord chord)
    {
        chord = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return false;
        uint modifiers = 0;
        for (var index = 0; index < parts.Length - 1; index++)
        {
            switch (parts[index].ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    modifiers |= Control;
                    break;
                case "alt":
                case "option":
                case "opt":
                    modifiers |= Alt;
                    break;
                case "shift":
                    modifiers |= Shift;
                    break;
                case "win":
                case "cmd":
                case "super":
                    modifiers |= Win;
                    break;
                default:
                    return false;
            }
        }
        var key = parts[^1];
        uint virtualKey;
        if (key.Length == 1 && char.IsLetter(key[0]))
            virtualKey = char.ToUpperInvariant(key[0]);
        else if (key.Length == 1 && char.IsDigit(key[0]))
            virtualKey = key[0];
        else if (key.Length is 2 or 3 && (key[0] is 'F' or 'f') && int.TryParse(key[1..], out var function) && function is >= 1 and <= 24)
            virtualKey = (uint)(0x70 + function - 1);
        else
            return false;
        chord = new HotkeyChord(modifiers | NoRepeat, virtualKey);
        return true;
    }

    /// <summary>Writes a chord back the way a person would, so the recorder and the config agree.</summary>
    public static string Format(HotkeyChord chord)
    {
        var parts = new List<string>(4);
        if ((chord.Modifiers & Control) != 0) parts.Add("Ctrl");
        if ((chord.Modifiers & Alt) != 0) parts.Add("Alt");
        if ((chord.Modifiers & Shift) != 0) parts.Add("Shift");
        if ((chord.Modifiers & Win) != 0) parts.Add("Win");
        parts.Add(KeyName(chord.VirtualKey));
        return string.Join("+", parts);
    }

    private static string KeyName(uint virtualKey) => virtualKey switch
    {
        >= 0x70 and <= 0x87 => "F" + (virtualKey - 0x70 + 1),
        >= '0' and <= '9' => ((char)virtualKey).ToString(),
        _ => ((char)virtualKey).ToString(),
    };

    /// <summary>True when the chord is already taken by another app, so the recorder can warn before saving it.</summary>
    public static bool IsTakenByAnotherApp(HotkeyChord chord, Func<uint, uint, uint, bool>? register = null)
    {
        if (!chord.IsValid) return false;
        register ??= DefaultRegister;
        const int probeId = 0x0CADE;
        var ok = register(probeId, chord.Modifiers, chord.VirtualKey);
        if (ok) Unregister(probeId);
        return !ok;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr window, int id);

    private static bool DefaultRegister(uint id, uint modifiers, uint virtualKey)
    {
        if (!OperatingSystem.IsWindows()) return false;
        return RegisterHotKey(IntPtr.Zero, (int)id, modifiers, virtualKey);
    }

    private static void Unregister(uint id)
    {
        if (!OperatingSystem.IsWindows()) return;
        UnregisterHotKey(IntPtr.Zero, (int)id);
    }
}
