using Cadence.Platform;
using Xunit;

namespace Cadence.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Alt+L", Hotkeys.Control | Hotkeys.Alt, 'L')]
    [InlineData("ctrl+alt+n", Hotkeys.Control | Hotkeys.Alt, 'N')]
    [InlineData("Ctrl+Shift+D", Hotkeys.Control | Hotkeys.Shift, 'D')]
    [InlineData("Win+Alt+7", Hotkeys.Win | Hotkeys.Alt, '7')]
    public void AChordParsesIntoModifiersAndAKey(string text, uint modifiers, char key)
    {
        Assert.True(Hotkeys.TryParse(text, out var chord));
        Assert.Equal(modifiers | Hotkeys.NoRepeat, chord.Modifiers);
        Assert.Equal((uint)key, chord.VirtualKey);
    }

    [Fact]
    public void AFunctionKeyParses()
    {
        Assert.True(Hotkeys.TryParse("Ctrl+F5", out var chord));
        Assert.Equal(0x70u + 4, chord.VirtualKey);
        Assert.Equal("Ctrl+F5", Hotkeys.Format(chord));
    }

    [Theory]
    [InlineData("")]
    [InlineData("L")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Alt+")]
    [InlineData("Hyper+L")]
    [InlineData("Ctrl+Alt+Enter")]
    public void SomethingThatIsNotAChordIsRefused(string text)
    {
        Assert.False(Hotkeys.TryParse(text, out _));
    }

    [Fact]
    public void FormattingRoundTrips()
    {
        Assert.True(Hotkeys.TryParse("Ctrl+Alt+D", out var chord));
        Assert.True(Hotkeys.TryParse(Hotkeys.Format(chord), out var again));
        Assert.Equal(chord, again);
    }

    [Fact]
    public void TheThreeDefaultsAreTheMacsThreeShortcuts()
    {
        var defaults = HotkeySettings.Default;
        Assert.Equal("Ctrl+Alt+L", defaults.Capture);
        Assert.Equal("Ctrl+Alt+N", defaults.QuickNote);
        Assert.Equal("Ctrl+Alt+D", defaults.Discreet);
        Assert.All(new[] { defaults.Capture, defaults.QuickNote, defaults.Discreet }, text => Assert.True(Hotkeys.TryParse(text, out _)));
    }

    [Theory]
    [InlineData(0x4Cu, Hotkeys.Control | Hotkeys.Alt, "Ctrl+Alt+L")]
    [InlineData(0x4Eu, Hotkeys.Control | Hotkeys.Alt | Hotkeys.Shift, "Ctrl+Alt+Shift+N")]
    [InlineData(0x37u, Hotkeys.Win | Hotkeys.Alt, "Win+Alt+7")]
    [InlineData(0x7Bu, Hotkeys.Control, "Ctrl+F12")]
    public void ARecordedChordAndTheConfigTextAreTheSameShortcut(uint virtualKey, uint modifiers, string text)
    {
        // The recorder builds a chord from the key and the modifiers held; the pane reads the config's own text back through
        // the parser. The two have to agree on the key code and the modifiers, or a shortcut could be recorded twice and
        // never be seen to clash, which is the one thing the refusal exists to prevent.
        var recorded = new HotkeyChord(modifiers | Hotkeys.NoRepeat, virtualKey);
        Assert.True(Hotkeys.TryParse(text, out var fromText));
        Assert.Equal(fromText.Modifiers, recorded.Modifiers);
        Assert.Equal(fromText.VirtualKey, recorded.VirtualKey);
        // Written back, the two are the same words. The text in the theory is not always in the formatter's own order
        // ("Win+Alt+7" is written "Alt+Win+7"), which is why this compares the two formats rather than the text.
        Assert.Equal(Hotkeys.Format(fromText), Hotkeys.Format(recorded));
    }
}
