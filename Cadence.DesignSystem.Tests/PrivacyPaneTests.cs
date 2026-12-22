using Cadence.Contracts;
using Cadence.DesignSystem.Settings;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The Privacy pane: what is private by design, what presence records, and whether the log is encrypted at rest - said in
/// the core's own terms, with the network facts left to About.
/// </summary>
public sealed class PrivacyPaneTests
{
    private static StoreFactsDto Store(bool encrypted) => new("/home/me/Cadence", 4096, [], encrypted);

    [Fact]
    public void ThePaneIsNotesThenPresenceThenEncryption()
    {
        var rows = PrivacyPane.Rows(Store(encrypted: false));

        Assert.Equal(
            new SettingsValueRow("privateNotes", "Private notes", "Private notes only ever appear in a proof as a digest.", "Always private"),
            rows[0]);
        Assert.Equal("Timestamps only, never apps or window titles", Assert.IsType<SettingsValueRow>(rows[1]).Value);
        Assert.Equal("No", Assert.IsType<SettingsValueRow>(rows[2]).Value);
    }

    [Fact]
    public void AnUnencryptedLogSaysWhatItIsRatherThanJustNo()
    {
        var row = Assert.IsType<SettingsValueRow>(PrivacyPane.Rows(Store(encrypted: false))[2]);
        Assert.Equal("The log is a SQLite file with owner-only access, and it is not encrypted.", row.Detail);
    }

    [Fact]
    public void AStoreTheCoreCouldNotReadSaysSoRatherThanClaimingAnything()
    {
        var rows = PrivacyPane.Rows(null);
        var row = Assert.IsType<SettingsValueRow>(rows[2]);
        Assert.Equal("-", row.Value);
        Assert.Equal("The core did not say whether the log is encrypted.", row.Detail);
    }

    [Fact]
    public void TheNetworkFactsAreNotRepeatedHere()
    {
        var rows = PrivacyPane.Rows(Store(encrypted: true));
        Assert.DoesNotContain(rows, row => row.Id.Contains("network", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TheLockScreenSwitchIsStatedRatherThanOfferedAndSaysWhy()
    {
        // This test asserted the opposite for an hour on 22 December: a switch was drawn here, then removed when the Mac's own
        // row turned out to be a preference backed by knowing when the screen is locked, which this build cannot do yet. A
        // switch that changed nothing would have been worse than a sentence.
        var titlesOn = PrivacyPane.Rows(Store(encrypted: true), notificationTitles: true);
        Assert.DoesNotContain(titlesOn, row => row is SettingsToggleRow);
        Assert.Contains(
            titlesOn,
            row => row is SettingsHintRow hint && hint.Text.StartsWith("Hiding titles while the screen is locked", StringComparison.Ordinal));

        // With titles off there is nothing to hide, and the pane uses the Mac's own line for that case.
        var titlesOff = PrivacyPane.Rows(Store(encrypted: true), notificationTitles: false);
        Assert.Contains(
            titlesOff,
            row => row is SettingsHintRow hint && hint.Text == "Notifications show counts only, so there is nothing to hide.");
    }

    [Fact]
    public void APaneThatWasNotToldWhetherRemindersNameTasksSaysSo()
    {
        Assert.Equal(
            "The core did not say whether reminders name tasks, so this pane will not guess.",
            PrivacyPane.LockScreenSentence(null));
    }
}
