using Cadence.Contracts;
using Cadence.DesignSystem.Capture;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The rule the three faults were about: a line set in code and a line typed go through the same method, and that method asks the
/// parser. Written against the type rather than against either screen, so it would have failed for the capture bar too.
/// </summary>
public sealed class LogFieldStateTests
{
    private static CaptureParseDto Answer(string kind) => new(
        [new CaptureChipDto(CaptureChipType.Kind, "kind", kind, Editable: false)], []);

    [Fact]
    public async Task SettingALineAsksTheParserAndKeepsItsAnswer()
    {
        var asked = 0;
        var state = new LogFieldState(text => { asked++; return Task.FromResult<CaptureParseDto?>(Answer("Review")); });

        await state.SetAsync("Review the retry budget");

        Assert.Equal(1, asked);
        Assert.Equal(1, state.Parses);
        Assert.Equal("Review", state.Answer!.Chips[0].Value);
    }

    [Fact]
    public async Task ABlankLineAsksNothingAndTakesThePickBack()
    {
        var state = new LogFieldState(_ => Task.FromResult<CaptureParseDto?>(Answer("Review")));
        await state.SetAsync("Review the retry budget");
        state.Pick(EntryKind.Shipped);

        await state.SetAsync("   ");

        Assert.Null(state.Answer);
        Assert.Null(state.Picked);
        Assert.Equal(1, state.Parses);
    }

    [Fact]
    public async Task ALateAnswerForAnEarlierLineIsDropped()
    {
        // The first answer arrives after the second has been asked, which is what a slow parse does while a person keeps typing.
        var first = new TaskCompletionSource<CaptureParseDto?>();
        var second = new TaskCompletionSource<CaptureParseDto?>();
        var calls = 0;
        var state = new LogFieldState(_ => ++calls == 1 ? first.Task : second.Task);

        var firstSet = state.SetAsync("Review");
        var secondSet = state.SetAsync("Review the retry budget");
        second.SetResult(Answer("Review"));
        await secondSet;
        first.SetResult(Answer("Shipped"));
        await firstSet;

        Assert.Equal("Review", state.Answer!.Chips[0].Value);
        Assert.Equal(1, state.Parses);
    }

    [Fact]
    public async Task AParserThatThrowsLeavesTheLineWithoutAnAnswerRatherThanAGuess()
    {
        var state = new LogFieldState(_ => throw new InvalidOperationException("the core did not answer"));

        await state.SetAsync("Review the retry budget");

        Assert.Null(state.Answer);
        Assert.Equal("Review the retry budget", state.Text);
    }
}
