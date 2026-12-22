using Cadence.Contracts;

namespace Cadence.DesignSystem.Settings;

/// <summary>
/// The About pane (the Mac's <c>SettingsRows.about</c>): the version, then the two network answers, whether the app is
/// isolated, and the fonts it ships. On this side the network facts are measured rather than declared - the core reports
/// what the app and its approved sources can reach - so a fact that could not be read shows a dash instead of "none".
/// </summary>
public static class AboutPane
{
    /// <summary>The whole pane. A privacy read that failed says so on every row it would have answered.</summary>
    public static IReadOnlyList<SettingsRow> Rows(PrivacyFactsDto? facts, string version) =>
    [
        new SettingsAboutHeaderRow(version),
        new SettingsValueRow("network", "Network calls by this app", null, Answered(facts?.NetworkSummary)),
        new SettingsValueRow("sourcesNetwork", "Network calls by approved sources", null, Answered(facts?.ApprovedSourcesNetwork)),
        new SettingsValueRow("isolation", "App isolation", Detail(facts), facts is null ? "-" : facts.Isolated ? "On" : "Off"),
        new SettingsValueRow("fonts", "Fonts", null, Answered(facts?.Fonts)),
    ];

    /// <summary>
    /// The words the version line carries. The Mac shows its own marketing version; this side has the assembly's, and a
    /// build with no version says so rather than showing a number it does not have.
    /// </summary>
    public static string Version(Version? version) => version is null ? "Cadence, version not recorded" : $"Cadence {version}";

    private static string Answered(string? answer) => string.IsNullOrWhiteSpace(answer) ? "-" : answer;

    private static string? Detail(PrivacyFactsDto? facts) => string.IsNullOrWhiteSpace(facts?.IsolationDetail) ? null : facts.IsolationDetail;
}
