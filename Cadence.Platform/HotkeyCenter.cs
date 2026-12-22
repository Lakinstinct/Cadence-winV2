namespace Cadence.Platform;

/// <summary>The three things a global shortcut can do (the Mac's <c>GlobalHotkey.Action</c>).</summary>
public enum GlobalHotkeyAction
{
    Capture,
    QuickNote,
    Discreet,
}

/// <summary>One registered shortcut: what it does, and the chord that does it.</summary>
public readonly record struct GlobalHotkey(GlobalHotkeyAction Action, HotkeyChord Chord);

/// <summary>
/// A shortcut the system refused, most often because another application already holds it. The status is what
/// <c>RegisterHotKey</c> returned, so a person can be told the system said no rather than that the app did.
/// </summary>
public sealed record GlobalHotkeyClash(GlobalHotkey Binding, int Status)
{
    /// <summary>What Settings shows beside the shortcut.</summary>
    public string Message =>
        $"{Hotkeys.Format(Binding.Chord)} is already used by another app. Pick another shortcut, or use the tray icon.";
}

/// <summary>Registers one shortcut with the system. Returns true when it took, and the status it gave when it did not.</summary>
public delegate (bool Ok, int Status) HotkeyRegistrar(int id, HotkeyChord chord);

/// <summary>
/// The three shortcuts as <c>windows.json</c> holds them, turned into what the system registers. Text that is not a chord is
/// left out rather than guessed at: a shortcut the parser refuses is not a shortcut, and registering something else in its
/// place would be a different shortcut from the one a person wrote.
/// </summary>
public static class HotkeySettingsMap
{
    public static IReadOnlyList<GlobalHotkey> From(HotkeySettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return
        [
            .. Binding(GlobalHotkeyAction.Capture, settings.Capture),
            .. Binding(GlobalHotkeyAction.QuickNote, settings.QuickNote),
            .. Binding(GlobalHotkeyAction.Discreet, settings.Discreet),
        ];
    }

    private static IEnumerable<GlobalHotkey> Binding(GlobalHotkeyAction action, string? text) =>
        Hotkeys.TryParse(text, out var chord) ? [new GlobalHotkey(action, chord)] : [];
}

/// <summary>
/// The three global shortcuts, held together so Settings can replace them (the Mac's <c>HotkeyCenter</c>).
///
/// Each shortcut registers on its own, so one that another app holds leaves the other two working and is reported rather
/// than taking the whole set down with it. The registrar is injected: the app passes the real <c>RegisterHotKey</c>, and a
/// test passes a fake that can refuse a particular chord, which is the only way this logic can be proven without a desktop.
/// </summary>
public sealed class HotkeyCenter
{
    private readonly HotkeyRegistrar _register;
    private readonly Action<int> _unregister;
    private readonly Dictionary<int, GlobalHotkeyAction> _held = [];

    public HotkeyCenter(HotkeyRegistrar register, Action<int>? unregister = null)
    {
        _register = register ?? throw new ArgumentNullException(nameof(register));
        _unregister = unregister ?? (_ => { });
    }

    /// <summary>The shortcuts as last applied, or null before the first apply.</summary>
    public IReadOnlyList<GlobalHotkey>? Bindings { get; private set; }

    /// <summary>The shortcuts the system refused, in the order they were applied.</summary>
    public IReadOnlyList<GlobalHotkeyClash> Clashes { get; private set; } = [];

    /// <summary>The id a shortcut registers under: its action's place in the list plus one, so zero is never a live id.</summary>
    public static int Id(GlobalHotkeyAction action) => (int)action + 1;

    /// <summary>
    /// Replaces every shortcut. Everything held is released first, so a chord that moves from one action to another is
    /// released before it is taken again rather than being refused as a clash with itself.
    /// </summary>
    public IReadOnlyList<GlobalHotkeyClash> Apply(IReadOnlyList<GlobalHotkey> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        foreach (var id in _held.Keys.Order()) _unregister(id);
        _held.Clear();

        var clashes = new List<GlobalHotkeyClash>();
        foreach (var binding in bindings)
        {
            var id = Id(binding.Action);

            // A chord the parser would refuse is not a shortcut, so it is never handed to the system.
            if (!binding.Chord.IsValid) continue;

            var (ok, status) = _register(id, binding.Chord);
            if (ok) _held[id] = binding.Action;
            else clashes.Add(new GlobalHotkeyClash(binding, status));
        }

        Bindings = bindings;
        Clashes = clashes;
        return clashes;
    }

    /// <summary>The action a press belongs to, by the id the system reported.</summary>
    public GlobalHotkeyAction? Action(int id) => _held.TryGetValue(id, out var action) ? action : null;

    /// <summary>Releases everything. Called when the app closes, so no shortcut outlives the process that wanted it.</summary>
    public void Release()
    {
        foreach (var id in _held.Keys.Order()) _unregister(id);
        _held.Clear();
    }
}
