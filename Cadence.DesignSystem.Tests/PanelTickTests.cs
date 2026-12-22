using Cadence.DesignSystem.Panel;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The tick that waits for Undo: four seconds, one at a time, and nothing lost when a second one comes.</summary>
public sealed class PanelTickTests
{
    private static readonly DateTimeOffset Start = new(2026, 10, 30, 9, 41, 0, TimeSpan.FromHours(5.5));

    [Fact]
    public void ATickWaitsFourSecondsAndIsThenWritten()
    {
        var tick = new PanelTick();
        Assert.Null(tick.Tick("t1", Start));
        Assert.True(tick.Waiting);
        Assert.Equal("t1", tick.Task);

        // Not yet: the window is the Mac's four seconds, to the millisecond.
        Assert.Null(tick.Due(Start.Add(PanelTick.Window) - TimeSpan.FromMilliseconds(1)));
        Assert.Equal("t1", tick.Task);

        Assert.Equal("t1", tick.Due(Start.Add(PanelTick.Window)));
        Assert.False(tick.Waiting);
        Assert.Null(tick.Due(Start.AddSeconds(30)));
    }

    [Fact]
    public void UndoTakesItBackAndNothingIsWritten()
    {
        var tick = new PanelTick();
        tick.Tick("t1", Start);
        tick.Undo();

        Assert.False(tick.Waiting);
        Assert.Null(tick.Due(Start.AddSeconds(30)));
        Assert.Null(tick.Take());
    }

    [Fact]
    public void TickingAnotherTaskHandsBackTheOneAlreadyWaiting()
    {
        var tick = new PanelTick();
        tick.Tick("t1", Start);
        Assert.Equal("t1", tick.Tick("t2", Start.AddSeconds(1)));
        Assert.Equal("t2", tick.Task);
        // The second tick starts its own window rather than inheriting the first one's.
        Assert.Null(tick.Due(Start.AddSeconds(4)));
        Assert.Equal("t2", tick.Due(Start.AddSeconds(5)));
    }

    [Fact]
    public void TickingTheSameTaskAgainChangesNothing()
    {
        var tick = new PanelTick();
        tick.Tick("t1", Start);
        Assert.Null(tick.Tick("t1", Start.AddSeconds(2)));
        // Its window still ends four seconds after the first tick, not after the repeat.
        Assert.Equal("t1", tick.Due(Start.AddSeconds(4)));
    }

    [Fact]
    public void TakeHandsTheTickOverForACallerThatWritesItItself()
    {
        var tick = new PanelTick();
        tick.Tick("t1", Start);
        Assert.Equal("t1", tick.Take());
        Assert.False(tick.Waiting);
        Assert.Null(tick.Due(Start.AddSeconds(10)));
    }
}
