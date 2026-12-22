using Cadence.Contracts;
using Cadence.DesignSystem.Settings;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The Sources pane, pinned against the Mac's <c>SettingsRows.sources</c> and its <c>SourceRowView</c>: the rule leads, a
/// problem is a strip under it, and a source shows the exact command it would run with the one action it offers.
/// </summary>
public sealed class SourcePaneTests
{
    private static CollectorStatusDto Source(
        string name = "github",
        string title = "GitHub",
        string executable = "gh",
        IReadOnlyList<string>? argv = null,
        CollectorState state = CollectorState.NeedsApproval,
        SourceAction action = SourceAction.Approve,
        string stateText = "Needs approval",
        string reads = "Pull requests you own") =>
        new(name, title, executable, argv ?? ["pr", "list"], ["GH_TOKEN"], reads, state, action, stateText);

    [Fact]
    public void ThePaneLeadsWithTheRule()
    {
        var rows = SourcePane.Rows([], null);
        Assert.Equal(new SettingsHintRow(SourcePane.Rule), rows[0]);
    }

    [Fact]
    public void AConfigProblemIsAWarnStripUnderTheRule()
    {
        var rows = SourcePane.Rows([], "config.json is not valid JSON");
        Assert.Equal(new SettingsHintRow(SourcePane.Rule), rows[0]);
        var strip = Assert.IsType<SettingsStatusRow>(rows[1]);
        Assert.False(strip.Good);
        Assert.Equal("Sources are off. config.json is not valid JSON", strip.Text);
    }

    [Fact]
    public void NoSourcesSaysSoRatherThanShowingNothing()
    {
        var rows = SourcePane.Rows([], null);
        Assert.Equal(2, rows.Count);
        Assert.Equal(new SettingsHintRow(SourcePane.Nothing), rows[1]);
    }

    [Fact]
    public void ASourceCarriesItsCommandItsStateAndOneAction()
    {
        var row = SourcePane.Row(Source());
        Assert.Equal("source.github", row.Id);
        Assert.Equal("GitHub", row.Title);
        Assert.Equal("gh pr list", row.Command);
        Assert.Equal("Pull requests you own", row.Reads);
        Assert.Equal("Needs approval", row.State);
        Assert.Equal(CollectorState.NeedsApproval, row.Level);
        Assert.Equal(SourceAction.Approve, row.Action);
    }

    [Fact]
    public void ASourceWithNoTitleIsNamedByItsName()
    {
        Assert.Equal("github", SourcePane.Row(Source(title: string.Empty)).Title);
    }

    [Fact]
    public void TheCommandIsTheExactOneThatWouldRun()
    {
        Assert.Equal(
            "python3 \"/Users/me/My Scripts/collect.py\" --since \"two days ago\"",
            SourcePane.Command("python3", ["/Users/me/My Scripts/collect.py", "--since", "two days ago"]));
        Assert.Equal("gh", SourcePane.Command("gh", []));
        // An empty argument stays a visible empty argument rather than disappearing from the command.
        Assert.Equal("gh \"\"", SourcePane.Command("gh", [""]));
    }

    [Fact]
    public void TheButtonIsTheCoresActionInTheMacsWords()
    {
        Assert.Equal("Approve", SourcePane.ActionLabel(SourceAction.Approve));
        Assert.Equal("Run now", SourcePane.ActionLabel(SourceAction.RunNow));
        Assert.Equal("Details", SourcePane.ActionLabel(SourceAction.Details));
    }

    [Fact]
    public void TheSheetNamesTheVariablesTheCommandWillBeGiven()
    {
        Assert.Equal("Reads one variable: GH_TOKEN", SourcePane.EnvironmentLine(["GH_TOKEN"]));
        Assert.Equal("Reads these variables: GH_TOKEN, GH_HOST", SourcePane.EnvironmentLine(["GH_TOKEN", "GH_HOST"]));
        // Nothing named means nothing said: a sheet that claimed "no variables" would be inventing an answer.
        Assert.Equal(string.Empty, SourcePane.EnvironmentLine([]));
        Assert.Equal(string.Empty, SourcePane.EnvironmentLine(null));
    }

    [Fact]
    public void ASourceCarriesTheKeysTheCoreNamed()
    {
        var row = SourcePane.Row(new CollectorStatusDto(
            "github", "GitHub", "gh", ["pr", "list"], ["GH_TOKEN"], "Pull requests",
            CollectorState.NeedsApproval, SourceAction.Approve, "Needs approval"));

        Assert.Equal(["GH_TOKEN"], row.EnvKeys);
        Assert.Equal("Reads one variable: GH_TOKEN", SourcePane.EnvironmentLine(row.EnvKeys));
    }
}
