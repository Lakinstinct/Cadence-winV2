using Cadence.Contracts;
using Cadence.DesignSystem.Tempo;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Pins the pose table: the count, the names, the mapping from a day state, and the wire spelling. A pose that is dropped
/// or misnamed is a day that draws the wrong figure, and the reference images would catch it only after a render.
/// </summary>
public class TempoPoseTests
{
    [Fact]
    public void ThereAreFortyNinePosesAndEveryNameIsUsedOnce()
    {
        Assert.Equal(49, TempoPose.All.Count);
        Assert.Equal(49, TempoPose.All.Select(p => p.Name).Distinct().Count());
        Assert.Equal(49, Enum.GetValues<TempoPose.PoseName>().Length);
    }

    [Fact]
    public void EveryDayStateHasAPose()
    {
        foreach (var state in Enum.GetValues<DayState>())
        {
            var pose = TempoPose.Named(TempoPose.ForDayState(state));
            Assert.Contains(pose, TempoPose.All);
        }
    }

    [Fact]
    public void TheWireSpellingReadsBack()
    {
        // The core sends the Mac's raw value, which runs two words together for this one pose.
        Assert.Equal(TempoPose.PoseName.TwoMugs, TempoPose.FromWire("twomugs")!.Name);
        Assert.Equal(TempoPose.PoseName.Sleep, TempoPose.FromWire("sleep")!.Name);
        Assert.Null(TempoPose.FromWire("no-such-pose"));
    }

    [Fact]
    public void APoseCarriesTheNumbersThePrototypeGaveIt()
    {
        var hello = TempoPose.Named(TempoPose.PoseName.Hello);
        Assert.Equal(62, hello.Left.Shoulder);
        Assert.Equal(-112, hello.Left.Elbow);
        Assert.Equal(150, hello.Right.Shoulder);
        Assert.Equal(520, hello.Period);
        Assert.Equal(TempoPose.EyesKind.Happy, hello.Eyes);

        var sync = TempoPose.Named(TempoPose.PoseName.Sync);
        Assert.True(sync.Left.Front);
        Assert.Equal(TempoPose.Prop.Hourglass, sync.Front);
        Assert.Equal(TempoPose.WaterSurface.Dotted, sync.Surface);

        var worried = TempoPose.Named(TempoPose.PoseName.Worried);
        Assert.Null(worried.Period);
        Assert.Equal(TempoPose.BadgeKind.Bang, worried.Badge);
    }

    [Fact]
    public void TheFirstRunStepsAreInOrder()
    {
        Assert.Equal(
            [TempoPose.PoseName.Welcome, TempoPose.PoseName.Lock, TempoPose.PoseName.Plug,
             TempoPose.PoseName.Laptop, TempoPose.PoseName.Carry, TempoPose.PoseName.Raise],
            TempoPose.Onboarding);
    }
}
