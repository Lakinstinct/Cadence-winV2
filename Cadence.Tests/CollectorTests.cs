using Cadence.Collectors;
using Xunit;

namespace Cadence.Tests;

public class CollectorTests
{
    private static readonly string[] Argv = { "/usr/bin/gh", "api", "graphql" };

    [Fact]
    public void TheDigestPinsTheNameTheArgvAndTheEnvironmentKeys()
    {
        var first = CollectorApproval.Digest("github", Argv, new[] { "GH_HOST", "PATH" });
        var again = CollectorApproval.Digest("github", Argv, new[] { "PATH", "GH_HOST" });
        Assert.Equal(first, again);
        Assert.Equal(64, first.Length);

        Assert.NotEqual(first, CollectorApproval.Digest("github", new[] { "/usr/bin/gh", "api", "graphql", "--verbose" }, new[] { "GH_HOST", "PATH" }));
        Assert.NotEqual(first, CollectorApproval.Digest("github", Argv, new[] { "GH_HOST", "PATH", "LANG" }));
        Assert.NotEqual(first, CollectorApproval.Digest("oncall", Argv, new[] { "GH_HOST", "PATH" }));
    }

    [Fact]
    public void AChangedCommandIsNoLongerCoveredByTheOldApproval()
    {
        var approved = CollectorApproval.Digest("github", Argv, new[] { "GH_HOST" });
        Assert.True(CollectorApproval.IsApproved(approved, "github", Argv, new[] { "GH_HOST" }));
        Assert.False(CollectorApproval.IsApproved(approved, "github", new[] { "/usr/bin/gh", "api", "user" }, new[] { "GH_HOST" }));
        Assert.False(CollectorApproval.IsApproved(string.Empty, "github", Argv, new[] { "GH_HOST" }));
    }

    [Theory]
    [InlineData("gh")]
    [InlineData("./gh")]
    [InlineData("")]
    public void ARelativeOrEmptyExecutableIsRefused(string executable)
    {
        Assert.NotNull(CollectorApproval.Validate("github", new[] { executable }));
    }

    [Theory]
    [InlineData("/bin/sh")]
    [InlineData("/usr/bin/pwsh.exe")]
    [InlineData("/bin/bash")]
    public void AShellIsRefusedBecauseItCouldGrowPastWhatWasApproved(string executable)
    {
        var refusal = CollectorApproval.Validate("x", new[] { executable, "-c", "gh api graphql" });
        Assert.NotNull(refusal);
        Assert.Contains("shell", refusal!.Reason);
    }

    [Fact]
    public void AWindowsShellPathIsRefusedOnEitherPlatform()
    {
        // On Windows it is refused for being a shell; on any other platform it is refused for not being an absolute
        // path there. Either way it never becomes a runnable collector.
        var refusal = CollectorApproval.Validate("x", new[] { @"C:\Windows\System32\cmd.exe", "/c", "gh api graphql" });
        Assert.NotNull(refusal);
        if (OperatingSystem.IsWindows()) Assert.Contains("shell", refusal!.Reason);
    }

    [Fact]
    public void AnOrdinaryCommandIsAccepted()
    {
        Assert.Null(CollectorApproval.Validate("github", new[] { "/usr/bin/gh", "api", "graphql" }));
        Assert.Null(CollectorApproval.Validate("oncall", new[] { "/bin/oncall.sh" }));
    }

    [Fact]
    public void ALineBreakInThePathIsRefused()
    {
        Assert.NotNull(CollectorApproval.Validate("x", new[] { "/usr/bin/gh\nrm -rf /" }));
    }
}
