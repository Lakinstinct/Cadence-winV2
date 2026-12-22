using Cadence.Contracts;

namespace Cadence.DesignSystem.Settings;

/// <summary>
/// The Privacy pane (the Mac's <c>SettingsRows.privacy</c>): what is private by design, what presence records, and whether
/// the log is encrypted at rest. The network facts live on About, where the Mac keeps them, so this pane does not repeat
/// them.
///
/// The Mac's "hide titles on the lock screen" switch is not drawn: this build shows no notifications yet, so the setting
/// would change nothing. The pane says what the setting is instead of offering it.
/// </summary>
public static class PrivacyPane
{
    public static IReadOnlyList<SettingsRow> Rows(StoreFactsDto? store)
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
            new SettingsHintRow(
                "Hiding titles on the lock screen is a Mac setting. This build shows no notifications yet, so the setting is "
                    + "not offered."),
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
}
