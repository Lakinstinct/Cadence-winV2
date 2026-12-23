using System.Text.Json.Nodes;
using Cadence.Contracts;
using Cadence.Bridge;
using TaskStatus = Cadence.Contracts.TaskStatus;
using Xunit;

namespace Cadence.Tests;

public class BridgeTests
{
    private static string NewPipe() => "cadence-test-" + Guid.NewGuid().ToString("N");

    private static DayStateDto SampleDay() => new(
        new DateOnly(2026, 12, 19),
        DayKind.Workday,
        null,
        null,
        DateTimeOffset.Parse("2026-12-19T09:41:00+05:30"),
        null,
        new[]
        {
            new PlanTaskDto("01JBY0M8R2000000000000000A", new DateOnly(2026, 12, 19), 0, "Draft the ADR", Origin.SelfReported, TaskStatus.Open),
        },
        new DayRingDto(1, 0, 0, 0, new[] { TaskStatus.Open }),
        new StreakDto(4, new DateOnly(2026, 12, 18)),
        new DayStoryDto(DayState.InRhythm, "coral", "Right in your rhythm.", "8 items logged.", "8 items logged"));

    [Fact]
    public async Task AReadComesBackAsTheContractType()
    {
        var pipe = NewPipe();
        await using var core = new FakeCore(pipe, request =>
        {
            var id = request["id"]!.GetValue<string>();
            Assert.Equal("day.get", request["method"]!.GetValue<string>());
            Assert.Equal("2026-12-19", request["params"]!["date"]!.GetValue<string>());
            return Replies.Result(id, SampleDay());
        });
        await using var bridge = new CoreBridge(new BridgeOptions { PipeName = pipe });

        var result = await bridge.GetDayAsync(new DayRequest("req-1", new DateOnly(2026, 12, 19)));

        Assert.True(result.IsOk, result.ToString());
        var day = result.Value!;
        Assert.Equal(new DateOnly(2026, 12, 19), day.Date);
        Assert.Equal(DayKind.Workday, day.Kind);
        Assert.Equal(DayState.InRhythm, day.Story.State);
        Assert.Equal("coral", day.Story.World);
        Assert.Single(day.Tasks);
        Assert.Equal(Origin.SelfReported, day.Tasks[0].Origin);
        Assert.Equal(TaskStatus.Open, day.Ring.Beads[0]);
        Assert.Equal(4, day.Streak!.SealedWorkdays);
    }

    [Fact]
    public async Task TheCoresFailureKeepsItsKindAndItsWords()
    {
        var pipe = NewPipe();
        await using var core = new FakeCore(pipe, request =>
            Replies.Error(request["id"]!.GetValue<string>(), "busy", "Your log is busy right now.", "timeout waiting for the lock"));
        await using var bridge = new CoreBridge(new BridgeOptions { PipeName = pipe });

        var result = await bridge.GetDayAsync(new DayRequest("req-2"));

        Assert.False(result.IsOk);
        Assert.Equal(CadenceErrorKind.Busy, result.Error!.Kind);
        Assert.Equal("Your log is busy right now.", result.Error.Message);
        Assert.Equal("timeout waiting for the lock", result.Error.Detail);
    }

    [Theory]
    [InlineData("missing", CadenceErrorKind.Missing)]
    [InlineData("busy", CadenceErrorKind.Busy)]
    [InlineData("newer_schema", CadenceErrorKind.NewerSchema)]
    [InlineData("denied", CadenceErrorKind.Denied)]
    [InlineData("disk_full", CadenceErrorKind.DiskFull)]
    [InlineData("corrupt", CadenceErrorKind.Corrupt)]
    [InlineData("invalid", CadenceErrorKind.Invalid)]
    [InlineData("something_new", CadenceErrorKind.Other)]
    public async Task EveryKindSurvivesTheWire(string wire, CadenceErrorKind expected)
    {
        var pipe = NewPipe();
        await using var core = new FakeCore(pipe, request => Replies.Error(request["id"]!.GetValue<string>(), wire, "refused"));
        await using var bridge = new CoreBridge(new BridgeOptions { PipeName = pipe });

        var result = await bridge.GetDayAsync(new DayRequest("req-3"));

        Assert.False(result.IsOk);
        Assert.Equal(expected, result.Error!.Kind);
    }

    [Fact]
    public async Task NoCoreMeansAQuietFailureRatherThanAnException()
    {
        await using var bridge = new CoreBridge(new BridgeOptions { PipeName = NewPipe(), ConnectTimeout = TimeSpan.FromMilliseconds(200) });

        var result = await bridge.GetDayAsync(new DayRequest("req-4"));

        Assert.False(result.IsOk);
        Assert.Equal(CadenceErrorKind.Other, result.Error!.Kind);
        Assert.Equal("Cadence is not running.", result.Error.Message);
    }

