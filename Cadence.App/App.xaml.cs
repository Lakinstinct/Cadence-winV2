using Microsoft.UI.Xaml;

namespace Cadence.App;

/// <summary>
/// The shell's lifetime. Everything that must exist before a window does is built once, in order: the store's folders,
/// the log, the crash reporter, the settings, the single-instance guard, then the bridge. A failure anywhere in that
/// chain is written to the crash report and the app stops rather than opening a window that cannot work.
///
/// One switch is answered before a window opens: <c>--diagnostics &lt;path&gt;</c> runs that same startup chain, writes
/// the diagnostics text to the path, and exits 0 (or 1, with the failure in the file). It is what a support message
/// asks for, and it is how a build is checked on a machine nobody can sit in front of.
/// </summary>
public partial class App : Application
{
    private Shell? _shell;
    private Window? _window;

    public App() => InitializeComponent();

    // Not async: nothing here awaits, and an async method with no await is a warning this project treats as an error.
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var diagnosticsPath = DiagnosticsPathFrom(Environment.GetCommandLineArgs());
        if (diagnosticsPath is not null)
        {
            RunDiagnostics(diagnosticsPath);
            return;
        }

        try
        {
            _shell = Shell.Start();
            if (_shell.IsAnotherInstance)
            {
                // The running app has been asked to come forward. This process has nothing to do.
                _shell.Dispose();
                Exit();
                return;
            }

            _window = new MainWindow(_shell);
            _window.Closed += (_, _) =>
            {
                _shell?.Dispose();
                _shell = null;
            };
            _window.Activate();
            // Application has no DispatcherQueue property of its own in WinUI 3; the UI thread's queue is asked for
            // directly, and a null answer means there is no UI thread to marshal onto, so the hook is not wired.
            var dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
            if (dispatcher is not null)
                _shell.BringToFrontRequested += () => dispatcher.TryEnqueue(() => _window?.Activate());
        }
        catch (Exception failure)
        {
            _shell?.ReportCrash("startup", failure);
            _shell?.Dispose();
            throw;
        }
    }

    /// <summary>
    /// The path asked for by <c>--diagnostics</c>, or null when the switch is absent. Without a path the file goes to
    /// the working directory, so the switch never needs an argument to be useful.
    /// </summary>
    internal static string? DiagnosticsPathFrom(IReadOnlyList<string> commandLine)
    {
        for (var index = 1; index < commandLine.Count; index++)
        {
            if (commandLine[index] is "--diagnostics" or "-diagnostics" or "/diagnostics")
                return index + 1 < commandLine.Count && !commandLine[index + 1].StartsWith('-')
                    ? commandLine[index + 1]
                    : "cadence-diagnostics.txt";
        }
        return null;
    }

    /// <summary>
    /// Runs the real startup chain, writes what it found, and leaves. The exit code is the answer: 0 means the shell
    /// built itself completely, and anything else means it did not, with the reason in the file.
    /// </summary>
    private void RunDiagnostics(string path)
    {
        try
        {
            _shell = Shell.Start();
            _shell.WriteDiagnostics(path);
            _shell.Dispose();
            _shell = null;
            Environment.Exit(0);
        }
        catch (Exception failure)
        {
            try
            {
                var full = System.IO.Path.GetFullPath(path);
                var folder = System.IO.Path.GetDirectoryName(full);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                File.WriteAllText(full, $"Cadence diagnostics failed\r\n{failure}");
            }
            catch (Exception writeFailure) when (writeFailure is IOException or UnauthorizedAccessException)
            {
                // Nothing left to report to: the exit code still says the run failed.
            }
            Environment.Exit(1);
        }
    }
}
