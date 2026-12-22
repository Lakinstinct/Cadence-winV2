using System.Diagnostics;

namespace Cadence.Platform;

/// <summary>What a startup registration attempt did.</summary>
public sealed record StartupTaskResult(bool Ok, string Detail, bool UnsupportedPlatform = false);

/// <summary>
/// Starting with the user's session, without an administrator and without a service. A per-user Task Scheduler logon
/// task, the same mechanism the earlier Windows port proved on a runner (register, read back, remove). The task runs the
/// app for the same user, and its name carries the product so a person can find it in Task Scheduler.
/// </summary>
public sealed class StartupTask
{
    public const string TaskName = "Cadence";

    private readonly string _executable;
    private readonly Func<string, string[], (int Code, string Output)> _run;
    private readonly Func<bool> _isWindows;

    /// <summary>
    /// <paramref name="isWindows"/> exists so the register, read-back and remove behaviour can be tested off Windows: without
    /// the seam the guards below short-circuit before any of it runs, and the only thing a test could prove is the guard.
    /// </summary>
    public StartupTask(
        string executable,
        Func<string, string[], (int Code, string Output)>? run = null,
        Func<bool>? isWindows = null)
    {
        _executable = executable ?? throw new ArgumentNullException(nameof(executable));
        _run = run ?? Schtasks;
        _isWindows = isWindows ?? OperatingSystem.IsWindows;
    }

    /// <summary>The command a person could run themselves, so the app never does something it cannot explain.</summary>
    public static string[] CreateArguments(string executable) => new[]
    {
        "/Create", "/F", "/SC", "ONLOGON", "/TN", TaskName, "/TR", $"\"{executable}\"",
    };

    public StartupTaskResult Register()
    {
        if (!_isWindows()) return new StartupTaskResult(false, "Task Scheduler is not available on this platform.", UnsupportedPlatform: true);
        if (!Path.IsPathFullyQualified(_executable)) return new StartupTaskResult(false, "the app's path is not absolute, so a logon task would not find it");
        var (code, output) = _run("schtasks.exe", CreateArguments(_executable));
        if (code != 0) return new StartupTaskResult(false, $"schtasks exited {code}: {output.Trim()}");
        var query = Query();
        return query.Ok ? new StartupTaskResult(true, "registered and read back") : query;
    }

    public StartupTaskResult Query()
    {
        if (!_isWindows()) return new StartupTaskResult(false, "Task Scheduler is not available on this platform.", UnsupportedPlatform: true);
        var (code, output) = _run("schtasks.exe", new[] { "/Query", "/TN", TaskName });
        return code == 0
            ? new StartupTaskResult(true, "present")
            : new StartupTaskResult(false, $"not present (schtasks exited {code}): {output.Trim()}");
    }

    public StartupTaskResult Remove()
    {
        if (!_isWindows()) return new StartupTaskResult(false, "Task Scheduler is not available on this platform.", UnsupportedPlatform: true);
        var (code, output) = _run("schtasks.exe", new[] { "/Delete", "/F", "/TN", TaskName });
        return code == 0
            ? new StartupTaskResult(true, "removed")
            : new StartupTaskResult(false, $"schtasks exited {code}: {output.Trim()}");
    }

    private static (int Code, string Output) Schtasks(string file, string[] arguments)
    {
        try
        {
            var info = new ProcessStartInfo(file)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            foreach (var argument in arguments) info.ArgumentList.Add(argument);
            using var process = Process.Start(info);
            if (process is null) return (-1, "the process could not be started");
            var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            process.WaitForExit(15_000);
            return (process.HasExited ? process.ExitCode : -1, output);
        }
        catch (Exception failure) when (failure is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return (-1, failure.Message);
        }
    }
}
