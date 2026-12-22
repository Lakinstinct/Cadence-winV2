using Cadence.Contracts;
using Cadence.DesignSystem.Settings;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The Tickets pane: the rule the classifier reads, in the Mac's words and the Mac's order.</summary>
public sealed class TicketPaneTests
{
    [Fact]
    public void TheRowsAreTheMacsThreeInItsOrder()
    {
        var rows = TicketPane.Rows(new TicketRulesDto("^[A-Z]+-[0-9]+$", "^[A-Z]+-0", 80));

        Assert.Equal("pattern", Assert.IsType<SettingsValueRow>(rows[0]).Key);
        Assert.Equal("selfInitiated", Assert.IsType<SettingsValueRow>(rows[1]).Key);
        Assert.Equal("titleWindow", Assert.IsType<SettingsValueRow>(rows[2]).Key);
    }

    [Fact]
    public void ThePatternAndTheRuleAreShownInTheFigureFace()
    {
        var rows = TicketPane.Rows(new TicketRulesDto("^[A-Z]+-[0-9]+$", "^[A-Z]+-0", 80));

        Assert.True(Assert.IsType<SettingsValueRow>(rows[0]).Mono);
        Assert.True(Assert.IsType<SettingsValueRow>(rows[1]).Mono);
        // The window is a sentence, not a pattern, so it is set in the text face.
        Assert.False(Assert.IsType<SettingsValueRow>(rows[2]).Mono);
    }

    [Fact]
    public void TheWindowSaysWhatItCounts()
    {
        var rows = TicketPane.Rows(new TicketRulesDto("p", "s", 80));
        Assert.Equal("The first 80 characters of a PR title", Assert.IsType<SettingsValueRow>(rows[2]).Value);
    }

    [Fact]
    public void RulesTheCoreDidNotAnswerAreSaidRatherThanInvented()
    {
        var rows = TicketPane.Rows(null);
        Assert.IsType<SettingsHintRow>(Assert.Single(rows));
    }
}
