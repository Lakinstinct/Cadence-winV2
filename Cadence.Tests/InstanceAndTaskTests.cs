using Cadence.Platform;
using Xunit;

namespace Cadence.Tests;

public class InstanceAndTaskTests
{
    [Fact]
    public void TheFirstLaunchHoldsTheSessionAndASecondDoesNot()
    {
        using var home = new TestHome();
        home.Folders.Ensure();

        using var first = SingleInstance.Acquire(home.Folders);
        using var second = SingleInstance.Acquire(home.Folders);

        Assert.True(first.IsFirst);
        Assert.False(second.IsFirst);
        Assert.Equal(first.LockPath, second.LockPath);
    }

    [Fact]
    public void TheLockIsReleasedWhenTheFirstInstanceGoes()
    {
        using var home = new TestHome();
        home.Folders.Ensure();

        var first = SingleInstance.Acquire(home.Folders);
        Assert.True(first.IsFirst);
        first.Dispose();

        using var third = SingleInstance.Acquire(home.Folders);
        Assert.True(third.IsFirst);
    }

    [Fact]
    public void TheStartupTaskIsATaskSchedulerLogonTaskWithAnAbsolutePath()
    {
        var arguments = StartupTask.CreateArguments(@"C:\Users\a\AppData\Local\Cadence\Cadence.exe");
        Assert.Contains("/SC", arguments);
        Assert.Contains("ONLOGON", arguments);
        Assert.Contains("/TN", arguments);
        Assert.Contains(StartupTask.TaskName, arguments);
        Assert.Contains("\"C:\\Users\\a\\AppData\\Local\\Cadence\\Cadence.exe\"", arguments);
        Assert.DoesNotContain("/RU", arguments);
    }

    [Fact]
    public void ARelativePathIsRefusedBeforeAnythingIsRegistered()
    {
        var task = new StartupTask("Cadence.exe", (_, _) => (0, "should not run"));
        var result = task.Register();
        if (OperatingSystem.IsWindows())
        {
            Assert.False(result.Ok);
            Assert.Contains("absolute", result.Detail);
        }
        else
        {
            Assert.True(result.UnsupportedPlatform);
        }
    }

    [Fact]
    public void OnAPlatformWithoutTaskSchedulerTheAnswerSaysSo()
    {
        if (OperatingSystem.IsWindows()) return;
        var task = new StartupTask("/usr/bin/cadence");
        Assert.True(task.Query().UnsupportedPlatform);
        Assert.True(task.Remove().UnsupportedPlatform);
    }
}
