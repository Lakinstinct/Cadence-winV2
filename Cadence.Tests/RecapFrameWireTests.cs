using System.Text.Json;
using System.Text.Json.Serialization;
using Cadence.Contracts;
using Xunit;

namespace Cadence.Tests;

/// <summary>
/// The recap frame's wire shape. The core sends snake_case and the bridge reads it with a snake_case policy, so a field
/// whose name disagrees with the core's key is silently null rather than an error - which is exactly how the headline and
/// the deep world went missing in the first place. These tests read the keys the core actually writes.
/// </summary>
public sealed class RecapFrameWireTests
{
    // The bridge's own options, not a copy of them: a copy would let the test pass while the real wire disagreed. The
    // core writes a level as "0.550", a string, and it is Wire's AllowReadingFromString that turns it back into a number.
    private static readonly JsonSerializerOptions Wire = Cadence.Bridge.Wire.Options;

    [Fact]
    public void AFrameCarriesItsHeadlineParagraphGroundAndTiles()
    {
        const string json = """
        {
          "index": 2,
          "caption": "Week 43, 19 to 23 Oct",
          "text": "78% of your plan got done. 14 of 18 tasks.",
          "headline": "78% of your plan got done.",
          "paragraph": "14 of 18 tasks.",
          "pose": "tada",
          "level": "0.550",
          "deep": { "name": "butter", "background": "#FFC53D", "ink": "#1B1500" },
          "delivered": [ { "title": "Ship the recap", "self_started": true } ],
          "tiles": [ { "label": "merged", "count": 4, "style": "solid", "outlined": false, "family": null } ]
        }
        """;

        var frame = JsonSerializer.Deserialize<RecapFrameDto>(json, Wire)!;

        Assert.Equal(2, frame.Index);
        Assert.Equal("Week 43, 19 to 23 Oct", frame.Caption);
        Assert.Equal("78% of your plan got done.", frame.Headline);
        Assert.Equal("14 of 18 tasks.", frame.Paragraph);
        Assert.Equal("78% of your plan got done. 14 of 18 tasks.", frame.Text);
        Assert.Equal("tada", frame.Pose);
        Assert.Equal(0.55, frame.Level);
        Assert.NotNull(frame.Deep);
        Assert.Equal("butter", frame.Deep!.Name);
        Assert.Equal("#FFC53D", frame.Deep.Background);
        Assert.Equal("#1B1500", frame.Deep.Ink);
        Assert.NotNull(frame.Delivered);
        Assert.Equal("Ship the recap", frame.Delivered![0].Title);
        Assert.True(frame.Delivered[0].SelfStarted);
        Assert.NotNull(frame.Tiles);
        Assert.Equal("merged", frame.Tiles![0].Label);
        Assert.Equal(4, frame.Tiles[0].Count);
        Assert.Equal("solid", frame.Tiles[0].Style);
        Assert.False(frame.Tiles[0].Outlined);
    }

    [Fact]
    public void AFramesNewFieldsAreOptionalSoOlderFramesStillRead()
    {
        const string json = """
        { "index": 0, "caption": "Week 42", "text": "One line.", "pose": "read" }
        """;

        var frame = JsonSerializer.Deserialize<RecapFrameDto>(json, Wire)!;

        Assert.Equal("One line.", frame.Text);
        Assert.Null(frame.Headline);
        Assert.Null(frame.Paragraph);
        Assert.Null(frame.Deep);
        Assert.Null(frame.Delivered);
        Assert.Null(frame.Tiles);
    }
}
