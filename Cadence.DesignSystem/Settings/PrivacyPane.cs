using Cadence.Contracts;

namespace Cadence.DesignSystem.Settings;

/// <summary>
/// The Privacy pane (the Mac's <c>SettingsRows.privacy</c>): what is private by design, what presence records, and whether
/// the log is encrypted at rest. The network facts live on About, where the Mac keeps them, so this pane does not repeat
/// them.
///
/// The Mac's "hide titles on the lock screen" switch is a preference the Mac can honour because it can tell when the screen
/// is locked. This build cannot tell yet, so the pane says what the setting is rather than offering a switch that would change
/// nothing. When titles are off altogether there is nothing to hide, and the pane says that in the Mac's own words.
/// </summary>
public static class PrivacyPane
{
    public static IReadOnlyList<SettingsRow> Rows(StoreFactsDto? store, bool? notificationTitles = null)
    {
        var encrypted = store is null
            ? "-"
            : store.EncryptedAtRest
                ? "Yes"
                : "No";

        return
        [
            new SettingsValueRow(
                "privateNotes",
                "Private notes",
                "Private notes only ever appear in a proof as a digest.",
                "Always private"),
            new SettingsValueRow(
                "presence",
                "Presence",
                null,
                "Timestamps only, never apps or window titles"),
            new SettingsValueRow("atRest", "Encrypted at rest", AtRestDetail(store), encrypted),
            new SettingsHintRow(LockScreenSentence(notificationTitles)),
        ];
    }

    /// <summary>
    /// What "encrypted at rest" means here. The core answers it: the ledger is a SQLite file with owner-only access, and it
    /// is not encrypted. Saying so is the point of the row.
    /// </summary>
    private static string? AtRestDetail(StoreFactsDto? store) => store switch
    {
        null => "The core did not say whether the log is encrypted.",
        { EncryptedAtRest: true } => "The log is encrypted on this disk.",
        _ => "The log is a SQLite file with owner-only access, and it is not encrypted.",
    };

    /// <summary>
    /// The lock-screen sentence: the Mac's own line when titles are off, and the honest reason when they are on and this build
    /// cannot hide them.
    /// </summary>
    public static string LockScreenSentence(bool? notificationTitles) => notificationTitles switch
    {
        false => "Notifications show counts only, so there is nothing to hide.",
        true => "Hiding titles while the screen is locked needs the app to know when it is locked. This build cannot tell yet, "
            + "so the setting is not offered.",
        _ => "The core did not say whether reminders name tasks, so this pane will not guess.",
    };
}
