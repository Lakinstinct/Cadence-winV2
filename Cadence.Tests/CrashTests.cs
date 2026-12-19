using Cadence.Diagnostics;
using Xunit;

namespace Cadence.Tests;

public class CrashTests
{
    [Fact]
    public void ACrashWritesAReportBesideTheLogAndSaysWhatHappened()
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Folders.Crashes);
        using var log = new RollingFileLogger(home.Folders.Log);
        var reporter = new CrashReporter(log, home.Folders.Crashes, () => "showing the panel");

        var path = reporter.Capture("test", new InvalidOperationException("the pipe closed"));

        Assert.NotNull(path);
        var text = File.ReadAllText(path!);
        Assert.Contains("source: test", text);
        Assert.Contains("context: showing the panel", text);
        Assert.Contains("InvalidOperationException: the pipe closed", text);
        Assert.Contains("Cadence crash report", text);
        Assert.Contains("crashed (test)", File.ReadAllText(home.Folders.Log));
    }

    [Fact]
    public void AReportNeverCarriesASecret()
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Folders.Crashes);
        using var log = new RollingFileLogger(home.Folders.Log);
        var reporter = new CrashReporter(log, home.Folders.Crashes);

        var path = reporter.Capture("test", new InvalidOperationException("Authorization: Bearer abcdef1234567890"));
        var text = File.ReadAllText(path!);

        Assert.DoesNotContain("abcdef1234567890", text);
        Assert.Contains("[redacted]", text);
    }
}
