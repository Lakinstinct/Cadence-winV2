using System.Text.Json;
using System.Text.Json.Nodes;
using Cadence.Contracts;

namespace Cadence.Platform;

/// <summary>The three global shortcuts, as a person writes them.</summary>
public sealed record HotkeySettings(string Capture = "Ctrl+Alt+L", string QuickNote = "Ctrl+Alt+N", string Discreet = "Ctrl+Alt+D")
{
    public static HotkeySettings Default { get; } = new();
}

/// <summary>
/// The window's own size and place, remembered between launches (the Mac's <c>setFrameAutosaveName</c>). Position is kept
/// because a person who moves the window to their second screen means it: the next launch opens where they left it, and only
/// when nothing has been remembered does the window open at the first size and centred.
/// </summary>
public sealed record WindowFrameSize(int Width, int Height, int X, int Y)
{
    /// <summary>The Mac's first size, before anything is remembered: the full layout (WindowController.swift:20-26).</summary>
    public static WindowFrameSize Initial { get; } = new(1100, 760, 0, 0);

    /// <summary>The smallest the window goes: below this the compact layout has nothing left to give.</summary>
    public static WindowFrameSize Minimum { get; } = new(360, 480, 0, 0);

    /// <summary>A remembered size, clamped to the minimum: a file edited by hand must not make the window unusable.</summary>
    public WindowFrameSize AtLeastMinimum() => new(
        Math.Max(Width, Minimum.Width),
        Math.Max(Height, Minimum.Height),
        X,
        Y);
}

/// <summary>How the app keeps its no-network promise on this machine. Named so the About pane can say which is in use.</summary>
public enum IsolationMode
{
    /// <summary>Not decided yet: the Phase 9 prototype has not run.</summary>
    Unproven,
    /// <summary>The app runs inside an AppContainer without the internet capability.</summary>
    Container,
    /// <summary>A firewall rule blocks the app, with no network code in it or in the core.</summary>
    FirewallRule,
}

/// <summary>
/// The Mac's General preferences, as far as they mean anything on this side. Each one is honoured by the surface it names -
/// the panel reads ShowTempo before it draws Tempo, Today reads ShowStreak before it draws the streak - so a switch drawn
/// from this record changes what the app does rather than only what it remembers.
/// </summary>
public sealed record WindowsPreferences(
    bool ShowTempo = true,
    bool ShowStreak = true,
    bool AgentSound = false,
    bool Discreet = false);

