using System.Globalization;
using Cadence.Contracts;

namespace Cadence.DesignSystem.Settings;

/// <summary>
/// The Tickets pane (the Mac's <c>SettingsRows.tickets</c>): the rule the classifier reads, in the order and the words the Mac
/// uses. The Mac's pane is read-only too - its rows are values, not fields - so this build draws the same three rows and no
/// editing control.
///
/// The Mac also draws a "checked example" line under them, which needs the classifier to try a ticket key against the rules.
/// That lives in the core and is not exposed to the shell yet, so the line is not drawn rather than guessed at, and the row for
/// it says so.
/// </summary>
public static class TicketPane
{
    public const string PatternTitle = "Assigned pattern";

    public const string PatternDetail = "A ticket key in a PR title counts as assigned.";

    public const string SelfInitiatedTitle = "Self-started rule";

    public const string SelfInitiatedDetail = "A ticket number that matches this counts as self-started.";

    public const string WindowTitle = "Where to look";

    /// <summary>The rows, from the rules the core sent. Null rules mean the core did not answer, and the pane says that.</summary>
    public static IReadOnlyList<SettingsRow> Rows(TicketRulesDto? rules)
    {
        if (rules is null)
        {
            return [new SettingsHintRow("The core did not answer with the ticket rules, so there is nothing to show here.")];
        }

        return
        [
            new SettingsValueRow("pattern", PatternTitle, PatternDetail, rules.Pattern, Mono: true),
            new SettingsValueRow("selfInitiated", SelfInitiatedTitle, SelfInitiatedDetail, rules.SelfInitiated, Mono: true),
            new SettingsValueRow(
                "titleWindow",
                WindowTitle,
                null,
                $"The first {rules.TitleWindow.ToString(CultureInfo.InvariantCulture)} characters of a PR title"),
        ];
    }
}
