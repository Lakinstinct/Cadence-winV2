using Cadence.Contracts;
using Cadence.DesignSystem.Capture;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The capture bar's rules that do not need a window: the line under the field, Tab's ring, and when there is a save.</summary>
public sealed class CaptureBarTests
{
    [Fact]
    public void WhitespaceIsNotACapture()
    {
        Assert.False(CaptureBar.CanSave(null));
        Assert.False(CaptureBar.CanSave(""));
        Assert.False(CaptureBar.CanSave("   \t "));
        Assert.True(CaptureBar.CanSave("shipped the parser"));
    }

    [Fact]
    public void TabWalksTheChipsAndComesBackToTheField()
    {
        // From the field, forward goes to the first chip, backward to the last.
        Assert.Equal(0, CaptureBar.Next(null, 3, backward: false));
        Assert.Equal(2, CaptureBar.Next(null, 3, backward: true));

        // From a chip, forward walks to the end and then back into the field.
        Assert.Equal(1, CaptureBar.Next(0, 3, backward: false));
        Assert.Equal(2, CaptureBar.Next(1, 3, backward: false));
        Assert.Null(CaptureBar.Next(2, 3, backward: false));

        // Backward walks to the start and then back into the field.
        Assert.Equal(1, CaptureBar.Next(2, 3, backward: true));
        Assert.Equal(0, CaptureBar.Next(1, 3, backward: true));
        Assert.Null(CaptureBar.Next(0, 3, backward: true));
    }

    [Fact]
    public void NoChipsMeansTheFieldIsTheOnlyPlace()
    {
        Assert.Null(CaptureBar.Next(null, 0, backward: false));
        Assert.Null(CaptureBar.Next(0, 0, backward: true));
    }

    [Fact]
    public void OnlyTheKindChipCycles()
    {
        Assert.True(CaptureBar.Cycles(new CaptureChipDto(CaptureChipType.Kind, "kind", "Shipped", Editable: true)));
        Assert.False(CaptureBar.Cycles(new CaptureChipDto(CaptureChipType.Ticket, "ticket", "ACME-12", Editable: true)));
    }

    [Fact]
    public void TheLineSaysWhatIsMissingOrWhatWentWrong()
    {
        Assert.Equal("Write a few words first, and I will work out the rest", CaptureBar.Message("", null));
        Assert.Null(CaptureBar.Message("shipped the parser", null));
        // A failure outranks the empty line: the person needs to know the save did not land.
        Assert.Equal("The store is busy.", CaptureBar.Message("shipped the parser", "The store is busy."));
    }
}
