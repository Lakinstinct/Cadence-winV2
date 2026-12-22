using Cadence.Contracts;
using Cadence.DesignSystem.Today;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The failure table (docs/SPEC.md 4.6, the Mac's <c>FailureCopy</c>). Every kind has words, the two actions are never the same
/// one twice, and a stop is the only tone that is drawn in warn: a card that says "try again" must not look like a card that
/// says the log is damaged.
/// </summary>
public sealed class FailureCopyTests
{
    public static TheoryData<StoreFailureKind> Kinds => new(Enum.GetValues<StoreFailureKind>());

    [Theory]
    [MemberData(nameof(Kinds))]
    public void EveryKindHasWordsAndTwoDifferentActions(StoreFailureKind kind)
    {
        var copy = FailureCopy.For(kind);
        Assert.Equal(kind, copy.Kind);
        Assert.False(string.IsNullOrWhiteSpace(copy.Label));
        Assert.False(string.IsNullOrWhiteSpace(copy.Title));
        Assert.False(string.IsNullOrWhiteSpace(copy.Body));
        Assert.NotEqual(copy.Primary, copy.Secondary);
        Assert.False(string.IsNullOrWhiteSpace(FailureCopy.ActionTitle(copy.Primary)));
        Assert.False(string.IsNullOrWhiteSpace(FailureCopy.ActionTitle(copy.Secondary)));
    }

    [Fact]
    public void OnlyTheTwoFailuresThatKeepTheTextAreWaits()
    {
        Assert.Equal(FailureTone.Wait, FailureCopy.For(StoreFailureKind.Busy).Tone);
        Assert.Equal(FailureTone.Wait, FailureCopy.For(StoreFailureKind.DiskFull).Tone);
        foreach (var kind in Enum.GetValues<StoreFailureKind>().Where(k => k is not (StoreFailureKind.Busy or StoreFailureKind.DiskFull)))
        {
            Assert.Equal(FailureTone.Stop, FailureCopy.For(kind).Tone);
        }
    }

    /// <summary>The Mac's words, entry for entry, with this machine's name in the one sentence that names a machine.</summary>
    [Fact]
    public void TheTableSaysWhatTheMacSays()
    {
        Assert.Equal(("Your log is busy right now.", FailureAction.TryAgain), (FailureCopy.For(StoreFailureKind.Busy).Title, FailureCopy.For(StoreFailureKind.Busy).Primary));
        Assert.Equal("Your PC is out of space.", FailureCopy.For(StoreFailureKind.DiskFull).Title);
        Assert.Equal(("This log was updated by a newer Cadence.", FailureAction.UpdateSteps),
            (FailureCopy.For(StoreFailureKind.NewerSchema).Title, FailureCopy.For(StoreFailureKind.NewerSchema).Primary));
        Assert.Equal(("Your log did not pass its integrity check.", FailureAction.RestoreBackup),
            (FailureCopy.For(StoreFailureKind.Corrupt).Title, FailureCopy.For(StoreFailureKind.Corrupt).Primary));
        Assert.Equal(("Cadence cannot open its log.", FailureAction.ShowFolder),
            (FailureCopy.For(StoreFailureKind.Denied).Title, FailureCopy.For(StoreFailureKind.Denied).Primary));
        // The Mac groups denied, missing, invalid and other onto one card, so all four say the same thing.
        foreach (var kind in new[] { StoreFailureKind.Missing, StoreFailureKind.Invalid, StoreFailureKind.Other })
        {
            Assert.Equal(FailureCopy.For(StoreFailureKind.Denied), FailureCopy.For(kind) with { Kind = StoreFailureKind.Denied });
        }
    }

    [Fact]
    public void AnErrorIsReadByItsCodeFirstAndItsWordsOnlyWhenTheCodeCannotSay()
    {
        Assert.Equal(StoreFailureKind.Busy, FailureCopy.KindOf(CadenceError.Busy("busy")));
        Assert.Equal(StoreFailureKind.NewerSchema, FailureCopy.KindOf(new CadenceError(CadenceErrorKind.NewerSchema, "newer")));
        Assert.Equal(StoreFailureKind.Denied, FailureCopy.KindOf(new CadenceError(CadenceErrorKind.Denied, "no")));
        Assert.Equal(StoreFailureKind.DiskFull, FailureCopy.KindOf(new CadenceError(CadenceErrorKind.DiskFull, "full")));
        Assert.Equal(StoreFailureKind.Corrupt, FailureCopy.KindOf(new CadenceError(CadenceErrorKind.Corrupt, "bad")));
        Assert.Equal(StoreFailureKind.Missing, FailureCopy.KindOf(CadenceError.Missing("gone")));

        // An I/O failure that only says what the system said is read from its words, as the Mac does.
        Assert.Equal(StoreFailureKind.DiskFull, FailureCopy.KindOf(new CadenceError(CadenceErrorKind.Other, "write failed", "No space left")));
        Assert.Equal(StoreFailureKind.Denied, FailureCopy.KindOf(new CadenceError(CadenceErrorKind.Other, "write failed", "Permission denied")));
        Assert.Equal(StoreFailureKind.Corrupt, FailureCopy.KindOf(new CadenceError(CadenceErrorKind.Other, "read failed", "file is not a database")));
        Assert.Equal(StoreFailureKind.Other, FailureCopy.KindOf(new CadenceError(CadenceErrorKind.Other, "something else")));
        Assert.Equal(StoreFailureKind.Other, FailureCopy.KindOf(null));
    }
}
