using Cadence.Platform;
using Xunit;

namespace Cadence.Tests;

/// <summary>
/// The three global shortcuts. The point of these is that one shortcut another app holds does not take the other two down,
/// and that a chord can move from one action to another without being refused as a clash with itself.
/// </summary>
public sealed class HotkeyCenterTests
{
    private sealed class System
    {
        public List<(int Id, HotkeyChord Chord)> Registered { get; } = [];
        public List<int> Released { get; } = [];
        public HashSet<string> Held { get; } = [];

        /// <summary>A chord another app already holds, so the system refuses it.</summary>
        public string? TakenByAnotherApp { get; set; }

        public (bool Ok, int Status) Register(int id, HotkeyChord chord)
        {
            var text = Hotkeys.Format(chord);
            if (text == TakenByAnotherApp) return (false, 1409);
            if (!Held.Add(text)) return (false, 1409);
            Registered.Add((id, chord));
            return (true, 0);
        }

        public void Unregister(int id)
        {
            Released.Add(id);
            Held.Clear();
        }
    }

    private static GlobalHotkey Binding(GlobalHotkeyAction action, string chord)
    {
        Assert.True(Hotkeys.TryParse(chord, out var parsed));
        return new GlobalHotkey(action, parsed);
    }

    private static readonly GlobalHotkey[] Standard =
    [
        Binding(GlobalHotkeyAction.Capture, "Ctrl+Alt+L"),
        Binding(GlobalHotkeyAction.QuickNote, "Ctrl+Alt+N"),
        Binding(GlobalHotkeyAction.Discreet, "Ctrl+Alt+D"),
    ];

    [Fact]
    public void AllThreeRegisterAndEachPressFindsItsAction()
    {
        var system = new System();
        var center = new HotkeyCenter(system.Register, system.Unregister);

        var clashes = center.Apply(Standard);

        Assert.Empty(clashes);
        Assert.Equal(3, system.Registered.Count);
        Assert.Equal(GlobalHotkeyAction.Capture, center.Action(HotkeyCenter.Id(GlobalHotkeyAction.Capture)));
        Assert.Equal(GlobalHotkeyAction.QuickNote, center.Action(HotkeyCenter.Id(GlobalHotkeyAction.QuickNote)));
        Assert.Equal(GlobalHotkeyAction.Discreet, center.Action(HotkeyCenter.Id(GlobalHotkeyAction.Discreet)));
        Assert.Null(center.Action(99));
    }

    [Fact]
    public void OneChordAnotherAppHoldsLeavesTheOtherTwoWorking()
    {
        var system = new System { TakenByAnotherApp = "Ctrl+Alt+N" };
        var center = new HotkeyCenter(system.Register, system.Unregister);

        var clashes = center.Apply(Standard);

        var clash = Assert.Single(clashes);
        Assert.Equal(GlobalHotkeyAction.QuickNote, clash.Binding.Action);
        Assert.Contains("already used by another app", clash.Message);
        Assert.Equal(2, system.Registered.Count);
        Assert.Null(center.Action(HotkeyCenter.Id(GlobalHotkeyAction.QuickNote)));
        Assert.Equal(GlobalHotkeyAction.Capture, center.Action(HotkeyCenter.Id(GlobalHotkeyAction.Capture)));
    }

    [Fact]
    public void AChordThatMovesToAnotherActionIsReleasedBeforeItIsTakenAgain()
    {
        var system = new System();
        var center = new HotkeyCenter(system.Register, system.Unregister);
        center.Apply(Standard);

        // The person gives quick note the chord capture had. It is not a clash with itself.
        var moved = new[]
        {
            Binding(GlobalHotkeyAction.Capture, "Ctrl+Alt+K"),
            Binding(GlobalHotkeyAction.QuickNote, "Ctrl+Alt+L"),
            Binding(GlobalHotkeyAction.Discreet, "Ctrl+Alt+D"),
        };

        var clashes = center.Apply(moved);

        Assert.Empty(clashes);
        Assert.Equal(3, system.Released.Count);
        Assert.Equal(GlobalHotkeyAction.QuickNote, center.Action(HotkeyCenter.Id(GlobalHotkeyAction.QuickNote)));
    }

    [Fact]
    public void AChordTheParserRefusesIsNeverHandedToTheSystem()
    {
        var system = new System();
        var center = new HotkeyCenter(system.Register, system.Unregister);

        var clashes = center.Apply([new GlobalHotkey(GlobalHotkeyAction.Capture, default)]);

        Assert.Empty(clashes);
        Assert.Empty(system.Registered);
        Assert.Null(center.Action(HotkeyCenter.Id(GlobalHotkeyAction.Capture)));
    }

    [Fact]
    public void TheSettingsFileTurnsIntoTheThreeShortcuts()
    {
        var bindings = HotkeySettingsMap.From(new HotkeySettings("Ctrl+Alt+L", "Ctrl+Alt+N", "Ctrl+Alt+D"));

        Assert.Equal(3, bindings.Count);
        Assert.Equal(GlobalHotkeyAction.Capture, bindings[0].Action);
        Assert.Equal("Ctrl+Alt+L", Hotkeys.Format(bindings[0].Chord));
        Assert.Equal(GlobalHotkeyAction.Discreet, bindings[2].Action);
    }

    [Fact]
    public void AShortcutTheParserRefusesIsLeftOutRatherThanGuessedAt()
    {
        var bindings = HotkeySettingsMap.From(new HotkeySettings("Ctrl+Alt+L", "not a chord", ""));

        var only = Assert.Single(bindings);
        Assert.Equal(GlobalHotkeyAction.Capture, only.Action);
    }

    [Fact]
    public void ReleasingLetsEveryShortcutGo()
    {
        var system = new System();
        var center = new HotkeyCenter(system.Register, system.Unregister);
        center.Apply(Standard);

        center.Release();

        Assert.Equal(3, system.Released.Count);
        Assert.Null(center.Action(HotkeyCenter.Id(GlobalHotkeyAction.Capture)));
    }
}
