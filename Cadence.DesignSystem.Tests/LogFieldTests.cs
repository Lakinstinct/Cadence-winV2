using Cadence.Contracts;
using Cadence.DesignSystem.Capture;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The log field's two chips, both directions of every rule they read.</summary>
public sealed class LogFieldTests
{
    [Fact]
    public void APickedKindWinsOverTheParsedOne()
    {
        Assert.Equal(EntryKind.PrMerged, LogField.KindOf(EntryKind.PrMerged, EntryKind.Shipped));
    }

    [Fact]
    public void TheParsedKindIsUsedWhenNothingWasPicked()
    {
        Assert.Equal(EntryKind.Shipped, LogField.KindOf(null, EntryKind.Shipped));
    }

    [Fact]
    public void ALineThatNamesNoKindSavesAsNote()
    {
        Assert.Equal(EntryKind.Note, LogField.KindOf(null, null));
    }

    [Fact]
    public void AutomaticIsOfferedOnlyWhenAKindWasPicked()
    {
        Assert.True(LogField.OffersAutomatic(EntryKind.Shipped));
        Assert.False(LogField.OffersAutomatic(null));
    }

    [Fact]
    public void APullRequestLinkIsNamedByItsNumber()
    {
        Assert.Equal("PR #88", LogField.LinkName("https://github.com/acme/api/pull/88"));
        Assert.Equal("PR #12", LogField.LinkName("https://github.com/acme/api/pull/12/files"));
    }

    [Fact]
    public void ABrowseLinkIsNamedByItsKey()
    {
        Assert.Equal("ACME-482", LogField.LinkName("https://acme.atlassian.net/browse/ACME-482"));
    }

    [Fact]
    public void AnyOtherLinkIsNamedByItsHost()
    {
        Assert.Equal("example.com", LogField.LinkName("https://example.com/a/b?c=1"));
        Assert.Equal("not a url", LogField.LinkName("not a url"));
    }

    [Fact]
    public void TheChipIsTheFirstLinkPlusTheRestAndLinkAloneWhenDiscreet()
    {
        Assert.Equal("PR #88", LogField.LinkChip(["https://github.com/acme/api/pull/88"], discreet: false));
        Assert.Equal("PR #88 +2", LogField.LinkChip(
            ["https://github.com/acme/api/pull/88", "https://example.com", "https://example.org"], discreet: false));
        Assert.Null(LogField.LinkChip([], discreet: false));
        Assert.Null(LogField.LinkChip(null, discreet: true));
    }

    [Fact]
    public void DiscreetModeNeverPutsAnAddressOrATitleOnTheChip()
    {
        // A privacy fact rather than a display one: in discreet mode the chip says "Link" and the count, and nothing from the
        // address reaches the screen, however many links the line carries.
        Assert.Equal("Link", LogField.LinkChip(["https://github.com/acme/api/pull/88"], discreet: true));
        Assert.Equal("Link +1", LogField.LinkChip(["https://github.com/acme/api/pull/88", "https://acme.atlassian.net/browse/ACME-482"], discreet: true));
        Assert.DoesNotContain("PR", LogField.LinkChip(["https://github.com/acme/api/pull/88"], discreet: true));
        Assert.DoesNotContain("acme", LogField.LinkChip(["https://github.com/acme/api/pull/88"], discreet: true));
    }
}
