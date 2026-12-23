using Cadence.Contracts;
using Cadence.DesignSystem.Sheets;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The three day-off reasons, and the states that are not one.</summary>
public sealed class DayOffTests
{
    [Fact]
    public void TheThreeReasonsDeclareTheThreeKinds()
    {
        Assert.Equal(DayKind.LeavePlanned, DayOff.KindOf(DayState.Leave));
        Assert.Equal(DayKind.LeaveUnplanned, DayOff.KindOf(DayState.Sick));
        Assert.Equal(DayKind.Holiday, DayOff.KindOf(DayState.Holiday));
    }

    [Fact]
    public void AStateThatIsNotADayOffReasonDeclaresNothing()
    {
        Assert.Null(DayOff.KindOf(DayState.Weekend));
        Assert.Null(DayOff.KindOf(DayState.InRhythm));
        Assert.Null(DayOff.KindOf(DayState.Sealed));
        Assert.Null(DayOff.KindOf(DayState.Morning));
        Assert.Null(DayOff.KindOf(DayState.StoreProblem));
    }
}
