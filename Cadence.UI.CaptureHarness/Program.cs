using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace Cadence.UI.CaptureHarness;

/// <summary>
/// The entry point. WinUI owns the thread, so the work is queued on the dispatcher once the application exists, and the
/// process exits with the harness's own verdict rather than with WinUI's.
/// </summary>
public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var output = "captures";
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--capture") output = args[i + 1];
        }

        var exitCode = 1;
        Application.Start(startup =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            // The application object must exist before any XAML type is used. It is never launched: the harness drives
            // its own window. (The parameter is named `startup` rather than `_` because a lambda parameter called `_`
            // turns every `_ = ...` in the body into an assignment to it, which is how this line failed to compile once.)
            new HarnessApp();
            DispatcherQueue.GetForCurrentThread().TryEnqueue(async () =>
            {
                try
                {
                    exitCode = await Harness.RunAsync(output);
                }
                catch (Exception error)
                {
                    Console.Error.WriteLine(error);
                    exitCode = 1;
                }
                Environment.Exit(exitCode);
            });
        });
        return exitCode;
    }
}

/// <summary>The application object WinUI needs; the harness drives its own window, so nothing is launched here.</summary>
public sealed class HarnessApp : Application
{
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
    }
}
