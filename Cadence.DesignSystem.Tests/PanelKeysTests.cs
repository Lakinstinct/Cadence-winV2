using Cadence.Contracts;
using Cadence.DesignSystem.Panel;
using Xunit;
using TaskStatus = Cadence.Contracts.TaskStatus;

namespace Cadence.DesignSystem.Tests;

/// <summary>The panel's row keys: which rows the keyboard reaches, and where up and down go.</summary>
public sealed class PanelKeysTests
{
    private static readonly DateOnly Day = new(2026, 10, 30);

    private static PanelContent Content(bool logEnabled = true, int planned = 8, bool held = false)
    {
        var tasks = new List<PlanTaskDto>();
        for (var index = 0; index < planned; index++)
            tasks.Add(new PlanTaskDto($"t{index}", Day, index, $"Task {index}", Origin.SelfReported, TaskStatus.Open));

        var input = new PanelInput
        {
            Date = Day,
            Story = new DayStoryDto(DayState.InRhythm, "butter", "Right in your rhythm.", "You have merged 3.", "Steady."),
            Plan = tasks,
            Held = held ? "t0" : null,
        };

        if (!logEnabled)
        {
            input.Story = new DayStoryDto(DayState.StoreProblem, "butter", "The log will not open.", "Nothing can be saved.", "Trouble.");
        }

        return new PanelContent(input);
    }

    [Fact]
    public void EveryRowThatCanBePressedIsATargetAndTheMoreLineFollows()
    {
        var content = Content(planned: 8);
        var targets = PanelKeys.Targets(content);

        // Six rows are shown and eight are planned, so the six and then "2 more in Today".
        Assert.Equal(7, targets.Count);
        Assert.Equal(PanelFocus.Row("t0"), targets[0]);
        Assert.Equal(PanelFocus.Row("t5"), targets[5]);
        Assert.Equal(PanelFocus.More, targets[6]);
    }

    [Fact]
    public void DownStartsAtTheFirstRowAndUpComesBackToTheField()
    {
        var content = Content();

        Assert.Equal(PanelFocus.Row("t0"), PanelKeys.Move(PanelFocus.Log, 1, content));
        Assert.Equal(PanelFocus.Row("t1"), PanelKeys.Move(PanelFocus.Row("t0"), 1, content));
        Assert.Equal(PanelFocus.Row("t0"), PanelKeys.Move(PanelFocus.Row("t1"), -1, content));
        Assert.Equal(PanelFocus.Log, PanelKeys.Move(PanelFocus.Row("t0"), -1, content));
        // Up from the field has nowhere to come from.
        Assert.Equal(PanelFocus.Log, PanelKeys.Move(PanelFocus.Log, -1, content));
    }

    [Fact]
    public void TheListStopsAtItsEndsRatherThanWrapping()
    {
        var content = Content();
        Assert.Equal(PanelFocus.More, PanelKeys.Move(PanelFocus.More, 1, content));
        Assert.Equal(PanelFocus.Row("t5"), PanelKeys.Move(PanelFocus.More, -1, content));
    }

    [Fact]
    public void WithTheFieldOffUpFromTheFirstRowStaysWhereItIs()
    {
        var content = Content(logEnabled: false);
        Assert.Equal(PanelFocus.Row("t0"), PanelKeys.Move(PanelFocus.Row("t0"), -1, content));
    }

    [Fact]
    public void ASealedPlanHasNothingToReachAndTheKeysDoNothing()
    {
        var input = new PanelInput
        {
            Date = Day,
            Story = new DayStoryDto(DayState.Sealed, "butter", "Sealed.", "Five done.", "Done."),
            Plan = [new PlanTaskDto("t0", Day, 0, "Task", Origin.SelfReported, TaskStatus.Done)],
        };
        var content = new PanelContent(input);

        Assert.Empty(PanelKeys.Targets(content));
        Assert.Equal(PanelFocus.Log, PanelKeys.Move(PanelFocus.Log, 1, content));
    }
}
