using Cadence.Collectors;
using Xunit;

namespace Cadence.Tests;

public class CollectorTests
{
    /// <summary>
    /// The rule is "absolute on the platform the collector will run on", so the data has to be built for the platform
    /// running the test. Borrowing a Unix path on Windows tests the path rule instead of the rule the case is named for.
    /// </summary>
    private static string OnThisPlatform(string unix, string windows) => OperatingSystem.IsWindows() ? windows : unix;

    private static readonly string Gh = OnThisPlatform("/usr/bin/gh", @"C:\Program Files\GitHub CLI\gh.exe");
    private static readonly string Oncall = OnThisPlatform("/bin/oncall.sh", @"C:\Program Files\Cadence\oncall.exe");
    private static readonly string[] Argv = { Gh, "api", "graphql" };

    [Fact]
    public void TheDigestPinsTheNameTheArgvAndTheEnvironmentKeys()
    {
        var first = CollectorApproval.Digest("github", Argv, new[] { "GH_HOST", "PATH" });
        var again = CollectorApproval.Digest("github", Argv, new[] { "PATH", "GH_HOST" });
        Assert.Equal(first, again);
        Assert.Equal(64, first.Length);

        Assert.NotEqual(first, CollectorApproval.Digest("github", new[] { Gh, "api", "graphql", "--verbose" }, new[] { "GH_HOST", "PATH" }));
        Assert.NotEqual(first, CollectorApproval.Digest("github", Argv, new[] { "GH_HOST", "PATH", "LANG" }));
        Assert.NotEqual(first, CollectorApproval.Digest("oncall", Argv, new[] { "GH_HOST", "PATH" }));
    }

    [Fact]
    public void AChangedCommandIsNoLongerCoveredByTheOldApproval()
    {
        var approved = CollectorApproval.Digest("github", Argv, new[] { "GH_HOST" });
        Assert.True(CollectorApproval.IsApproved(approved, "github", Argv, new[] { "GH_HOST" }));
        Assert.False(CollectorApproval.IsApproved(approved, "github", new[] { Gh, "api", "user" }, new[] { "GH_HOST" }));
        Assert.False(CollectorApproval.IsApproved(string.Empty, "github", Argv, new[] { "GH_HOST" }));
    }

    [Theory]
    [InlineData("gh")]
    [InlineData("./gh")]
    public void ARelativeExecutableIsRefused(string executable)
    {
        var refusal = CollectorApproval.Validate("github", new[] { executable });
        Assert.NotNull(refusal);
        Assert.Contains("absolute path", refusal!.Reason);
    }

    [Fact]
    public void AnEmptyExecutableIsRefused()
    {
        var refusal = CollectorApproval.Validate("github", new[] { string.Empty });
        Assert.NotNull(refusal);
        Assert.Contains("empty", refusal!.Reason);
    }

    /// <summary>Three shell paths, each absolute on the machine running the test, so the shell rule is the one that answers.</summary>
    public static TheoryData<string> Shells => new()
    {
        OnThisPlatform("/bin/sh", @"C:\Windows\System32\cmd.exe"),
        OnThisPlatform("/usr/bin/pwsh.exe", @"C:\Program Files\PowerShell\7\pwsh.exe"),
        OnThisPlatform("/bin/bash", @"C:\Program Files\Git\bin\bash.exe"),
    };

    [Theory]
    [MemberData(nameof(Shells))]
    public void AShellIsRefusedBecauseItCouldGrowPastWhatWasApproved(string executable)
    {
        var refusal = CollectorApproval.Validate("x", new[] { executable, "-c", "gh api graphql" });
        Assert.NotNull(refusal);
        Assert.Contains("shell", refusal!.Reason);
    }

    [Fact]
    public void AWindowsShellPathIsRefusedWhereverItIsSeen()
    {
        // On Windows these paths are absolute, so the shell rule answers. On any other platform they are not absolute,
        // and the shell rule still answers first, because a shell is a shell whatever the path style. The runner found
        // the one that used to slip through: bash.exe was not in the list, because only the Unix spelling was.
        string[] shells =
        {
            @"C:\Program Files\Git\bin\bash.exe",
            @"C:\Program Files\Git\usr\bin\sh.exe",
            @"C:\Program Files\Git\usr\bin\zsh.exe",
            @"C:\Windows\System32\cmd.exe",
            @"C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe",
            @"C:\Program Files\PowerShell\7\pwsh.exe",
            @"C:\Windows\System32\wsl.exe",
        };
        foreach (var shell in shells)
        {
            var refusal = CollectorApproval.Validate("x", new[] { shell, "-c", "gh api graphql" });
            Assert.NotNull(refusal);
            Assert.Contains("shell", refusal!.Reason);
        }
    }

    [Fact]
    public void ANameThatMerelyContainsAShellNameIsNotAShell()
    {
        var refusal = CollectorApproval.Validate("x", new[] { @"C:\tools\shellcheck.exe" });
        if (OperatingSystem.IsWindows()) Assert.Null(refusal);
        else Assert.Contains("absolute path", refusal!.Reason);
    }

    [Fact]
    public void APathFromAnotherPlatformIsNotAcceptedHere()
    {
        // A path that is absolute somewhere else cannot be started here, so it is refused for not being absolute.
        var foreign = OnThisPlatform(@"C:\Windows\System32\notepad.exe", "/usr/bin/gh");
        var refusal = CollectorApproval.Validate("x", new[] { foreign });
        Assert.NotNull(refusal);
        Assert.Contains("absolute path", refusal!.Reason);
    }

    [Fact]
    public void AnOrdinaryCommandIsAccepted()
    {
        Assert.Null(CollectorApproval.Validate("github", new[] { Gh, "api", "graphql" }));
        Assert.Null(CollectorApproval.Validate("oncall", new[] { Oncall }));
    }

    [Fact]
    public void ALineBreakInThePathIsRefused()
    {
        var refusal = CollectorApproval.Validate("x", new[] { Gh + "\nrm -rf /" });
        Assert.NotNull(refusal);
        Assert.Contains("line break", refusal!.Reason);
    }
}
