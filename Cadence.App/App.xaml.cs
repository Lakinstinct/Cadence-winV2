using Microsoft.UI.Xaml;

namespace Cadence.App;

/// <summary>
/// The shell's lifetime. Everything that must exist before a window does is built once, in order: the store's folders,
/// the log, the crash reporter, the settings, the single-instance guard, then the bridge. A failure anywhere in that
/// chain is written to the crash report and the app stops rather than opening a window that cannot work.
///
/// One switch is answered before a window opens: <c>--diagnostics &lt;path&gt;</c> runs that same startup chain, writes
/// the diagnostics text to the path, and exits 0 (or 1, with the failure in the file). It is what a support message
/// asks for, and it is how a build is checked on a machine nobody can sit in front of. With <c>--window</c> it also
/// creates and shows the real window and records the handle and whether it became visible, so the window path is proven
/// from inside the app rather than guessed from outside it.
/// </summary>
public partial class App : Application
{
    private Shell? _shell;
    private Window? _window;
    private Cadence.UI.Screens.Panel.PanelSection? _panel;
    private Cadence.UI.Shell.PanelFlyout? _flyout;
    private CaptureBarWindow? _capture;
    private Cadence.UI.Shell.TrayIcon? _tray;
    private Cadence.Contracts.PauseStateDto? _pause;
    private Cadence.UI.Notifications.ReminderSurface? _reminders;
    private readonly Cadence.DesignSystem.Notifications.NotificationSnoozes _snoozes = new();
    private Microsoft.UI.Xaml.DispatcherTimer? _reminderClock;
    private Microsoft.UI.Xaml.DispatcherTimer? _markClock;
    private readonly System.Diagnostics.Stopwatch _breathElapsed = new();
    private Cadence.DesignSystem.Mark.MarkForm? _breathForm;
    private bool _reduceMotion;
    private string? _markState;
    // The words the tray carries, which are the state's voice line rather than its headline: the Mac sets both the
    // accessibility label and the tooltip from story.voice (StatusItemController.swift:195-196) and announces only when
    // the voice changes (:203). The headline is the sentence the page draws; the voice is the one that says the state.
    private string _markVoice = "Cadence";

    public App() => InitializeComponent();

    // Not async: nothing here awaits, and an async method with no await is a warning this project treats as an error.
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var commandLine = Environment.GetCommandLineArgs();
        var diagnosticsPath = DiagnosticsPathFrom(commandLine);
        if (diagnosticsPath is not null)
        {
            RunDiagnostics(diagnosticsPath, WantsWindow(commandLine));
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
                // The tray icon and the panel's window go with the app: a tray icon left behind is a ghost in the
                // notification area until the mouse passes over it.
                _tray?.Dispose();
                _tray = null;
                _reminders = null;
                _reminderClock?.Stop();
                _reminderClock = null;
                _markClock?.Stop();
                _markClock = null;
                _breathForm = null;
                _flyout?.Close();
                _flyout = null;
                _panel = null;
                _shell?.Dispose();
                _shell = null;
            };
            _window.Activate();
            // Application has no DispatcherQueue property of its own in WinUI 3; the UI thread's queue is asked for
            // directly, and a null answer means there is no UI thread to marshal onto, so the hook is not wired.
            var dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
            if (dispatcher is not null)
                _shell.BringToFrontRequested += () => dispatcher.TryEnqueue(() => _window?.Activate());

