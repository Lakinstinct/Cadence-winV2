using Cadence.DesignSystem.FirstRun;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// First run as a flow, pinned against the Mac's <c>FirstRunModel</c>: six steps, three of them skippable, and finishing at
/// the end of the last one.
/// </summary>
public sealed class FirstRunFlowTests
{
    [Fact]
    public void ThereAreSixStepsInTheMacsOrder()
    {
        Assert.Equal(
            ["Welcome", "Your data", "GitHub", "Claude Code", "History", "Permissions"],
            FirstRunFlow.Steps.Select(FirstRunFlow.Title));
    }

    [Fact]
    public void OnlyGitHubClaudeCodeAndHistoryCanBeSkipped()
    {
        Assert.Equal(
            [FirstRunStep.GitHub, FirstRunStep.ClaudeCode, FirstRunStep.History],
            FirstRunFlow.Steps.Where(FirstRunFlow.IsSkippable));
    }

    [Fact]
    public void EachStepHasItsOwnPoseFromTheCoresVocabulary()
    {
        Assert.Equal("welcome", FirstRunFlow.Pose(FirstRunStep.Welcome));
        Assert.Equal("lock", FirstRunFlow.Pose(FirstRunStep.YourData));
        Assert.Equal("plug", FirstRunFlow.Pose(FirstRunStep.GitHub));
        Assert.Equal("laptop", FirstRunFlow.Pose(FirstRunStep.ClaudeCode));
        Assert.Equal("carry", FirstRunFlow.Pose(FirstRunStep.History));
        Assert.Equal("raise", FirstRunFlow.Pose(FirstRunStep.Permissions));
    }

    [Fact]
    public void TheProgressCountsFromOne()
    {
        var flow = new FirstRunFlow();
        Assert.Equal("Step 1 of 6", flow.Progress);
        flow.Next();
        flow.Next();
        Assert.Equal("Step 3 of 6", flow.Progress);
    }

    [Fact]
    public void SkippingRecordsTheStepAndMovesOn()
    {
        var flow = new FirstRunFlow(FirstRunStep.GitHub);
        flow.Skip();

        Assert.Equal([FirstRunStep.GitHub], flow.Skipped);
        Assert.Equal(FirstRunStep.ClaudeCode, flow.Step);
    }

    [Fact]
    public void AStepThatIsNotSkippableStaysWhereItIs()
    {
        var flow = new FirstRunFlow(FirstRunStep.YourData);
        flow.Skip();

        Assert.Equal(FirstRunStep.YourData, flow.Step);
        Assert.Empty(flow.Skipped);
    }

    [Fact]
    public void GoingBackFromTheFirstStepDoesNothing()
    {
        var flow = new FirstRunFlow();
        flow.Back();
        Assert.Equal(FirstRunStep.Welcome, flow.Step);
    }

    [Fact]
    public void NextFromTheLastStepFinishesAndFinishingTwiceIsFinishingOnce()
    {
        var flow = new FirstRunFlow(FirstRunStep.Permissions);
        Assert.False(flow.Finished);

        flow.Next();
        Assert.True(flow.Finished);

        flow.Next();
        Assert.True(flow.Finished);
    }

    [Fact]
    public void TheTwoCommandsAreTheMacsAndTheImportNeedsAMap()
    {
        var flow = new FirstRunFlow();
        Assert.Equal("cadence setup claude-code --apply", flow.Command(FirstRunStep.ClaudeCode, null));
        Assert.Null(flow.Command(FirstRunStep.History, null));
        Assert.Equal(
            "cadence import genai ~/Downloads/october-usage.csv --map maps/october.json --dry-run",
            flow.Command(FirstRunStep.History, "october.json"));
        Assert.Null(flow.Command(FirstRunStep.Welcome, "october.json"));
    }
}
