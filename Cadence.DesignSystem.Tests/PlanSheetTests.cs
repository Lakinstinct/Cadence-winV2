using Cadence.DesignSystem.Geometry;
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

/// <summary>
/// The geometry and type every sheet shares, pinned against the Mac's <c>Sheets/SheetParts.swift</c>. One width and one top
/// edge are the whole point: stepping through a flow must not move the sheet.
/// </summary>
public sealed class SheetLayoutTests
{
    [Fact]
    public void OneWidthOnePaddingOneRadius()
    {
        Assert.Equal(540, SheetLayout.Width);
        Assert.Equal(24, SheetLayout.Padding);
        Assert.Equal(24, SheetLayout.Radius);
        Assert.Equal(CadenceSize.SheetWidth, SheetLayout.Width);
        Assert.Equal(CadenceSpace.SheetPadding, SheetLayout.Padding);
        Assert.Equal(CadenceRadius.Card, SheetLayout.Radius);
    }

    [Fact]
    public void TheTopInsetIsTheGridsOwn()
    {
        Assert.Equal(CadenceSpace.S48 + CadenceSpace.S24, SheetLayout.TopInset);
        Assert.Equal(72, SheetLayout.TopInset);
    }

    [Fact]
    public void ThePickRowAndItsTick()
    {
        Assert.Equal(CadenceSize.FoundRow, SheetLayout.PickRow);
        Assert.Equal(36, SheetLayout.PickRow);
        Assert.Equal(CadenceSpace.S20, SheetLayout.Tick);
        Assert.Equal(CadenceSpace.S2, SheetLayout.TickStroke);
        Assert.Equal(CadenceSpace.S8, SheetLayout.FamilyDot);
    }

    [Fact]
    public void TheStepBarAndItsUnreachedShare()
    {
        Assert.Equal(CadenceSpace.S4, SheetLayout.StepBar);
        Assert.Equal(0.25, SheetLayout.StepOff);
    }

    [Fact]
    public void TheTileHeightAndTheAddFieldFill()
    {
        Assert.Equal(CadenceSpace.S48, SheetLayout.TileHeight);
        Assert.Equal(48, SheetLayout.TileHeight);
        Assert.Equal(0.1, SheetLayout.AddFill);
    }

    [Fact]
    public void TheSheetTypeIsTheScalesOwn()
    {
        Assert.Equal(14, SheetType.Button.Size);
        Assert.Equal(20, SheetType.Button.LineHeight);
        Assert.Equal(700, SheetType.Button.Weight);

        Assert.Equal(13, SheetType.Choice.Size);
        Assert.Equal(600, SheetType.Choice.Weight);

        Assert.Equal(12, SheetType.Small.Size);
        Assert.Equal(600, SheetType.Small.Weight);

        Assert.Equal(11, SheetType.Key.Size);
        Assert.Equal(600, SheetType.Key.Weight);

        Assert.Equal(14, SheetType.Row.Size);
        Assert.Equal(500, SheetType.Row.Weight);

        Assert.Equal(18, SheetType.TileCount.Size);
        Assert.Equal(800, SheetType.TileCount.Weight);
        Assert.Equal(Cadence.DesignSystem.Type.Face.Rounded, SheetType.TileCount.Face);

        Assert.Equal(18, SheetType.SealLine.Size);
        Assert.Equal(500, SheetType.SealLine.Weight);
    }
}

/// <summary>The date a sheet puts above its title, from the Mac's <c>SheetDate</c>.</summary>
public sealed class SheetDateTests
{
    private static readonly System.Globalization.CultureInfo Uk = System.Globalization.CultureInfo.GetCultureInfo("en-GB");

    [Fact]
    public void TheKickerIsTheWeekdayTheDayAndTheMonth()
    {
        Assert.Equal("Thursday 29 Oct", SheetDate.Kicker(new DateOnly(2026, 10, 29), Uk));
    }

    [Fact]
    public void TheWeekdayIsTheWeekdayAlone()
    {
        Assert.Equal("Thursday", SheetDate.Weekday(new DateOnly(2026, 10, 29), Uk));
    }

    [Fact]
    public void ItIsTheDateItIsGivenAndNotTheDayItRuns()
    {
        Assert.Equal("Sunday 1 Mar", SheetDate.Kicker(new DateOnly(2026, 3, 1), Uk));
    }
}
