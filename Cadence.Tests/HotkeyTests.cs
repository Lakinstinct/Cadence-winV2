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
}
