using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace Cadence.UI.CaptureHarness;

/// <summary>
/// The entry point. WinUI owns the thread, so the work is queued on the dispatcher once the application exists, and the
/// process exits with the harness's own verdict rather than with WinUI's.
///
/// Everything that can fail before the first sheet is inside a try: a run that dies in startup used to leave no captures
/// directory, no verdict and no exception file, so the only evidence was that nothing had happened. A harness that cannot
/// say why it failed is the one thing worse than a failing sheet.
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
            try
            {
                // The application object must exist before any XAML type is used. It is never launched: the harness
                // drives its own window. (The parameter is named `startup` rather than `_` because a lambda parameter
                // called `_` turns every `_ = ...` in the body into an assignment to it, which is how this line failed to
                // compile once.)
                new HarnessApp();
            }
            catch (Exception error)
            {
                Report(output, "the application object could not be created", error);
                Environment.Exit(1);
                return;
            }

            var queue = DispatcherQueue.GetForCurrentThread();
            SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(queue));
            queue.TryEnqueue(async () =>
            {
                try
                {
                    MergeControlResources();
                    exitCode = await Harness.RunAsync(output);
                }
                catch (Exception error)
                {
                    Report(output, "the harness could not run", error);
                    exitCode = 1;
                }
                Environment.Exit(exitCode);
            });
        });
        return exitCode;
    }

    /// <summary>
    /// Merges the WinUI control resources the real app merges at <c>Cadence.App/App.xaml</c>. A control whose default
    /// style comes from them cannot resolve it otherwise, and the failure lands on the Add that puts the tree into the
    /// window rather than on the control; TextBox is the first control in this project that needs them.
    ///
    /// Done here, on the dispatcher and after the application exists, rather than in the application's constructor: the
    /// merge from inside that constructor ended the process before any sheet drew, and this way its failure is caught and
    /// named like any other.
    /// </summary>
    private static void MergeControlResources()
    {
        try
        {
            Application.Current.Resources.MergedDictionaries.Add(new Microsoft.UI.Xaml.Controls.XamlControlsResources());
            Console.WriteLine("harness: WinUI control resources merged");
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"harness: the control resources did not merge - {error.GetType().Name}: {error.Message}");
            throw;
        }
    }

    /// <summary>Writes a failure from before the first sheet to the console and beside the captures.</summary>
    private static void Report(string output, string what, Exception error)
    {
        Console.Error.WriteLine($"harness: {what}");
        Console.Error.WriteLine(error.ToString());
        try
        {
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "startup-error.txt"), $"{what}\n\n{error}");
        }
        catch (Exception writeFailure)
        {
            // Nothing left to report to if this fails; say it on the console, which is all that remains.
            Console.Error.WriteLine($"harness: could not write the startup error - {writeFailure.Message}");
        }
    }
}

/// <summary>The application object WinUI needs; the harness drives its own window, so nothing is launched here.</summary>
public sealed class HarnessApp : Application
{
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
    }
}
