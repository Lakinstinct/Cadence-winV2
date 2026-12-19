using System.Text.Json.Nodes;
using Cadence.Contracts;
using Cadence.Bridge;
using TaskStatus = Cadence.Contracts.TaskStatus;
using Xunit;

namespace Cadence.Tests;

public class WireTests
{
    [Fact]
    public void EnumsTravelAsTheStoresOwnSpelling()
    {
        var json = Wire.ToJson(new { kind = EntryKind.PrMerged, origin = Origin.SelfReported, status = EntryStatus.Proposed, family = Family.Ai });
        var node = JsonNode.Parse(json)!;
        Assert.Equal("pr_merged", node["kind"]!.GetValue<string>());
        Assert.Equal("self_reported", node["origin"]!.GetValue<string>());
        Assert.Equal("proposed", node["status"]!.GetValue<string>());
        Assert.Equal("ai", node["family"]!.GetValue<string>());
    }

    [Fact]
    public void ADaySurvivesARoundTripThroughTheWire()
    {
        var day = new DayStateDto(
            new DateOnly(2026, 10, 29),
            DayKind.LeavePlanned,
            "Planned leave",
            new OnCallRangeDto(DateTimeOffset.Parse("2026-10-29T00:00:00+05:30"), DateTimeOffset.Parse("2026-10-30T00:00:00+05:30")),
            null,
            DateTimeOffset.Parse("2026-10-29T18:12:00+05:30"),
            Array.Empty<PlanTaskDto>(),
            new DayRingDto(0, 0, 0, 0, Array.Empty<TaskStatus>()),
            null,
            new DayStoryDto(DayState.Leave, "sky", "You are on leave.", "Nothing is expected today.", "On leave"));

        var back = Wire.FromJson<DayStateDto>(Wire.ToJson(day));

        Assert.Equal(day.Date, back.Date);
        Assert.Equal(DayKind.LeavePlanned, back.Kind);
        Assert.Equal("Planned leave", back.KindLabel);
        Assert.Equal(day.OnCall, back.OnCall);
        Assert.Equal(day.SealedAt, back.SealedAt);
        Assert.Equal(DayState.Leave, back.Story.State);
        Assert.Null(back.Streak);
    }

    [Fact]
    public void AnEntryCarriesEveryFieldTheLogShows()
    {
        var entry = new EntryDto(
            "01JBY0M8R2000000000000000B",
            new DateOnly(2026, 10, 28),
            EntryKind.PrMerged,
            Family.Delivery,
            "Ship retry budget for capture path",
            DateTimeOffset.Parse("2026-10-28T15:12:40+05:30"),
            184,
            1,
            new TicketDto("ACME-482901", false),
            new[] { new LinkDto("https://git.example.com/acme/ledger-core/pull/405", "PR #405") },
            new[] { "retry" },
            Origin.Collected,
            "github",
            "github:PR_kwDOAbc123:merged",
            EntryStatus.Accepted,
            false,
            false,
            ExportPolicy.TitlesAndKeys,
            "a note");

        var node = JsonNode.Parse(Wire.ToJson(entry))!;
        Assert.Equal("source_ref", node.AsObject().Select(pair => pair.Key).FirstOrDefault(key => key == "source_ref"));
        Assert.Equal("export_policy", node.AsObject().Select(pair => pair.Key).FirstOrDefault(key => key == "export_policy"));

        var back = Wire.FromJson<EntryDto>(Wire.ToJson(entry));
        Assert.Equal(entry.Id, back.Id);
        Assert.Equal(entry.Day, back.Day);
        Assert.Equal(entry.Kind, back.Kind);
        Assert.Equal(entry.Family, back.Family);
        Assert.Equal(entry.Title, back.Title);
        Assert.Equal(entry.OccurredAt, back.OccurredAt);
        Assert.Equal(entry.DurationSeconds, back.DurationSeconds);
        Assert.Equal(entry.Quantity, back.Quantity);
        Assert.Equal(entry.Ticket, back.Ticket);
        Assert.Equal(entry.Links.Count, back.Links.Count);
        Assert.Equal(entry.Links[0].Url, back.Links[0].Url);
        Assert.Equal(entry.Links[0].Title, back.Links[0].Title);
        Assert.Equal(entry.Tags, back.Tags);
        Assert.Equal(entry.Origin, back.Origin);
        Assert.Equal(entry.Source, back.Source);
        Assert.Equal(entry.SourceRef, back.SourceRef);
        Assert.Equal(entry.Status, back.Status);
        Assert.Equal(entry.Backfilled, back.Backfilled);
        Assert.Equal(entry.AfterSeal, back.AfterSeal);
        Assert.Equal(entry.ExportPolicy, back.ExportPolicy);
        Assert.Equal(entry.Note, back.Note);
    }

    [Fact]
    public void AnErrorObjectBecomesTheContractsFailure()
    {
        var node = JsonNode.Parse("""
            {"code":-32000,"message":"Your log is busy right now.","data":{"kind":"busy","detail":"lock"}}
            """)!;
        var error = Wire.ToError(node, "day.get");
        Assert.Equal(CadenceErrorKind.Busy, error.Kind);
        Assert.Equal("Your log is busy right now.", error.Message);
        Assert.Equal("lock", error.Detail);
    }

    [Fact]
    public void AnErrorWithNoKindIsOtherRatherThanAGuess()
    {
        var node = JsonNode.Parse("""{"code":-32601,"message":"no such method"}""")!;
        var error = Wire.ToError(node, "day.get");
        Assert.Equal(CadenceErrorKind.Other, error.Kind);
        Assert.Equal("no such method", error.Message);
    }

    [Fact]
    public void TheKindNamesMatchTheStoresSpelling()
    {
        Assert.Equal("newer_schema", Wire.KindName(CadenceErrorKind.NewerSchema));
        Assert.Equal("disk_full", Wire.KindName(CadenceErrorKind.DiskFull));
        Assert.Equal("other", Wire.KindName(CadenceErrorKind.Other));
    }
}
