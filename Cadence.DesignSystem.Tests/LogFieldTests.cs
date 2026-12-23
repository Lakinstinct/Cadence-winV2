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

    [Fact]
    public void TheFamilyOfAKindIsTheMacsOwnMapping()
    {
        // EntryKind.swift:24-34, family by family, one kind from each so a wrong arm cannot hide behind a right one.
        Assert.Equal(Family.Delivery, LogField.FamilyOf(EntryKind.Shipped));
        Assert.Equal(Family.Review, LogField.FamilyOf(EntryKind.ReviewGiven));
        Assert.Equal(Family.Initiative, LogField.FamilyOf(EntryKind.InitiativeProgress));
        Assert.Equal(Family.Ownership, LogField.FamilyOf(EntryKind.OncallShift));
        Assert.Equal(Family.Leadership, LogField.FamilyOf(EntryKind.DocWritten));
        Assert.Equal(Family.Ai, LogField.FamilyOf(EntryKind.GenaiUsage));
        Assert.Equal(Family.Presence, LogField.FamilyOf(EntryKind.Note));
    }

    [Fact]
    public void TheMenuOffersEveryKindAPersonLogsAndNoneTheAppMeasures()
    {
        var offered = LogField.KindsByFamily.SelectMany(group => group.Kinds).ToArray();

        // Every kind is either offered or measured, and nothing is in both: the Mac's own partition (LogContent.swift:371-376).
        Assert.Equal(Enum.GetValues<EntryKind>().Length - 3, offered.Length);
        Assert.DoesNotContain(EntryKind.PresenceSpan, offered);
        Assert.DoesNotContain(EntryKind.GenaiSession, offered);
        Assert.DoesNotContain(EntryKind.GenaiUsage, offered);
        Assert.Contains(EntryKind.MeetingAttended, offered);
        Assert.Contains(EntryKind.Note, offered);

        // Each kind is under its own family, and no family is drawn with nothing under it.
        foreach (var group in LogField.KindsByFamily)
        {
            Assert.NotEmpty(group.Kinds);
            Assert.All(group.Kinds, kind => Assert.Equal(group.Family, LogField.FamilyOf(kind)));
        }
    }

    [Fact]
    public void ANameTheCoreAlreadyChoseIsNotRenamedButAnAddressIs()
    {
        // The capture bar draws the adapter's own name, so the field takes it as it comes; an address the Log holds is named here.
        Assert.Equal("PR #88", LogField.LinkChip(["PR #88"], discreet: false));
        Assert.Equal("PR #88", LogField.LinkChip(["https://github.com/acme/api/pull/88"], discreet: false));
        Assert.Equal("PR #88 +1", LogField.LinkChip(["PR #88", "https://github.com/acme/api/pull/91"], discreet: false));
    }

    [Fact]
    public void TheChipsVoiceSaysWhatItIsAndWhatPressingItDoes()
    {
        Assert.Equal("Kind, Review. Change kind", LogField.KindVoice("Review"));
        Assert.Equal("Link, PR #88", LogField.LinkVoice("PR #88", discreet: false));
        Assert.Equal("Link", LogField.LinkVoice("Link", discreet: true));
    }

    [Fact]
    public void TheChipSaysWhatWillBeSavedNotWhatWasParsedOnceAKindIsPicked()
    {
        // The parent's question, as an instrument: the words a pick is saved as and the words the chip shows are one answer.
        Assert.Equal(("Review", Family.Review), LogField.KindWords(EntryKind.ReviewGiven, "Shipped", Family.Delivery));
        Assert.Equal(("Shipped", Family.Delivery), LogField.KindWords(null, "Shipped", Family.Delivery));
        Assert.Equal(("Note", Family.Presence), LogField.KindWords(null, null, null));

        // And the save takes the same precedence, so the two cannot disagree.
        Assert.Equal(EntryKind.ReviewGiven, LogField.KindOf(EntryKind.ReviewGiven, EntryKind.Shipped));
    }

    [Fact]
    public void AKindIsNamedInTheMacsWords()
    {
        // The one list: EntryWords.KindName delegates here, so the field and the Log cannot drift apart.
        Assert.Equal("PR merged", LogField.KindNameOf(EntryKind.PrMerged));
        Assert.Equal("Review", LogField.KindNameOf(EntryKind.ReviewGiven));
        Assert.Equal("On call", LogField.KindNameOf(EntryKind.OncallShift));
    }
}
