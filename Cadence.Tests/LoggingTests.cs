using Cadence.Diagnostics;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Cadence.Tests;

public class LoggingTests
{
    [Fact]
    public void ALineIsOneRecordWithTheLevelAndTheCategory()
    {
        var at = DateTimeOffset.Parse("2026-12-19T14:05:09.123Z");
        var line = RollingFileLogger.Format(LogLevel.Warning, "cadence.bridge", "the core is not running", null, at);

        Assert.StartsWith("2026-12-19T14:05:09.123Z warn cadence.bridge: ", line);
        Assert.DoesNotContain("\n", line);
    }

    [Fact]
    public void AnExceptionKeepsItsTypeAndMessageOnTheSameLine()
    {
        var line = RollingFileLogger.Format(LogLevel.Error, "cadence", "failed", new InvalidOperationException("no pipe"), DateTimeOffset.UtcNow);
        Assert.Contains("InvalidOperationException: no pipe", line);
    }

    [Theory]
    [InlineData("Authorization: Bearer abcdef123456", "abcdef123456")]
    [InlineData("token ghp_abcdefghijklmnopqrstuvwxyz012345", "ghp_abcdefghijklmnopqrstuvwxyz012345")]
    [InlineData("commit 3f9ac21e77b01d4e3f9ac21e77b01d4e3f9ac21e", "3f9ac21e77b01d4e3f9ac21e77b01d4e3f9ac21e")]
    public void AnythingShapedLikeACredentialIsRedacted(string text, string secret)
    {
        Assert.DoesNotContain(secret, RollingFileLogger.Redact(text));
        Assert.Contains("[redacted]", RollingFileLogger.Redact(text));
    }

    [Fact]
    public void TheLogRotatesAtItsLimitAndKeepsTheNumberOfFilesAsked()
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Folders.Logs);
        var path = Path.Combine(home.Folders.Logs, "cadence.log");
        using var log = new RollingFileLogger(path, maxBytes: 4096, keep: 3);

        for (var index = 0; index < 400; index++)
            log.Write(LogLevel.Information, "test", $"line {index} with enough text to fill a line of the log file");

        Assert.True(File.Exists(path));
        Assert.True(File.Exists(path + ".1"));
        Assert.False(File.Exists(path + ".4"), "only three rotated files are kept");
        Assert.All(new[] { path, path + ".1" }, file => Assert.True(new FileInfo(file).Length <= 4096 + 512, file));
    }

    [Fact]
    public void TheLogCanBeReadWhileTheAppIsStillWritingIt()
    {
        using var home = new TestHome();
        using var log = new RollingFileLogger(home.Folders.Log);
        log.Write(LogLevel.Information, "test", "first line");

        // On Windows a writer that keeps the file open blocks an ordinary reader, so the file is closed between
        // records. This is the difference the crash test found on the runner and the reason it is checked here.
        var text = File.ReadAllText(home.Folders.Log);
        Assert.Contains("first line", text);
    }

    [Fact]
    public void TwoWritersOnTheSameFileBothLand()
    {
        using var home = new TestHome();
        using var first = new RollingFileLogger(home.Folders.Log);
        using var second = new RollingFileLogger(home.Folders.Log);

        for (var index = 0; index < 25; index++)
        {
            first.Write(LogLevel.Information, "first", $"first {index}");
            second.Write(LogLevel.Information, "second", $"second {index}");
        }

        var lines = File.ReadAllLines(home.Folders.Log);
        Assert.Equal(50, lines.Length);
        Assert.Contains(lines, line => line.Contains("first 24", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("second 24", StringComparison.Ordinal));
    }

    [Fact]
    public void WritingAfterDisposeIsQuietRatherThanFatal()
    {
        using var home = new TestHome();
        var log = new RollingFileLogger(Path.Combine(home.Root, "logs", "cadence.log"));
        log.Write(LogLevel.Information, "test", "before");
        log.Dispose();
        log.Write(LogLevel.Information, "test", "after");
    }

    [Fact]
    public void ALoggerProviderWritesThroughToTheFile()
    {
        using var home = new TestHome();
        var file = Path.Combine(home.Root, "logs", "cadence.log");
        using (var rolling = new RollingFileLogger(file))
        using (var provider = new CadenceLoggerProvider(rolling, LogLevel.Information))
        {
            var logger = provider.CreateLogger("cadence.test");
            logger.LogInformation("started");
            logger.LogDebug("this is below the minimum and must not appear");
        }
        var text = File.ReadAllText(file);
        Assert.Contains("info cadence.test: started", text);
        Assert.DoesNotContain("below the minimum", text);
    }
}
