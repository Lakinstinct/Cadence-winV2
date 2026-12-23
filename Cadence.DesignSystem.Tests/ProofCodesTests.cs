using Cadence.Contracts;
using Cadence.DesignSystem.Proof;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The codes card's button, held to its exact text: what a person would paste.</summary>
public sealed class ProofCodesTests
{
    private sealed class HeldClipboard : IClipboard
    {
        public string? Written { get; private set; }
        public int Writes { get; private set; }
        public void SetText(string text)
        {
            Written = text;
            Writes++;
        }
    }

    private static WitnessDto Witness(string code, int day) =>
        new(code, new DateOnly(2026, 10, day), new DateTimeOffset(2026, 10, day, 17, 40, 0, TimeSpan.FromHours(5.5)));

    [Fact]
    public void TheCodesGoOnTheClipboardAsTheDayAndTheCodeOnePerLine()
    {
        var clipboard = new HeldClipboard();

        ProofCodes.Copy([Witness("W7K2QD", 29), Witness("M4XB91", 28)], clipboard);

        Assert.Equal(1, clipboard.Writes);
        Assert.Equal($"2026-10-29 W7K2QD{Environment.NewLine}2026-10-28 M4XB91", clipboard.Written);
    }

    [Fact]
    public void NoCodesWritesNothingRatherThanAnEmptyClipboard()
    {
        var clipboard = new HeldClipboard();

        ProofCodes.Copy([], clipboard);

        Assert.Equal(0, clipboard.Writes);
        Assert.Null(clipboard.Written);
    }

    [Fact]
    public void OneCodeIsOneLine()
    {
        Assert.Equal("2026-10-29 W7K2QD", ProofCodes.Text([Witness("W7K2QD", 29)]));
    }
}
