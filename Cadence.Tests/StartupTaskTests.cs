using Cadence.Platform;
using Xunit;

namespace Cadence.Tests;

/// <summary>
/// The logon task behind the General pane's first switch. The point of these is that the switch changes what the machine
/// does, not only what a file says: turning it on creates the task and reads it back, turning it off removes it.
/// </summary>
public sealed class StartupTaskTests
{
    private sealed class Machine
    {
        public List<string> Commands { get; } = [];
        public bool Present { get; set; }

        public (int Code, string Output) Run(string file, string[] arguments)
        {
            Commands.Add(file + " " + string.Join(" ", arguments));
            switch (arguments[0])
            {
                case "/Create":
                    Present = true;
                    return (0, "SUCCESS");
                case "/Delete":
                    Present = false;
                    return (0, "SUCCESS");
                case "/Query":
                    return Present ? (0, "TaskName: Cadence") : (1, "ERROR: the task does not exist");
                default:
                    return (1, "unexpected");
            }
        }
    }

    private static StartupTask Task(Machine machine, Func<bool>? isWindows = null) =>
        new("/opt/cadence/Cadence.exe", machine.Run, isWindows ?? (() => true));

    [Fact]
    public void TurningItOnCreatesTheTaskAndReadsItBack()
    {
        var machine = new Machine();
        var result = Task(machine).Register();

        Assert.True(result.Ok);
        Assert.True(machine.Present);
        Assert.Equal("registered and read back", result.Detail);
        Assert.Contains("/Create", machine.Commands[0]);
        Assert.Contains("/SC ONLOGON", machine.Commands[0]);
        Assert.Contains("/TN Cadence", machine.Commands[0]);
        Assert.Contains("\"/opt/cadence/Cadence.exe\"", machine.Commands[0]);
        Assert.Contains("/Query", machine.Commands[1]);
    }

    [Fact]
    public void TurningItOffRemovesTheTask()
    {
        var machine = new Machine { Present = true };
        var result = Task(machine).Remove();

        Assert.True(result.Ok);
        Assert.False(machine.Present);
        Assert.Contains("/Delete /F /TN Cadence", machine.Commands[0]);
    }

    [Fact]
    public void ReadingItSaysWhetherTheTaskIsThere()
    {
        var machine = new Machine();
        Assert.False(Task(machine).Query().Ok);

        machine.Present = true;
        Assert.True(Task(machine).Query().Ok);
    }

    [Fact]
    public void ARelativePathIsRefusedBecauseALogonTaskWouldNotFindIt()
    {
        var machine = new Machine();
        var result = new StartupTask("Cadence.exe", machine.Run, () => true).Register();

        Assert.False(result.Ok);
        Assert.Contains("not absolute", result.Detail);
        Assert.Empty(machine.Commands);
    }

    [Fact]
    public void OffWindowsItSaysSoRatherThanPretending()
    {
        var machine = new Machine();
        var result = Task(machine, () => false).Register();

        Assert.False(result.Ok);
        Assert.True(result.UnsupportedPlatform);
        Assert.Empty(machine.Commands);
    }
}
