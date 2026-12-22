using Cadence.Platform;
using Xunit;

namespace Cadence.Tests;

/// <summary>
/// The Start-menu shortcut the notification identity lives on. Only the guards can be tested off Windows - the shortcut
/// itself is the shell's - and they are tested because they are what runs on a machine where the write cannot happen: the
/// answer has to be a reason, never an exception at startup.
/// </summary>
public sealed class StartMenuShortcutTests
{
    [Fact]
    public void WithNothingToPointAtItSaysSoRatherThanThrowing()
    {
        var result = StartMenuShortcut.Ensure("", AppIdentity.NotificationAppUserModelId);
        Assert.False(result.Ok);
        Assert.Contains("no executable", result.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void WithNoIdentityItSaysSo()
    {
        var result = StartMenuShortcut.Ensure("/some/where/Cadence", "");
        Assert.False(result.Ok);
        Assert.Contains("no application user model id", result.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void OffWindowsItIsUnsupportedRatherThanAFailure()
    {
        if (OperatingSystem.IsWindows()) return;
        var result = StartMenuShortcut.Ensure("/some/where/Cadence", AppIdentity.NotificationAppUserModelId);
        Assert.False(result.Ok);
        Assert.True(result.AlreadyThere);
        Assert.Contains("not available on this platform", result.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void TheIdentityIsOneStringAndIsNotTheDisplayName()
    {
        Assert.Equal("Cadence.App", AppIdentity.NotificationAppUserModelId);
        Assert.NotEqual(AppIdentity.DisplayName, AppIdentity.NotificationAppUserModelId);
    }
}