            StartPanel();
        }
        catch (Exception failure)
        {
            _shell?.ReportCrash("startup", failure);
            _shell?.Dispose();
            throw;
        }
    }

    /// <summary>
    /// The tray icon and the panel it opens. The panel is read from the core each time it is opened rather than once at
    /// startup, so it shows the day as it is now; a read that fails leaves the panel closed and says why in the log.
    /// </summary>
    private void StartPanel()
    {
        if (_shell is null) return;

        _panel = new Cadence.UI.Screens.Panel.PanelSection(
            _shell.Bridge,
            () => _shell.Settings.EffectivePreferences.ShowTempo,
            cue => _shell.Sounds.Play(cue),
            () => _shell.MilestonesPlayed(),
            played => _shell.RecordMilestones(played));
        _flyout = new Cadence.UI.Shell.PanelFlyout(new Microsoft.UI.Xaml.Controls.StackPanel())
        {
            Log = WritePanelLog,
        };

        // The capture shortcuts open the floating bar, which is what the Mac does: the bar takes a line without bringing the
        // window forward. The tray and the panel stay where they were. The discreet shortcut toggles the mode and rebuilds the
        // window, because the mode is for the moment a call starts, not for the next launch.
        _capture = new CaptureBarWindow(_shell.Bridge, cue => _shell.Sounds.Play(cue));
        _shell.HotkeyPressed += action =>
        {
            if (action is Cadence.Platform.GlobalHotkeyAction.Discreet)
            {
                // The Mac's shortcut is a toggle of the preference, so it survives a relaunch, and the mark follows it: a mode
                // that hid the titles but left the face in the tray would be half a mode.
                var on = !_shell.Settings.EffectivePreferences.Discreet;
                _shell.SavePreferences(_shell.Settings.EffectivePreferences with { Discreet = on });
                (_window as MainWindow)?.Rerender();
                if (_markDay is { } marked) ShowMark(marked);

                return;
            }

            if (action is Cadence.Platform.GlobalHotkeyAction.Capture or Cadence.Platform.GlobalHotkeyAction.QuickNote)
            {
                // The quick-note shortcut opens the same bar with the kind already set to a note, which is the Mac's rule.
                _capture.ShowBar(
                    action == Cadence.Platform.GlobalHotkeyAction.QuickNote
                        ? Cadence.DesignSystem.Capture.CaptureMode.Note
                        : Cadence.DesignSystem.Capture.CaptureMode.Capture);
            }
        };

        _tray = Cadence.UI.Shell.TrayIcon.Stock("Cadence");
        // Said out loud, because whether the shell took the icon is the one fact a machine nobody is sitting in front of cannot show by looking.
        // Shell_NotifyIcon(NIM_ADD) throws when it fails, so reaching this line means the shell accepted the icon; Shell_NotifyIconGetRect then
        // says where it actually is - the overflow included, which is where Windows 11 puts an icon nobody has promoted yet. The tray harness reads
        // the tree; this line reads the shell, and on a hosted runner it is what tells "in the overflow" from "not there at all".
        var placed = _tray.Rect();
        WriteLogLine(placed is { } spot
            ? $"tray: icon added, the shell says it is at {spot.X:0},{spot.Y:0} {spot.Width:0}x{spot.Height:0}"
            : "tray: icon added, and Shell_NotifyIconGetRect did not say where it is");
        _tray.Clicked += () => _ = ShowPanelAsync();

        // The hover lift is the mark's own ink, so the pointer entering the icon redraws it rather than asking the shell for
        // anything. The form is the one already on screen: hovering changes how the ring is painted, not what the day is.
        _tray.HoverChanged += hovered =>
        {
            _hover = hovered;
            if (_markForm is { } form) DrawMark(form, Cadence.DesignSystem.Mark.MarkMotionState.Still);
        };

        // The mark follows the day: the panel's render is the moment the app knows the day's state, so the tray is drawn from
        // the same facts rather than from a second read that could disagree. The heavier bar is chosen when Windows is in a
        // high-contrast theme, and the tooltip carries the day's own headline.
        _panel.Rendered += day => ShowMark(day);

        // The panel's action and its sheets are the host's to show: the plan sheet and the wrap-up go up over the panel in
        // the panel's own window, and a section or the window itself is opened by the app rather than by the panel.
        _panel.SheetRequested += sheet => _flyout?.ShowSheet(sheet);
        _panel.SheetClosed += () => _flyout?.HideSheet();
        _panel.Opened += section =>
        {
            _flyout?.Hide();
            (_window as MainWindow)?.Open(section);
        };
        // A tick still waiting for Undo is written when the panel closes, as it is on the Mac.
        _flyout.Dismissed += () => _ = _panel.FlushAsync();

        // The right-click menu is the Mac's nine items, built from the panel's own facts and the core's own pause state, so the
        // menu and the panel cannot disagree about the day's next step or about whether capture is paused.
        _tray.Menu = () => Cadence.DesignSystem.Panel.StatusMenu.Items(
            _panel?.LastContent?.State,
            _panel?.LastContent?.Action,
            _panel?.LastContent?.ShowsDayOff ?? false,
            _pause?.Paused ?? false,
            Cadence.DesignSystem.Panel.CapturePause.ClockText(
                Cadence.DesignSystem.Panel.CapturePause.SuggestedEnd(DateTimeOffset.Now)));
        _tray.Chosen += entry =>
        {
            switch (entry.Kind)
            {
                case Cadence.DesignSystem.Panel.StatusMenuKind.LogSomething:
                    _capture?.ShowBar();
                    break;
                case Cadence.DesignSystem.Panel.StatusMenuKind.NextStep when entry.Action is { } action:
                    // The same path the panel's own button takes, so the menu cannot open a different surface for the step.
                    _ = RunNextStepAsync(action);
                    break;
                case Cadence.DesignSystem.Panel.StatusMenuKind.OpenCadence:
                    _window?.Activate();
                    break;
                case Cadence.DesignSystem.Panel.StatusMenuKind.Pause:
                    _ = SetPauseAsync(Cadence.DesignSystem.Panel.CapturePause.SuggestedEnd(DateTimeOffset.Now));
                    break;
                case Cadence.DesignSystem.Panel.StatusMenuKind.Resume:
                    _ = SetPauseAsync(null);
                    break;
                case Cadence.DesignSystem.Panel.StatusMenuKind.Settings:
                    if (_window is MainWindow window) window.Open("Settings");
                    break;
                case Cadence.DesignSystem.Panel.StatusMenuKind.Quit:
                    _window?.Close();
                    break;
            }
        };
        _tray.DayOffChosen += (kind, label) => _ = DeclareOffAsync(kind, label);
        _ = RefreshPauseAsync();

        // Reminders: the core plans them, the surface shows them the way this machine can. A reply opens the panel, because the
        // panel is where the plan and the wrap-up are made; a machine without toasts gets the same words as a tray balloon and
        // Settings says so.
        _reminders = new Cadence.UI.Notifications.ReminderSurface(_shell.Notifications, WritePanelLog);
        _reminders.BalloonRequested += (title, body) => _tray?.Balloon(title, body);
        _reminders.Replied += reply =>
        {
            // "In 30 min" and "Skip today" are the app's own state: the core plans the reminders, and these two are about this
            // person's attention right now. Applying one re-reads the plan so the screen matches the press immediately.
            if (_snoozes.Apply(reply, DateTimeOffset.Now)) _ = SyncRemindersAsync();
            _ = ShowReplyAsync(reply);
        };
        _ = SyncRemindersAsync();

        // A put-off that comes due has to appear without anything else happening, so the plan is read again every minute. One
        // timer for the whole app, stopped with the window.
        _reminderClock = new Microsoft.UI.Xaml.DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _reminderClock.Tick += (_, _) => _ = SyncRemindersAsync();
        _reminderClock.Start();
    }

    /// <summary>Opens the panel against the tray icon, or closes it when it is already open.</summary>
    /// <summary>
    /// Draws the day's mark in the tray, in the bar the system's theme asks for. A day whose ring has nothing planned counts as
    /// resolved, which is what the Mac's own mark reads for a sealed or an empty day.
    /// </summary>
    private Cadence.Contracts.DayStateDto? _markDay;

    /// <summary>The form last drawn in the tray, so a hover can repaint it without waiting for the next render.</summary>
    private Cadence.DesignSystem.Mark.MarkForm? _markForm;

    /// <summary>Whether the pointer is over the tray icon.</summary>
    private bool _hover;

    private void ShowMark(Cadence.Contracts.DayStateDto day)
    {
        // The shell can be null on the path where the core did not start, and the mark reads a preference from it. The nullable
        // analysis was right and the runner said so as an error; the local gate's stub project did not carry the app's own
        // nullable setting, so it compiled here and failed there.
        if (_tray is null || _shell is null) return;

        var ring = day.Ring;
        var level = ring.Planned > 0 ? (double)ring.Done / ring.Planned : 0;
        var allResolved = ring.Planned == 0 || ring.Done >= ring.Planned;
        // Discreet mode takes the mark to its ring-only form, as the Mac's does: the face is the part that says how the day is.
        // The day the mark was last drawn from, so the mode can be turned on without waiting for the next render.
        _markDay = day;
        var form = Cadence.DesignSystem.Mark.MarkForm.ForState(
            day.Story.State, level, allResolved, discreet: _shell.Settings.EffectivePreferences.Discreet);
        _markVoice = day.Story.Voice;
        // The same read carries the Inbox count, so the toolbar's badge is the day's own number rather than a second query
        // that could answer differently.
        (_window as MainWindow)?.SetInboxCount(day.Context?.InboxCount);

        var state = day.Story.State.ToString();
        var stateChanged = state != _markState;
        _markState = state;
        _markForm = form;

        DrawMark(form, Cadence.DesignSystem.Mark.MarkMotionState.Still);

        // The Mac breathes the attention part when a state that has something to say arrives, and only then: the animation
        // confirms the change and stops. A state that is already showing does not breathe again on every render, and a form
        // with nothing to say never animates at all.
        if (form.Attention && stateChanged) StartBreath(form);
        else if (!form.Attention) StopBreath();
    }

    /// <summary>Draws one frame of the mark in the tray, in the bar the system's theme asks for.</summary>
    private void DrawMark(Cadence.DesignSystem.Mark.MarkForm form, Cadence.DesignSystem.Mark.MarkMotionState motion)
    {
        if (_tray is null) return;
        // Hover is a property of where the pointer is, not of the frame, so it is applied here rather than by every caller.
        motion = motion with { Hover = _hover };
        // The mapping is the design system's (MarkDrawing.BarFor), so which bar a contrast theme gets is asserted by a test and
        // this line only supplies the fact.
        var bar = Cadence.DesignSystem.Mark.MarkDrawing.BarFor(Cadence.Platform.SystemContrast.HighContrast);
        _tray.ShowMark(Cadence.DesignSystem.Mark.MarkDrawing.Of(form, bar, motion), _markVoice);
    }

    /// <summary>
    /// Starts the attention breathe. Reduce Motion, which Windows exposes as "show animations", drops it and leaves the still
    /// mark already drawn, which is the end state the Mac settles on.
    /// </summary>
    private void StartBreath(Cadence.DesignSystem.Mark.MarkForm form)
    {
        _reduceMotion = !new Windows.UI.ViewManagement.UISettings().AnimationsEnabled;
        if (_reduceMotion)
        {
            StopBreath();
            return;
        }

        _breathForm = form;
        _breathElapsed.Restart();
        if (_markClock is null)
        {
            _markClock = new Microsoft.UI.Xaml.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            _markClock.Tick += (_, _) => BreatheFrame();
        }
        _markClock.Start();
    }

    /// <summary>Stops the breathe, leaving the still mark on screen.</summary>
    private void StopBreath()
    {
        _markClock?.Stop();
        _breathForm = null;
    }

    /// <summary>One frame of the breathe, and the last one draws the still mark and stops the clock.</summary>
    private void BreatheFrame()
    {
        if (_breathForm is not { } form)
        {
            StopBreath();
            return;
        }

        if (Cadence.DesignSystem.Mark.MarkBreath.Phase(_breathElapsed.Elapsed, _reduceMotion) is not { } phase)
        {
            StopBreath();
            DrawMark(form, Cadence.DesignSystem.Mark.MarkMotionState.Still);
            return;
        }

        DrawMark(form, Cadence.DesignSystem.Mark.MarkMotionState.Still with { Breath = phase });
    }

    /// <summary>The day's next step, run the way the panel's own button runs it.</summary>
    private async Task RunNextStepAsync(Cadence.DesignSystem.Panel.PanelAction action)
    {
        if (_panel is null) return;
        if (_panel.LastContent is null) await _panel.RenderAsync();
        _panel.RunAction(action);
    }

    /// <summary>Pauses or resumes capture through the core, which owns the pause file, then re-reads what it wrote.</summary>
    private async Task SetPauseAsync(DateTimeOffset? until)
    {
        var result = await _shell!.Bridge.SetPauseStateAsync(
            new Cadence.Contracts.SetPauseRequest(Guid.NewGuid().ToString("N"), until));
        if (result is { IsOk: true }) _pause = result.Value;
        else WriteLogLine($"pause: {result.Error?.Message ?? "the core refused it"}");
        await RefreshPauseAsync();
    }

    /// <summary>The pause state as the core holds it. A read that fails leaves the last answer rather than claiming running.</summary>
    private async Task RefreshPauseAsync()
    {
        var result = await _shell!.Bridge.GetPauseStateAsync(
            new Cadence.Contracts.PlainRequest(Guid.NewGuid().ToString("N")));
        if (result is { IsOk: true }) _pause = result.Value;
    }

    /// <summary>Declares a day off from the tray's submenu: sick is a leave day labelled "sick", as the core reads it.</summary>
    private async Task DeclareOffAsync(Cadence.Contracts.DayKind kind, string? label)
    {
        var result = await _shell!.Bridge.DeclareDayAsync(new Cadence.Contracts.DeclareDayRequest(
            Guid.NewGuid().ToString("N"), DateOnly.FromDateTime(DateTime.Now), kind, label));
        if (result is { IsOk: false }) WriteLogLine($"day off: {result.Error?.Message ?? "the core refused it"}");
    }

    private async Task ShowPanelAsync()
    {
        if (_flyout is null || _panel is null) return;

        if (_flyout.IsOpen)
        {
            _flyout.Hide();
            return;
        }

        try
        {
            _flyout.Content = await _panel.RenderAsync();
        }
        catch (Exception failure)
        {
            WritePanelLog($"The panel could not be built: {failure.Message}");
            return;
        }

        _flyout.Show(_tray?.Rect());
    }

    /// <summary>
    /// A notification's reply: open the panel if it is not already up, then the sheet the reply asked for - the day's plan or
    /// its wrap-up. A reply for a day the panel has not read is logged rather than answered with today's sheet, because a sheet
    /// under the wrong day's name looks right and is not.
    /// </summary>
    private async Task ShowReplyAsync(Cadence.DesignSystem.Notifications.NotificationReply reply)
    {
        if (_panel is null) return;
        if (_flyout?.IsOpen != true) await ShowPanelAsync();

        if (_panel.OpenFor(reply)) return;
        WritePanelLog(
            $"reminder reply: no sheet for {reply.Route} on {reply.Day?.ToString("yyyy-MM-dd") ?? "no day"}; "
            + $"the panel has {_panel.Day?.Date.ToString("yyyy-MM-dd") ?? "no day"}");
    }

    /// <summary>
    /// Brings the notifications on screen into line with the core's plan. Read rather than decided: the core says what is due
    /// and when, and this only shows what is missing and takes away what it no longer wants.
    /// </summary>
    private async Task SyncRemindersAsync()
    {
        if (_shell is null || _reminders is null) return;
        try
        {
            var plan = await _shell.Bridge.GetNotificationPlanAsync(
                new Cadence.Contracts.NotificationPlanRequest(Guid.NewGuid().ToString("N"), DateTimeOffset.Now));
            if (plan is { IsOk: true, Value: { } value })
                await _reminders.SyncAsync(_snoozes.Effective(value.Scheduled, DateTimeOffset.Now));
            else WritePanelLog($"reminders: the core did not answer the plan: {plan.Error?.Message ?? "no reason given"}");
        }
        catch (Exception failure) when (failure is InvalidOperationException or TimeoutException)
        {
            WritePanelLog($"reminders: {failure.Message}");
        }
    }

    /// <summary>
    /// A line in the app's own log, without the panel's prefix. Used by the writes the shell makes on its own - a pause, a day
    /// off - so a refusal is written down rather than lost.
    /// </summary>
    private void WriteLogLine(string message)
    {
        if (_shell is null) return;
        try
        {
            File.AppendAllText(_shell.LogPath, $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // A log that cannot be written is not a reason to fail the write it was describing.
        }
    }

    /// <summary>Where the panel's problems go: the app's own log, so a refused hook is visible rather than lost.</summary>
    private void WritePanelLog(string message)
    {
        if (_shell is null) return;
        try
        {
            File.AppendAllText(_shell.LogPath, $"{DateTimeOffset.Now:O} panel: {message}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // A log that cannot be written is not a reason to fail the panel.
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

    /// <summary>True when a diagnostics run must also open the real window.</summary>
    internal static bool WantsWindow(IReadOnlyList<string> commandLine)
    {
        foreach (var argument in commandLine)
        {
            if (argument is "--window" or "-window" or "/window") return true;
        }
        return false;
    }

    /// <summary>
    /// Runs the real startup chain, writes what it found, and leaves. The exit code is the answer: 0 means the shell
    /// built itself completely, and anything else means it did not, with the reason in the file.
    /// </summary>
    private void RunDiagnostics(string path, bool showWindow)
    {
        try
        {
            _shell = Shell.Start();
            var extra = new System.Text.StringBuilder(256);
            if (showWindow) extra.AppendLine(ShowTheWindow());
            _shell.WriteDiagnostics(path, extra.ToString());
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

    /// <summary>
    /// Creates the real window, shows it, and reports what the operating system says about it: the handle it was given
    /// and whether it became visible. A window that was created but never shown would pass a handle check on its own, so
    /// visibility is asserted rather than assumed, and the line it returns is the evidence a build is checked against.
    /// </summary>
    private string ShowTheWindow()
    {
        _window = new MainWindow(_shell!);
        _window.Activate();
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (!_window.AppWindow.IsVisible && DateTime.UtcNow < deadline) Thread.Sleep(50);
        var handle = _window.AppWindow.Id.Value;
        if (handle == 0) throw new InvalidOperationException("the window was created without a handle");
        if (!_window.AppWindow.IsVisible) throw new InvalidOperationException("the window was created but never became visible");
        return $"window: hwnd=0x{handle:X} visible={_window.AppWindow.IsVisible} title=\"{_window.Title}\"";
    }
}
