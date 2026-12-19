using Microsoft.Extensions.Logging;

namespace Cadence.Diagnostics;

/// <summary>
/// Catches what would otherwise vanish. A crash writes a report beside the log before the process dies, and an
/// unobserved task exception is logged and marked observed so it cannot take the app down later at an unrelated moment.
/// The report never holds a secret, and it names the build, the machine and the last thing the app was doing.
/// </summary>
public sealed class CrashReporter : IDisposable
{
    private readonly RollingFileLogger _log;
    private readonly string _folder;
    private readonly Func<string> _context;
    private readonly TimeProvider _time;
    private UnhandledExceptionEventHandler? _unhandled;
    private EventHandler<UnobservedTaskExceptionEventArgs>? _unobserved;
    private bool _hooked;

    public CrashReporter(RollingFileLogger log, string crashFolder, Func<string>? context = null, TimeProvider? time = null)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _folder = Path.GetFullPath(crashFolder ?? throw new ArgumentNullException(nameof(crashFolder)));
        _context = context ?? (() => "no context");
        _time = time ?? TimeProvider.System;
    }

    /// <summary>The most recent crash report on disk, or null when the app has not crashed.</summary>
    public string? LastCrashPath { get; private set; }

    public void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        _unhandled = (_, e) => Capture("unhandled", e.ExceptionObject as Exception);
        _unobserved = (_, e) =>
        {
            Capture("unobserved-task", e.Exception);
            e.SetObserved();
        };
        AppDomain.CurrentDomain.UnhandledException += _unhandled;
        TaskScheduler.UnobservedTaskException += _unobserved;
    }

    public string? Capture(string source, Exception? error)
    {
        try
        {
            Directory.CreateDirectory(_folder);
            var at = _time.GetUtcNow();
            var path = Path.Combine(_folder, $"crash-{at.UtcDateTime:yyyyMMdd'T'HHmmssfff'Z'}-{source}.txt");
            var report = new System.Text.StringBuilder(1024);
            report.AppendLine("Cadence crash report");
            report.AppendLine($"at: {at:O}");
            report.AppendLine($"source: {source}");
            report.AppendLine($"context: {RollingFileLogger.Redact(_context())}");
            report.AppendLine($"os: {Environment.OSVersion}");
            report.AppendLine($"runtime: {Environment.Version}");
            report.AppendLine($"process: {Environment.ProcessId}");
            if (error is not null)
            {
                report.AppendLine($"error: {error.GetType().FullName}: {RollingFileLogger.Redact(error.Message)}");
                report.AppendLine("stack:");
                report.AppendLine(RollingFileLogger.Redact(error.StackTrace ?? "(none)"));
                if (error.InnerException is not null)
                {
                    report.AppendLine("inner:");
                    report.AppendLine(RollingFileLogger.Redact(error.InnerException.ToString()));
                }
            }
            File.WriteAllText(path, report.ToString());
            LastCrashPath = path;
            _log.Write(LogLevel.Critical, "cadence.crash", $"crashed ({source}); report at {path}", error);
            return path;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // A crash while writing the crash report must not replace the original failure.
            _log.Write(LogLevel.Critical, "cadence.crash", $"could not write a crash report: {failure.Message}", error);
            return null;
        }
    }

    public void Dispose()
    {
        if (!_hooked) return;
        if (_unhandled is not null) AppDomain.CurrentDomain.UnhandledException -= _unhandled;
        if (_unobserved is not null) TaskScheduler.UnobservedTaskException -= _unobserved;
        _hooked = false;
    }
}
