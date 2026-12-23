using Cadence.DesignSystem.Log;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The one rule an entry's title field enforces (the Mac's <c>TitleEdit.cleaned</c> and <c>emptyTitle</c>): a title is its
/// words trimmed, spaces alone are a refusal rather than an empty entry, and an edit that changes nothing is not a version.
/// </summary>
public sealed class TitleEditTests
{
    [Theory]
    [InlineData("Ship the retry budget", "Ship the retry budget")]
    [InlineData("  Ship the retry budget  ", "Ship the retry budget")]
    [InlineData("Merged ACME-481207", "Merged ACME-481207")]
    public void ATitleIsItsWordsTrimmed(string typed, string expected) =>
        Assert.Equal(expected, TitleEdit.Clean(typed));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t")]
    [InlineData(null)]
    public void SpacesAloneAreNotATitle(string? typed)
    {
        Assert.Null(TitleEdit.Clean(typed));
        Assert.Equal(TitleEdit.Empty, TitleEdit.Problem(typed));
    }

    [Fact]
    public void ARealTitleHasNoProblem() =>
        Assert.Null(TitleEdit.Problem("  Wrote the migration note "));

    [Theory]
    [InlineData("Ship the retry budget", "Ship the retry budget", false)]
    [InlineData("Ship the retry budget", "  Ship the retry budget  ", false)]
    [InlineData("Ship the retry budget", "Ship the retry budget for the capture path", true)]
    [InlineData("Ship the retry budget", "   ", false)]
    public void AnEditIsOnlyAVersionWhenItChangesTheWords(string current, string typed, bool changes) =>
        Assert.Equal(changes, TitleEdit.Changes(current, typed));
}