/// <summary>
/// <c>windows.json</c>: the settings that belong to the Windows shell alone. They live in their own file because
/// <c>config.json</c> is the macOS app's, and its validator rejects a key it does not know. Nothing here is read by the
/// core, and nothing here changes what the ledger means.
/// </summary>
public sealed record WindowsSettings(
    HotkeySettings? Hotkeys = null,
    string FontFace = "auto",
    IsolationMode Isolation = IsolationMode.Unproven,
    string? LastVersion = null,
    WindowsPreferences? Preferences = null,
    bool SetupCompleted = false,
    IReadOnlyList<int>? MilestonesPlayed = null,
    WindowFrameSize? Window = null)
{
    public static HotkeySettings DefaultHotkeys { get; } = HotkeySettings.Default;

    /// <summary>
    /// The preferences in force. A file that could not be read, or had no block, leaves <see cref="Preferences"/> null, and
    /// this is what everything reads instead - so "no answer" and "the defaults" are the same thing rather than two states a
    /// caller has to remember to handle.
    /// </summary>
    public WindowsPreferences EffectivePreferences => Preferences ?? new WindowsPreferences();

    /// <summary>Reads the file, or the defaults when there is none. A damaged file never stops the app starting.</summary>
    public static WindowsSettings Load(DataFolders folders)
    {
        try
        {
            if (!File.Exists(folders.WindowsSettings)) return new WindowsSettings();
            var text = File.ReadAllText(folders.WindowsSettings);
            if (JsonNode.Parse(text) is not JsonObject root) return new WindowsSettings();
            var hotkeys = root["hotkeys"] as JsonObject;
            var isolation = root["isolation"]?.GetValue<string>() switch
            {
                "container" => IsolationMode.Container,
                "firewall" => IsolationMode.FirewallRule,
                _ => IsolationMode.Unproven,
            };
            return new WindowsSettings(
                hotkeys is null
                    ? HotkeySettings.Default
                    : new HotkeySettings(
                        hotkeys["capture"]?.GetValue<string>() ?? HotkeySettings.Default.Capture,
                        hotkeys["quickNote"]?.GetValue<string>() ?? HotkeySettings.Default.QuickNote,
                        hotkeys["discreet"]?.GetValue<string>() ?? HotkeySettings.Default.Discreet),
                root["fontFace"]?.GetValue<string>() ?? "auto",
                isolation,
                root["lastVersion"]?.GetValue<string>(),
                PreferencesFrom(root["preferences"] as JsonObject),
                root["setupCompleted"]?.GetValue<bool>() ?? false,
                Milestones(root["milestonesPlayed"] as JsonArray),
                WindowFrom(root["window"] as JsonObject));
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            return new WindowsSettings();
        }
    }

    public void Save(DataFolders folders, string? accountName = null)
    {
        var root = new JsonObject
        {
            ["hotkeys"] = new JsonObject
            {
                ["capture"] = (Hotkeys ?? DefaultHotkeys).Capture,
                ["quickNote"] = (Hotkeys ?? DefaultHotkeys).QuickNote,
                ["discreet"] = (Hotkeys ?? DefaultHotkeys).Discreet,
            },
            ["preferences"] = new JsonObject
            {
                ["showTempo"] = (Preferences ?? new WindowsPreferences()).ShowTempo,
                ["showStreak"] = (Preferences ?? new WindowsPreferences()).ShowStreak,
                ["agentSound"] = (Preferences ?? new WindowsPreferences()).AgentSound,
                ["discreet"] = (Preferences ?? new WindowsPreferences()).Discreet,
            },
            ["fontFace"] = FontFace,
            ["isolation"] = Isolation switch
            {
                IsolationMode.Container => "container",
                IsolationMode.FirewallRule => "firewall",
                _ => "unproven",
            },
        };
        if (LastVersion is { } version) root["lastVersion"] = version;
        // Written only when it is true: a file that never finished setup says nothing, and a missing key means not yet.
        if (SetupCompleted) root["setupCompleted"] = true;
        // Which streak milestones have already had their sound. Written only when some have, so a fresh file says nothing.
        if (Window is { } window)
        {
            root["window"] = new JsonObject
            {
                ["width"] = window.Width,
                ["height"] = window.Height,
                ["x"] = window.X,
                ["y"] = window.Y,
            };
        }
        if (MilestonesPlayed is { Count: > 0 } played)
        {
            var array = new JsonArray();
            foreach (var milestone in played.OrderBy(value => value)) array.Add(milestone);
            root["milestonesPlayed"] = array;
        }
        AtomicFile.WriteAllText(folders.WindowsSettings, root.ToJsonString(ConfigStore.Options), accountName);
    }

    /// <summary>
    /// The preferences block. A key that is missing or not a boolean takes the default rather than failing the file: a
    /// preference is a preference, and losing one must never stop the app starting.
    /// </summary>
    private static WindowsPreferences PreferencesFrom(JsonObject? block)
    {
        var defaults = new WindowsPreferences();
        if (block is null) return defaults;

        return new WindowsPreferences(
            Flag(block, "showTempo", defaults.ShowTempo),
            Flag(block, "showStreak", defaults.ShowStreak),
            Flag(block, "agentSound", defaults.AgentSound),
            Flag(block, "discreet", defaults.Discreet));
    }

    /// <summary>
    /// The remembered frame. A block with a missing or non-numeric field is dropped rather than half-read: a window at 0 by 0
    /// is worse than a window at the first size.
    /// </summary>
    private static WindowFrameSize? WindowFrom(JsonObject? block)
    {
        if (block is null) return null;
        if (Number(block, "width") is not { } width || Number(block, "height") is not { } height) return null;
        return new WindowFrameSize(width, height, Number(block, "x") ?? 0, Number(block, "y") ?? 0);
    }

    private static int? Number(JsonObject block, string key) =>
        block[key] is JsonValue value && value.TryGetValue<int>(out var number) ? number : null;

    /// <summary>The milestones already played, from the file. A value that is not a number is dropped rather than failing it.</summary>
    private static IReadOnlyList<int> Milestones(JsonArray? array)
    {
        if (array is null) return [];
        var played = new List<int>();
        foreach (var node in array)
        {
            try
            {
                if (node is not null && node.GetValue<int>() is var value) played.Add(value);
            }
            catch (Exception failure) when (failure is InvalidOperationException or FormatException)
            {
                // A milestone that cannot be read is one that may play once more; it is not a reason to lose the file.
            }
        }
        return played;
    }

    private static bool Flag(JsonObject block, string name, bool fallback)
    {
        try
        {
            return block[name]?.GetValue<bool>() ?? fallback;
        }
        catch (Exception failure) when (failure is InvalidOperationException or FormatException)
        {
            return fallback;
        }
    }
}
