using Cadence.Contracts;
using Cadence.DesignSystem.Settings;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The About pane, pinned against the Mac's <c>SettingsRows.about</c>: the version line, then the network the app can reach,
/// the network its approved sources can reach, whether it is isolated, and the fonts.
/// </summary>
public sealed class AboutPaneTests
{
    private static PrivacyFactsDto Facts(
        string network = "None. Cadence makes no network calls.",
        string sources = "None approved.",
        bool isolated = true,
        string detail = "Running in an AppContainer without the internet capability.",
        string fonts = "Geist Mono, SIL OFL 1.1") =>
        new(network, sources, isolated, detail, fonts);

    [Fact]
    public void ThePaneIsTheVersionThenTheFourFacts()
    {
        var rows = AboutPane.Rows(Facts(), "Cadence 0.1.0");

        Assert.Equal(new SettingsAboutHeaderRow("Cadence 0.1.0"), rows[0]);
        Assert.Equal(new SettingsValueRow("network", "Network calls by this app", null, "None. Cadence makes no network calls."), rows[1]);
        Assert.Equal(new SettingsValueRow("sourcesNetwork", "Network calls by approved sources", null, "None approved."), rows[2]);
        Assert.Equal("On", Assert.IsType<SettingsValueRow>(rows[3]).Value);
        Assert.Equal("Geist Mono, SIL OFL 1.1", Assert.IsType<SettingsValueRow>(rows[4]).Value);
    }

    [Fact]
    public void TheIsolationRowCarriesWhatIsolationMeansHere()
    {
        var rows = AboutPane.Rows(Facts(detail: "A firewall rule blocks the app."), "Cadence 0.1.0");
        Assert.Equal("A firewall rule blocks the app.", Assert.IsType<SettingsValueRow>(rows[3]).Detail);
    }

    [Fact]
    public void AFactThatCouldNotBeReadIsADashRatherThanAnEmptyLine()
    {
        var rows = AboutPane.Rows(Facts(network: "", sources: "  ", fonts: ""), "Cadence 0.1.0");
        Assert.Equal("-", Assert.IsType<SettingsValueRow>(rows[1]).Value);
        Assert.Equal("-", Assert.IsType<SettingsValueRow>(rows[2]).Value);
        Assert.Equal("-", Assert.IsType<SettingsValueRow>(rows[4]).Value);
    }

    [Fact]
    public void APrivacyReadThatFailedShowsADashOnEveryRowItWouldHaveAnswered()
    {
        var rows = AboutPane.Rows(null, "Cadence 0.1.0");
        Assert.Equal("-", Assert.IsType<SettingsValueRow>(rows[1]).Value);
        Assert.Equal("-", Assert.IsType<SettingsValueRow>(rows[2]).Value);
        Assert.Equal("-", Assert.IsType<SettingsValueRow>(rows[3]).Value);
        Assert.Equal("-", Assert.IsType<SettingsValueRow>(rows[4]).Value);
    }

    [Fact]
    public void ABuildWithNoVersionSaysSoRatherThanShowingANumber()
    {
        Assert.Equal("Cadence, version not recorded", AboutPane.Version(null));
        Assert.Equal("Cadence 0.1.0", AboutPane.Version(new Version(0, 1, 0)));
    }
}
