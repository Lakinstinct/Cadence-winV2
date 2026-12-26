using System.Text.Json.Nodes;
using Cadence.Bridge;
using Cadence.Contracts;
using TaskStatus = Cadence.Contracts.TaskStatus;
using Xunit;

namespace Cadence.Tests;

/// <summary>
/// F-099: the shell starts its own core when nothing is listening, and ends it when it goes.
///
/// What is proved here is the decision, not the process: when a core is started, with which arguments, that it is started once rather than once
/// per call, that a core which has died is started again, and that it is ended with the bridge. The shipped launcher is a real
/// <see cref="System.Diagnostics.Process"/>; a test that started one would need a built core beside it and would measure the toolchain rather than
/// the rule.
/// </summary>
public class CoreLauncherTests
{
    private static string NewPipe() => "cadence-test-" + Guid.NewGuid().ToString("N");

    /// <summary>The smallest day the bridge will accept, so a call can be made and the connection is what is being tested.</summary>
    private static DayStateDto SampleDay() => new(
        new DateOnly(2026, 12, 19),
        DayKind.Workday,
        null,
        null,
        DateTimeOffset.Parse("2026-12-19T09:41:00+05:30"),
        null,
        Array.Empty<PlanTaskDto>(),
        new DayRingDto(0, 0, 0, 0, Array.Empty<TaskStatus>()),
        null,
        new DayStoryDto(DayState.InRhythm, "coral", "Right in your rhythm.", "8 items logged.", "8 items logged"));

    private sealed class RecordingLauncher : ICoreLauncher
    {
        private readonly Action<string, IReadOnlyList<string>, int>? _onStart;

        public RecordingLauncher(Action<string, IReadOnlyList<string>, int>? onStart = null) => _onStart = onStart;

        public List<(string Executable, string[] Arguments)> Starts { get; } = new();

        public List<RecordingCore> Cores { get; } = new();

        public ICoreProcess Start(string executable, IReadOnlyList<string> arguments)
        {
            Starts.Add((executable, arguments.ToArray()));
            var core = new RecordingCore();
            Cores.Add(core);
            _onStart?.Invoke(executable, arguments, Starts.Count);
            return core;
        }
    }

    private sealed class RecordingCore : ICoreProcess
    {
        public bool HasExited { get; set; }

        public bool Disposed { get; private set; }

        public void Dispose() => Disposed = true;
    }

    /// <summary>A launcher whose core will not start, the way a missing runtime library or a refused folder looks to Process.Start.</summary>
    private sealed class LauncherThatCannotStart : ICoreLauncher
    {
        public ICoreProcess Start(string executable, IReadOnlyList<string> arguments) =>
            throw new InvalidOperationException("the image could not be loaded");
    }

    private static Task<CadenceResult<DayStateDto>> Ask(CoreBridge bridge) =>
        bridge.GetDayAsync(new DayRequest("req-1", new DateOnly(2026, 12, 19)));

    [Fact]
    public async Task NothingListeningStartsTheCoreWithItsPipeAndConnectsToIt()
    {
        var pipe = NewPipe();
        FakeCore? core = null;
        var launcher = new RecordingLauncher((_, _, _) =>
        {
            // The core the launcher "starts" answers on the pipe it was told about, which is the whole point of appending the pipe name: a core
            // started without it would listen somewhere the shell never looks. The flag in front of it is the core's own option - its parser
            // declares --pipe, and a bare name would be refused there - which is the half a fake core cannot check and the shell job's probe of the
            // real binary does.
            core = new FakeCore(pipe, request => Replies.Result(request["id"]!.GetValue<string>(), SampleDay()));
        });

        await using var bridge = new CoreBridge(new BridgeOptions
        {
            PipeName = pipe,
            ConnectTimeout = TimeSpan.FromMilliseconds(500),
            CoreExecutable = @"C:\Cadence\cadence-core.exe",
            Launcher = launcher,
        });

        var result = await Ask(bridge);

        Assert.True(result.IsOk, result.ToString());
        Assert.True(bridge.IsCoreRunning, "the bridge did not stay connected to the core it started");
        var start = Assert.Single(launcher.Starts);
        Assert.Equal(@"C:\Cadence\cadence-core.exe", start.Executable);
        Assert.Equal(new[] { "bridge", "--pipe", pipe }, start.Arguments);
        if (core is not null) await core.DisposeAsync();
    }

    [Fact]
    public async Task WithoutACoreToStartTheBridgeOnlyConnects()
    {
        var launcher = new RecordingLauncher();
        await using var bridge = new CoreBridge(new BridgeOptions
        {
            PipeName = NewPipe(),
            ConnectTimeout = TimeSpan.FromMilliseconds(300),
            Launcher = launcher,
        });

        var result = await Ask(bridge);

        Assert.False(result.IsOk);
        Assert.Empty(launcher.Starts);
    }

    [Fact]
    public async Task TheCoreIsStartedOnceAndEndedWithTheBridge()
    {
        var launcher = new RecordingLauncher();
        var bridge = new CoreBridge(new BridgeOptions
        {
            PipeName = NewPipe(),
            ConnectTimeout = TimeSpan.FromMilliseconds(300),
            CoreExecutable = @"C:\Cadence\cadence-core.exe",
            Launcher = launcher,
        });

        // Two failed attempts must not leave two cores behind: the second would hold the pipe the first is about to open, and on a real machine
        // it would be a second process on one store.
        Assert.False((await Ask(bridge)).IsOk);
        Assert.False((await Ask(bridge)).IsOk);
        Assert.Single(launcher.Starts);

        await bridge.DisposeAsync();
        Assert.True(Assert.Single(launcher.Cores).Disposed, "the bridge did not end the core it started");
    }

    /// <summary>
    /// F-099's other half, and the reason this test exists at all: the window says "the core is not running" when nothing answered, and for two
    /// runs the log said nothing about why. A launcher that throws is the case that matters - a missing runtime library on a machine with no
    /// Swift toolchain is exactly that - and the bridge now records it rather than dropping it.
    /// </summary>
    [Fact]
    public async Task ACoreThatCannotBeStartedSaysWhyInItsOwnWords()
    {
        var notes = new List<string>();
        await using var bridge = new CoreBridge(new BridgeOptions
        {
            PipeName = NewPipe(),
            ConnectTimeout = TimeSpan.FromMilliseconds(300),
            CoreExecutable = @"C:\Cadence\cadence-core.exe",
            Launcher = new LauncherThatCannotStart(),
            Note = note => notes.Add(note),
        });

        var result = await Ask(bridge);

        Assert.False(result.IsOk);
        var said = Assert.Single(notes);
        Assert.Contains("could not be started", said);
        Assert.Contains(@"C:\Cadence\cadence-core.exe", said);
        Assert.Contains("the image could not be loaded", said);
    }

    [Fact]
    public async Task ACoreThatDiedIsStartedAgain()
    {
        var launcher = new RecordingLauncher();
        var bridge = new CoreBridge(new BridgeOptions
        {
            PipeName = NewPipe(),
            ConnectTimeout = TimeSpan.FromMilliseconds(300),
            CoreExecutable = @"C:\Cadence\cadence-core.exe",
            Launcher = launcher,
        });

        Assert.False((await Ask(bridge)).IsOk);
        launcher.Cores[0].HasExited = true;
        Assert.False((await Ask(bridge)).IsOk);

        Assert.Equal(2, launcher.Starts.Count);
        await bridge.DisposeAsync();
    }
}
