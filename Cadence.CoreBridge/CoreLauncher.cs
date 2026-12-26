using System.Diagnostics;

namespace Cadence.Bridge;

/// <summary>
/// One core process the bridge started: enough to tell whether it is still alive, and to end it when the bridge goes.
/// </summary>
public interface ICoreProcess : IDisposable
{
    bool HasExited { get; }
}

/// <summary>
/// Starts the core when nothing is listening on the pipe (F-099).
/// <para>
/// An interface rather than a direct call to <see cref="Process.Start(string)"/> because the decision is what a test can hold - when a core is
/// started, with which arguments, that it is started once rather than once per call, and that it ends with the shell - while a test that really
/// started a core would need a built core beside it and would be measuring the toolchain rather than the decision.
/// </para>
/// </summary>
public interface ICoreLauncher
{
    ICoreProcess Start(string executable, IReadOnlyList<string> arguments);
}

/// <summary>
/// The shipped launcher: a real process, owned by the bridge, ended when the bridge is disposed.
/// <para>
/// The lifetime is the whole risk here. A core that outlives its shell holds its own executable open, and an uninstaller then cannot remove it:
/// that is not hypothetical, it is what stopped an uninstall on 26 December with a cadence-core process still running. So the process belongs to
/// the bridge and <see cref="PipeTransport"/> disposes it, which means a shell that exits - including a diagnostics run - leaves no core behind.
/// </para>
/// </summary>
public sealed class CoreLauncher : ICoreLauncher
{
    public ICoreProcess Start(string executable, IReadOnlyList<string> arguments)
    {
        ArgumentException.ThrowIfNullOrEmpty(executable);
        ArgumentNullException.ThrowIfNull(arguments);

        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);

        var process = Process.Start(start)
            ?? throw new InvalidOperationException($"the core at {executable} did not start");
        return new LaunchedCore(process);
    }

    private sealed class LaunchedCore : ICoreProcess
    {
        private readonly Process _process;

        public LaunchedCore(Process process) => _process = process;

        public bool HasExited
        {
            get
            {
                try { return _process.HasExited; }
                catch (InvalidOperationException) { return true; }
            }
        }

        public void Dispose()
        {
            try
            {
                if (!_process.HasExited) _process.Kill(entireProcessTree: true);
            }
            catch (Exception)
            {
                // A core that has already gone, or one this account may not signal, is not a reason to fail a shutdown.
            }
            _process.Dispose();
        }
    }
}