    [Fact]
    public async Task ACallThatNeverAnswersTimesOutWithTheContractsWords()
    {
        var pipe = NewPipe();
        await using var core = new FakeCore(pipe, _ => null);
        await using var bridge = new CoreBridge(new BridgeOptions { PipeName = pipe });

        var started = DateTimeOffset.UtcNow;
        var result = await bridge.GetDayAsync(new DayRequest("req-5"));
        var elapsed = DateTimeOffset.UtcNow - started;

        Assert.False(result.IsOk);
        Assert.Equal(CadenceErrorKind.Busy, result.Error!.Kind);
        Assert.Equal("That took too long.", result.Error.Message);
        Assert.Equal("timeout: day.get", result.Error.Detail);
        Assert.InRange(elapsed.TotalSeconds, 4.0, 12.0);
    }

    [Fact]
    public async Task CancellingByIdEndsTheCallAndTellsTheCore()
    {
        var pipe = NewPipe();
        await using var core = new FakeCore(pipe, _ => null);
        await using var bridge = new CoreBridge(new BridgeOptions { PipeName = pipe });

        var call = bridge.GetDayAsync(new DayRequest("req-6"));
        await Task.Delay(150);
        bridge.Cancel("req-6");
        var result = await call;

        Assert.False(result.IsOk);
        Assert.Equal("Cancelled.", result.Error!.Message);
        Assert.True(await core.WaitForMethodAsync("$/cancel", TimeSpan.FromSeconds(5)), "the core was never told to cancel");
    }

    [Fact]
    public async Task AWritesResultThatIsNotAnObjectStillComesBack()
    {
        var pipe = NewPipe();
        await using var core = new FakeCore(pipe, request => Replies.Result(request["id"]!.GetValue<string>(), new { ok = true }));
        await using var bridge = new CoreBridge(new BridgeOptions { PipeName = pipe });

        var result = await bridge.RecordPresenceSampleAsync(new PresenceSampleRequest("req-7", DateTimeOffset.UtcNow, 3, false));

        Assert.True(result.IsOk, result.ToString());
        Assert.Equal(Unit.Value, result.Value);
    }

    [Fact]
    public async Task TwoCallsInFlightAreMatchedToTheirOwnReplies()
    {
        var pipe = NewPipe();
        await using var core = new FakeCore(pipe, request =>
        {
            var id = request["id"]!.GetValue<string>();
            var date = request["params"]?["date"]?.GetValue<string>() ?? "2026-12-19";
            return Replies.Result(id, SampleDay() with { Date = DateOnly.Parse(date) });
        });
        await using var bridge = new CoreBridge(new BridgeOptions { PipeName = pipe });

        var first = bridge.GetDayAsync(new DayRequest("req-8", new DateOnly(2026, 12, 1)));
        var second = bridge.GetDayAsync(new DayRequest("req-9", new DateOnly(2026, 12, 2)));
        var results = await Task.WhenAll(first, second);

        Assert.Equal(new DateOnly(2026, 12, 1), results[0].Value!.Date);
        Assert.Equal(new DateOnly(2026, 12, 2), results[1].Value!.Date);
    }

    [Fact]
    public async Task ADuplicateRequestIdIsRefusedRatherThanConfused()
    {
        var pipe = NewPipe();
        await using var core = new FakeCore(pipe, _ => null);
        await using var bridge = new CoreBridge(new BridgeOptions { PipeName = pipe });

        var first = bridge.GetDayAsync(new DayRequest("same-id"));
        await Task.Delay(100);
        var second = await bridge.GetDayAsync(new DayRequest("same-id"));

        Assert.False(second.IsOk);
        Assert.Equal(CadenceErrorKind.Invalid, second.Error!.Kind);
        bridge.Cancel("same-id");
        await first;
    }

    [Fact]
    public async Task TheChangeStreamDeliversTheLastStateAfterABurst()
    {
        var pipe = NewPipe();
        await using var core = new FakeCore(pipe, request =>
        {
            var id = request["id"]?.GetValue<string>();
            return id is null ? null : Replies.Result(id, SampleDay());
        });
        await using var bridge = new CoreBridge(new BridgeOptions { PipeName = pipe });

        var seen = new List<ChangeEvent>();
        using var stop = new CancellationTokenSource();
        var reader = Task.Run(async () =>
        {
            await foreach (var change in bridge.WatchChangesAsync(stop.Token))
            {
                lock (seen) seen.Add(change);
                if (seen.Count >= 1 && change.Seq == 3) break;
            }
        });

        await Task.Delay(200);
        for (var seq = 1; seq <= 3; seq++)
        {
            await core.NotifyAsync(new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["method"] = "store.changed",
                ["params"] = new JsonObject { ["seq"] = seq, ["at"] = DateTimeOffset.UtcNow.ToString("O") },
            });
        }
        // The deadline is generous on purpose. What this test asserts is that the last state arrives and that nothing but
        // a store change comes down the stream - not how fast. Three seconds was enough on an idle machine and not enough
        // on a busy one, which made a green night go red for no reason and taught everyone to ignore red. The reader stops
        // as soon as it sees seq 3, so a wide deadline costs nothing when the machine is quiet.
        await Task.WhenAny(reader, Task.Delay(TimeSpan.FromSeconds(20)));
        stop.Cancel();

        lock (seen)
        {
            Assert.NotEmpty(seen);
            Assert.Equal(3, seen[^1].Seq);
            Assert.All(seen, change => Assert.Equal(ChangeType.StoreChanged, change.Type));
        }
    }
}
