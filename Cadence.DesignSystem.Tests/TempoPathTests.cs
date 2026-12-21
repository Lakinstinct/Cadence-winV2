using Cadence.DesignSystem.Tempo;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Pins the path parser against the shapes the prototype's path data actually uses: absolute and relative moves, packed
/// numbers with no separator, a second pair after a move becoming a line, and an arc landing on its own endpoint.
/// </summary>
public class TempoPathTests
{
    [Fact]
    public void AMoveThenALineIsAMoveAndALine()
    {
        var segments = TempoPath.Parse("M0 0 L10 4");
        Assert.Equal(2, segments.Count);
        Assert.Equal(new TempoSegment.Move(0, 0), segments[0]);
        Assert.Equal(new TempoSegment.Line(10, 4), segments[1]);
    }

    [Fact]
    public void FurtherPairsAfterAMoveAreLines()
    {
        var segments = TempoPath.Parse("M0 0 10 0 10 10");
        Assert.Equal(3, segments.Count);
        Assert.IsType<TempoSegment.Move>(segments[0]);
        Assert.Equal(new TempoSegment.Line(10, 0), segments[1]);
        Assert.Equal(new TempoSegment.Line(10, 10), segments[2]);
    }

    [Fact]
    public void PackedNumbersAreTwoNumbers()
    {
        // "5.6.6" is 5.6 and .6; "4-5.5" is 4 and -5.5.
        var segments = TempoPath.Parse("M5.6.6L4-5.5");
        Assert.Equal(new TempoSegment.Move(5.6, 0.6), segments[0]);
        Assert.Equal(new TempoSegment.Line(4, -5.5), segments[1]);
    }

    [Fact]
    public void ARelativeMoveIsRelativeToWhereThePathIs()
    {
        var segments = TempoPath.Parse("M10 10 l5 0 v5 h-5 z");
        Assert.Equal(new TempoSegment.Move(10, 10), segments[0]);
        Assert.Equal(new TempoSegment.Line(15, 10), segments[1]);
        Assert.Equal(new TempoSegment.Line(15, 15), segments[2]);
        Assert.Equal(new TempoSegment.Line(10, 15), segments[3]);
        Assert.IsType<TempoSegment.Close>(segments[4]);
    }

    [Fact]
    public void AnArcEndsOnItsEndpointAndIsDrawnAsCubics()
    {
        var segments = TempoPath.Parse("M0 0 A10 10 0 0 1 20 0");
        Assert.True(segments.Count >= 2);
        var last = segments[^1];
        var end = last switch
        {
            TempoSegment.Cubic c => (c.X, c.Y),
            TempoSegment.Line l => (l.X, l.Y),
            _ => throw new Xunit.Sdk.XunitException($"an arc ended in {last.GetType().Name}"),
        };
        Assert.Equal(20, end.X, 6);
        Assert.Equal(0, end.Y, 6);
    }

    [Fact]
    public void AnUnknownCommandEndsThePathWhereItStands()
    {
        var segments = TempoPath.Parse("M0 0 L1 1 X9 9 L5 5");
        Assert.Equal(2, segments.Count);
    }
}
