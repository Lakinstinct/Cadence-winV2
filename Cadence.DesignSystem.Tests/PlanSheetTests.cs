using Cadence.DesignSystem.Sheets;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The morning plan sheet's model, pinned against the Mac's <c>Sheets/PlanSheet.swift</c>. Nothing draws yet; these are the
/// decisions the sheet makes while a person picks, which is where it can go wrong quietly.
/// </summary>
public sealed class PlanSheetTests
{
    private static readonly DateOnly Day = new(2026, 10, 29);

    private static PlanSheetModel Model(int carried = 1, int suggested = 2, int added = 0, PlanUsual? usual = null) =>
        new(
            Day,
            Enumerable.Range(0, carried).Select(index => new PlanRow($"carried-{index}", PlanRowGroup.Carried, $"Carried {index}", TaskId: $"task-{index}")).ToList(),
            Enumerable.Range(0, suggested).Select(index => new PlanRow($"suggested-{index}", PlanRowGroup.Suggested, $"Suggested {index}", Note: "Review requested on GitHub")).ToList(),
            Enumerable.Range(0, added).Select(index => new PlanRow($"added-{index}", PlanRowGroup.Added, $"Added {index}", TaskId: $"added-task-{index}")).ToList(),
            usual);

    [Fact]
    public void CarriedAndAddedStartTickedAndSuggestionsDoNot()
    {
        var model = Model(carried: 2, suggested: 3, added: 1);

        Assert.All(model.RowsIn(PlanRowGroup.Carried), row => Assert.True(model.IsPicked(row)));
        Assert.All(model.RowsIn(PlanRowGroup.Added), row => Assert.True(model.IsPicked(row)));
        Assert.All(model.RowsIn(PlanRowGroup.Suggested), row => Assert.False(model.IsPicked(row)));

        Assert.Equal(3, model.Planned);
    }

    [Fact]
    public void AToggleMovesACarriedOrSuggestedRowButNeverAnAddedOne()
    {
        var model = Model();

        model.Toggle("carried-0");
        Assert.False(model.IsPicked(model.Rows[0]));

        model.Toggle("suggested-0");
        Assert.True(model.IsPicked(model.Rows[1]));

        // An added row is the plan already: toggling it does nothing at all.
        model.Toggle("suggested-1");
        var added = model.Rows.Count;
        model.Draft = "Write the ADR";
        Assert.True(model.AddDraft());
        Assert.Equal(added + 1, model.Rows.Count);
        model.Toggle("typed-1");
        Assert.True(model.IsPicked(model.Rows[^1]));

        // An id that is not there is ignored rather than thrown.
        model.Toggle("nothing-here");
    }

    [Fact]
    public void ATypedTaskJoinsTickedAndClearsTheField()
    {
        var model = Model(carried: 0, suggested: 0);
        Assert.False(model.AddDraft());

        model.Draft = "   ";
        Assert.False(model.AddDraft());

        model.Draft = "  Write the ADR  ";
        Assert.True(model.AddDraft());

        var typed = model.Rows[^1];
        Assert.Equal("Write the ADR", typed.Title);
        Assert.Equal(PlanRowGroup.Added, typed.Group);
        Assert.True(model.IsPicked(typed));
        Assert.Equal(string.Empty, model.Draft);
        Assert.Equal(1, model.Planned);
    }

    [Fact]
    public void TheCountNoteSaysWhatTheRangeIsOrThatThereIsNone()
    {
        var without = Model(carried: 1, suggested: 1);
        Assert.Equal("1 planned. Suggestions only join your plan if you pick them.", without.CountNote);

        var with = Model(carried: 1, suggested: 1, usual: new PlanUsual(3, 5));
        Assert.Equal("1 planned. You usually plan 3 to 5, and suggestions only join your plan if you pick them.", with.CountNote);

        // A range whose ends are the same is said once, not as "3 to 3".
        var same = Model(carried: 1, suggested: 0, usual: new PlanUsual(3, 3));
        Assert.Equal("1 planned. You usually plan 3, and suggestions only join your plan if you pick them.", same.CountNote);
    }

    [Fact]
    public void TheQuietNoteArrivesAtEightNotSeven()
    {
        var seven = Model(carried: 7, suggested: 0);
        Assert.Equal(7, seven.Planned);
        Assert.False(seven.ShowsQuietNote);

        var eight = Model(carried: 8, suggested: 0);
        Assert.True(eight.ShowsQuietNote);
        Assert.Equal(7, PlanSheetModel.QuietLimit);
        Assert.Equal("That is a lot for one day. You can still start, and anything open can move to tomorrow.", PlanSheetModel.QuietNote);
    }

    [Fact]
    public void StartingIsAllowedWithAPickedTaskOrAWordInTheField()
    {
        var empty = Model(carried: 0, suggested: 0);
        Assert.False(empty.CanStart);

        empty.Draft = "Something";
        Assert.True(empty.CanStart);

        var picked = Model(carried: 1, suggested: 0);
        Assert.True(picked.CanStart);
    }

    [Fact]
    public void TheCommitIsThePickedTasksThenTheTitlesInSheetOrder()
    {
        var model = Model(carried: 2, suggested: 2, added: 1);

        // Unticking a carried task drops it; picking a suggestion adds its title, since a suggestion is not in the store yet.
        model.Toggle("carried-1");
        model.Toggle("suggested-0");
        model.Draft = "Write the ADR";
        model.AddDraft();

        var (picked, added) = model.CommitRequest();

        // Carried and added tasks carry their store ids, in sheet order.
        Assert.Equal(["task-0", "added-task-0"], picked);

        // Titles to add: the picked suggestion first, then the typed one.
        Assert.Equal(["Suggested 0", "Write the ADR"], added);
    }
}
