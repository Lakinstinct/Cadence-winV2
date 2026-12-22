using Cadence.Contracts;
using Cadence.DesignSystem.Settings;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The Capture pane (the Mac's <c>SettingsRows.capture</c>): three shortcuts, then two rows that are stated rather than
/// offered, then the recorder's sentence.
/// </summary>
public sealed class CapturePaneTests
{
    private static IReadOnlyList<SettingsRow> Pane() =>
        CapturePane.Rows(
        [
            new SettingsHotkeyRow(new HotkeyBinding(HotkeyAction.Capture, 0x4C, 0x0002, "Ctrl+Alt+L"), "Capture hotkey"),
            new SettingsHotkeyRow(new HotkeyBinding(HotkeyAction.QuickNote, 0x4E, 0x0002, "Ctrl+Alt+N"), "Quick note"),
            new SettingsHotkeyRow(new HotkeyBinding(HotkeyAction.Discreet, 0x44, 0x0002, "Ctrl+Alt+D"), "Discreet mode"),
        ]);

    [Fact]
    public void TheRowsAreTheShortcutsThenTheTwoStatedRows()
    {
        var rows = Pane();

        Assert.Equal(3, rows.Count(row => row is SettingsHotkeyRow));
        Assert.IsType<SettingsToggleRow>(rows[3]);
        Assert.IsType<SettingsValueRow>(rows[4]);
        Assert.IsType<SettingsHintRow>(rows[5]);
    }

    [Fact]
    public void TheAfterWrapUpSwitchIsOnAndCannotBeTurnedOff()
    {
        // Stated, not offered: a proof that did not mark late entries would be hiding something, so there is nothing to switch.
        var row = Assert.IsType<SettingsToggleRow>(Pane()[3]);
        Assert.Equal("afterWrapUp", row.Key);
        Assert.True(row.IsOn);
        Assert.False(row.Enabled);
        Assert.Equal("Always on, so your proof stays honest.", row.Detail);
    }

    [Fact]
    public void TheDefaultKindIsTheCoresOwnDefaultNotAChoice()
    {
        var row = Assert.IsType<SettingsValueRow>(Pane()[4]);
        Assert.Equal("defaultKind", row.Key);
        Assert.Equal("Note", row.Value);
        Assert.Equal("When a line names no kind of work.", row.Detail);
    }
}
