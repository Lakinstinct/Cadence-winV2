using Cadence.Contracts;
using Cadence.DesignSystem.Panel;
using Cadence.DesignSystem.Sheets;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Cadence.UI.Screens.Sheets;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TaskStatus = Cadence.Contracts.TaskStatus;

namespace Cadence.UI.Screens.Panel;

/// <summary>
/// The panel wired to the core: one read of the day, the day turned into <see cref="PanelInput"/>, and the panel drawn from
/// it. The same view serves the tray flyout and the frame's section, so what a screenshot shows is what the tray shows.
/// <para>
/// The tick holds for Undo the way the Mac's does: it reads as done at once, and is written when the four second window
/// passes, when the panel closes, or when the app quits. The one action opens the surface it names - the plan sheet, the
/// wrap-up, the Recap section, the window, or a seal with nothing logged - and raises <see cref="ActionChosen"/> so a host
/// can watch it as well as answer it.
/// </para>
/// </summary>
public sealed class PanelSection : UserControl, ISection
{
    private readonly ICadenceBridge _bridge;
    private readonly Func<bool> _showTempo;

    /// <summary>
    /// Discreet mode, asked of the host each time the panel is drawn. Titles reach PanelContent already fit to show, so they
    /// are renamed here, before the content is built: the tray's menu reads that same content, and it must not say more than
    /// the panel does (PanelContent.cs line 9).
    /// </summary>
    private readonly Func<bool> _discreet;
    private readonly Grid _root = new();
    private readonly Cadence.DesignSystem.Sound.SoundCueTracker _cues = new();
    private readonly Action<Cadence.DesignSystem.Sound.CadenceSound>? _play;
    private readonly Func<IReadOnlySet<int>>? _playedMilestones;
    private readonly Action<IReadOnlySet<int>>? _recordMilestones;
    private readonly PanelTick _tick = new();
    private Microsoft.UI.Xaml.DispatcherTimer? _holdClock;
    private Cadence.Contracts.PauseStateDto? _pause;

    /// <summary>
    /// <paramref name="play"/> is where a cue goes: the app's player, or nothing when a host has no sound. The two moments the
    /// panel can witness - the day starting and an agent logging work - are heard on the read that sees them, and never for
    /// what was already there when the app opened, because the first read only establishes that.
    /// </summary>
    public PanelSection(
        ICadenceBridge bridge,
        Func<bool>? showTempo = null,
        Action<Cadence.DesignSystem.Sound.CadenceSound>? play = null,
        Func<IReadOnlySet<int>>? playedMilestones = null,
        Action<IReadOnlySet<int>>? recordMilestones = null,
        Func<bool>? discreet = null)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        _showTempo = showTempo ?? (() => true);
        _discreet = discreet ?? (() => false);
        _play = play;
        _playedMilestones = playedMilestones;
        _recordMilestones = recordMilestones;
        Content = _root;
    }

    /// <summary>
    /// The panel as it was last drawn, so the tray's menu can be built from the same facts the panel shows instead of reading
    /// the day a second time and possibly disagreeing with it.
    /// </summary>
    public PanelContent? LastContent { get; private set; }

    /// <summary>The day's tasks with their titles as the panel may show them.</summary>
    private IReadOnlyList<PlanTaskDto> Shown(IReadOnlyList<PlanTaskDto> tasks)
    {
        var discreet = new Cadence.DesignSystem.Privacy.Discreet(_discreet());
        if (!discreet.Enabled) return tasks;
        var shown = new List<PlanTaskDto>(tasks.Count);
        for (var index = 0; index < tasks.Count; index++)
        {
            shown.Add(tasks[index] with { Title = discreet.Title(tasks[index].Title, index, "Task") });
        }

        return shown;
    }

    /// <summary>The day the panel is drawn from, once the core has answered.</summary>
    public DayStateDto? Day { get; private set; }

    /// <summary>Why the last read or write failed, while it stands. Shown as the panel's own note.</summary>
    public string? Issue { get; private set; }

    /// <summary>
    /// Raised after every render with the day it drew, so the tray's mark and tooltip follow the day without the panel having
    /// to know there is a tray.
    /// </summary>
    public event Action<DayStateDto>? Rendered;

    /// <summary>The panel's one action was chosen. The host decides what it opens.</summary>
    public event Action<PanelAction>? ActionChosen;

    /// <summary>The note's button was chosen.</summary>
    public event Action<PanelNoteButton>? NoteChosen;

    /// <summary>"Working after all" was chosen.</summary>
    public event Action? WorkingAfterAllChosen;

    /// <summary>A day off was declared.</summary>
    public event Action<DayState>? DayOffChosen;

    /// <summary>Open Cadence, Insights or Recap was chosen from the footer.</summary>
    public event Action<string>? Opened;

    /// <summary>
    /// A sheet to show over the panel. The host puts it on screen and removes it when <see cref="SheetClosed"/> fires; the
    /// panel does not know how a sheet is hosted, which is what lets the same sheet open in the frame and in the tray.
    /// </summary>
    public event Action<FrameworkElement>? SheetRequested;

    /// <summary>The sheet the panel opened is finished and should be taken down.</summary>
    public event Action? SheetClosed;

    /// <summary>Reads the day and draws the panel in the frame.</summary>
    public async Task LoadAsync()
    {
        var view = await RenderAsync();
        _root.Children.Clear();
        _root.Children.Add(view);
    }

    /// <summary>
    /// Reads the day and returns a panel to show. The tray flyout calls this every time it opens, so the panel shows the
    /// day as it is rather than as it was when the app started.
    /// </summary>
    public async Task<FrameworkElement> RenderAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var result = await _bridge.GetDayAsync(new DayRequest(Guid.NewGuid().ToString("N"), today));

        if (result is { IsOk: true, Value: { } day })
        {
            Day = day;
            Issue = null;
        }
        else
        {
            Day = null;
            Issue = result.Error?.Message ?? "The core did not answer.";
        }

        // The pause state is read with the day: the panel's note and the paused state come from it, and a note that disagreed
        // with the tray's own menu would be worse than no note at all.
        var paused = await _bridge.GetPauseStateAsync(new PlainRequest(Guid.NewGuid().ToString("N")));
        _pause = paused is { IsOk: true } ? paused.Value : null;

        // The read is also the moment the two store cues can be heard: the day starting, or an agent logging work.
        foreach (var cue in _cues.Heard(Day)) _play?.Invoke(cue);

        // And the streak's milestone, which plays once however often the day is read: the milestones already heard are recorded
        // whether or not the level let this one be, so turning sound on later never replays a morning already had.
        if (Day?.Streak is { } streak && _playedMilestones is { } played && _recordMilestones is { } record)
        {
            var already = played();
            if (Cadence.DesignSystem.Sound.StreakMilestones.Reached(streak.SealedWorkdays, already) is not null)
            {
                record(already.Concat(Cadence.DesignSystem.Sound.StreakMilestones.ReachedBy(streak.SealedWorkdays)).ToHashSet());
                _play?.Invoke(Cadence.DesignSystem.Sound.CadenceSound.StreakMilestone);
            }
        }

        var input = InputFrom(Day, today);
        var content = new PanelContent(input);
        LastContent = content;

        if (Day is { } rendered) Rendered?.Invoke(rendered);

        // The character the core named, drawn only when the setting is on and there is a pose to draw. A day whose pose the
        // core did not send says so in the panel's own note instead of showing a different character.
        //
        // It is built before the view rather than set on it afterwards. The panel's header is built while the view is built,
        // so the property this used to set was read before it was ever assigned: the panel showed no character at all, and
        // the tree agreed it had been given one.
        var tempo = Cadence.DesignSystem.Settings.GeneralPane.TempoVisible(_showTempo(), content.Pose)
            ? TempoView.For(content.Pose, dark: CadenceTheme.Current.IsDark)
            : null;
        if (tempo is null && _showTempo() && content.ShowsTempo && content.Pose.Length == 0)
        {
            Issue ??= "The core did not name a Tempo pose for this day, so no character is drawn.";
        }

        var view = new PanelView(content, Handlers(), tempo);
        return view;
    }

    /// <summary>
    /// Opens the surface a notification's reply asks for, for the day that notification was about. The sheet for a day is built
    /// from the day the panel has read, so a reply for another day says so instead of opening today's sheet under a different
    /// day's name - which would be the worst kind of wrong, since it looks right.
    /// </summary>
    public bool OpenFor(Cadence.DesignSystem.Notifications.NotificationReply reply)
    {
        ArgumentNullException.ThrowIfNull(reply);
        if (Day is not { } day) return false;
        if (reply.Day is { } asked && asked != day.Date) return false;

        switch (reply.Route)
        {
            case Cadence.DesignSystem.Notifications.NotificationRouteKind.Plan:
                RunAction(new PanelAction(PanelActionKind.PlanToday));
                return true;
            case Cadence.DesignSystem.Notifications.NotificationRouteKind.WrapUp:
                RunAction(new PanelAction(PanelActionKind.WrapUp));
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Opens the surface an action asks for: the plan sheet for planning, the wrap-up for wrapping up. An action whose
    /// surface is not built yet is only raised, so the host can answer it rather than the button doing nothing quietly.
    /// </summary>
    /// <summary>
    /// Runs the day's next step: the same path the panel's own button takes, so the tray's menu and the panel cannot open
    /// different surfaces for the same step.
    /// </summary>
    public void RunAction(PanelAction action)
    {
        if (Day is not { } day) return;

        switch (action.Kind)
        {
            case PanelActionKind.PlanDay:
            case PanelActionKind.PlanToday:
            {
                var model = new Cadence.DesignSystem.Sheets.PlanSheetModel(
                    day.Date,
                    carried: [],
                    suggested: [],
                    added: day.Tasks.Select(task => new Cadence.DesignSystem.Sheets.PlanRow(task.Id, Cadence.DesignSystem.Sheets.PlanRowGroup.Added, task.Title, task.Ticket, TaskId: task.Id)).ToList(),
                    usual: null);

                var sheet = new PlanSheetView(model)
                {
                    Title = (text, index) => new Cadence.DesignSystem.Privacy.Discreet(_discreet()).Title(text, index, "Task"),
                };
                sheet.Started += async () =>
                {
                    var committed = await _bridge.CommitPlanAsync(new DayRequest(Guid.NewGuid().ToString("N"), day.Date));
                    if (committed is { IsOk: false }) Issue = committed.Error?.Message ?? "The plan was not saved.";
                    // The ring closing is the moment the plan is committed, so that is when its sound belongs.
                    else _play?.Invoke(Cadence.DesignSystem.Sound.CadenceSound.PlanCommitted);
                    SheetClosed?.Invoke();
                    await LoadAsync();
                };
                sheet.Later += () => SheetClosed?.Invoke();
                sheet.DayOffChosen += async state => await DeclareOffAsync(state, day.Date);
                SheetRequested?.Invoke(sheet);
                break;
            }

            case PanelActionKind.FinishSetup:
            case PanelActionKind.Fix:
                // Both mean the window: the first run's own steps, or the screen that says what is wrong with the log.
                Opened?.Invoke("Today");
                break;

            case PanelActionKind.LastWeekRecap:
                Opened?.Invoke("Recap");
                break;

            case PanelActionKind.SealAsEmpty:
                _ = SealAsEmptyAsync();
                break;

            case PanelActionKind.WrapUp:
            {
                var merged = (day.Context?.Entries ?? [])
                    .Where(entry => entry.Kind == EntryKind.PrMerged && entry.Ticket is not null)
                    .Select(entry => entry.Ticket!.Key)
                    .ToHashSet();

                var flow = new WrapUpFlow(new WrapUpDay(day.Date, day.Date, day.Tasks, day.Context?.Entries.Count ?? 0, merged));
                var writer = new BridgeWrapUpWriter(_bridge, () => _play?.Invoke(Cadence.DesignSystem.Sound.CadenceSound.RingClosed));
                var sheet = new WrapUpSheetView(flow, writer)
                {
                    Title = (text, index) => new Cadence.DesignSystem.Privacy.Discreet(_discreet()).Title(text, index, "Task"),
                    DiscreetMode = _discreet(),
                    ShowsTempo = _showTempo() && !_discreet(),
                };
                sheet.Closed += async () =>
                {
                    SheetClosed?.Invoke();
                    await LoadAsync();
                };
                SheetRequested?.Invoke(sheet);
                break;
            }
        }
    }

    /// <summary>Declares a day off, which is the panel's own Day off menu and the plan sheet's line.</summary>
    private async Task DeclareOffAsync(DayState state, DateOnly date)
    {
        // The same shared rule the Today section uses. The fallthrough here declared a weekend for any state it did not know, which
        // is a false day in the log rather than a refusal.
        if (DayOff.KindOf(state) is not { } kind)
        {
            Issue = "That is not a day-off reason, so nothing was declared.";
            SheetClosed?.Invoke();
            return;
        }

        var result = await _bridge.DeclareDayAsync(new DeclareDayRequest(Guid.NewGuid().ToString("N"), date, kind));
        if (result is { IsOk: false }) Issue = result.Error?.Message ?? "The day off was not saved.";
        SheetClosed?.Invoke();
        await LoadAsync();
    }

    /// <summary>The day as the panel reads it. Every field is something the core said.</summary>
    private PanelInput InputFrom(DayStateDto? day, DateOnly today)
    {
        var input = new PanelInput
        {
            Date = today,
            Story = day?.Story,
            Issue = Issue,
            Items = day?.Context?.Entries.Count ?? 0,
            StartedAt = Clock(day?.StartedAt),
            SealedAt = Clock(day?.SealedAt),
            // A tick waiting for Undo reads as done, and the count says "Logged"; the row itself is still open in the store
            // until the window passes.
            Held = _tick.Task,
            PausedUntil = _pause is { Paused: true } pause ? Clock(pause.Until) : null,
            Plan = Shown(day?.Tasks ?? []),
            // The tasks carried in from the last workday, which the core sends apart from the plan so the panel can draw
            // them under their own heading.
            Carried = Shown(day?.Carried ?? []),
            // The source that is behind, and whether a wrap-up reminder has gone today: both come from the day, so the note
            // and the action are the core's answer rather than a guess about a collector.
            Behind = day?.Behind is { } behind ? new PanelBehind(behind.Source, behind.LastSync) : null,
            ReminderPassed = day?.WrapUpReminder is not null,
        };

        return input;
    }

    /// <summary>A local clock time such as "09:41", or null when the core did not send one.</summary>
    private static string? Clock(DateTimeOffset? at) => at?.ToLocalTime().ToString("HH:mm");

    /// <summary>
    /// Writes a tick that is no longer waiting for Undo. Nothing awaits this, so an exception here is caught and becomes the
    /// panel's own note rather than taking the app down.
    /// </summary>
    private async Task WriteTickAsync(string id)
    {
        try
        {
            var result = await _bridge.ResolvePlanTaskAsync(
                new ResolvePlanTaskRequest(Guid.NewGuid().ToString("N"), id, TaskResolution.Done));
            if (result is { IsOk: false }) Issue = result.Error?.Message ?? "The tick was not saved.";
        }
        catch (Exception failure)
        {
            Issue = failure.Message;
        }

        await LoadAsync();
    }

    /// <summary>
    /// Watches the Undo window. A quarter of a second is fine granularity for a four second window and cheap enough to leave
    /// running only while a tick waits.
    /// </summary>
    private void StartHoldClock()
    {
        if (_holdClock is null)
        {
            _holdClock = new Microsoft.UI.Xaml.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _holdClock.Tick += (_, _) =>
            {
                if (_tick.Due(DateTimeOffset.Now) is not { } due) return;
                StopHoldClock();
                _ = WriteTickAsync(due);
            };
        }

        _holdClock.Start();
    }

    private void StopHoldClock()
    {
        _holdClock?.Stop();
        _holdClock = null;
    }

    /// <summary>
    /// Writes a tick still waiting for Undo. The panel calls this when it closes and the app when it quits, which are the
    /// Mac's own two moments for the same thing.
    /// </summary>
    public async Task FlushAsync()
    {
        StopHoldClock();
        if (_tick.Take() is { } waiting) await WriteTickAsync(waiting);
    }

    /// <summary>
    /// The note's own button. Resume ends a pause, Sources opens the Sources pane, and Open Cadence opens the window: each is
    /// the surface the note names, not a second copy of it.
    /// </summary>
    private async Task NoteAsync(PanelNoteButton button)
    {
        switch (button)
        {
            case PanelNoteButton.Resume:
                await SetPauseAsync(null);
                break;
            case PanelNoteButton.Sources:
                Opened?.Invoke("Settings");
                break;
            case PanelNoteButton.OpenCadence:
                Opened?.Invoke("Today");
                break;
        }
    }

    /// <summary>Ends a capture pause through the core, which owns the pause file, then re-reads what it wrote.</summary>
    private async Task SetPauseAsync(DateTimeOffset? until)
    {
        try
        {
            var result = await _bridge.SetPauseStateAsync(new SetPauseRequest(Guid.NewGuid().ToString("N"), until));
            if (result is { IsOk: false }) Issue = result.Error?.Message ?? "The pause was not saved.";
            else _pause = result.Value;
        }
        catch (Exception failure)
        {
            Issue = failure.Message;
        }

        await LoadAsync();
    }

    /// <summary>
    /// Working after all: the day is a workday again, which is the Mac's own rule for the button on a day off.
    /// </summary>
    private async Task WorkingAfterAllAsync()
    {
        if (Day is not { } day) return;
        try
        {
            var result = await _bridge.DeclareDayAsync(
                new DeclareDayRequest(Guid.NewGuid().ToString("N"), day.Date, DayKind.Workday));
            if (result is { IsOk: false }) Issue = result.Error?.Message ?? "The day was not changed.";
        }
        catch (Exception failure)
        {
            Issue = failure.Message;
        }

        await LoadAsync();
    }

    /// <summary>
    /// Seals today with nothing logged, which is the panel's action on a day that got away: the core does the sealing, and the
    /// panel re-reads what it wrote.
    /// </summary>
    private async Task SealAsEmptyAsync()
    {
        if (Day is not { } day) return;
        try
        {
            var result = await _bridge.SealDayAsync(new SealDayRequest(Guid.NewGuid().ToString("N"), day.Date, CopyStandup: false));
            if (result is { IsOk: false }) Issue = result.Error?.Message ?? "The day was not sealed.";
            else _play?.Invoke(Cadence.DesignSystem.Sound.CadenceSound.RingClosed);
        }
        catch (Exception failure)
        {
            Issue = failure.Message;
        }

        await LoadAsync();
    }

    private PanelHandlers Handlers() => new()
    {
        Tick = id =>
        {
            // The tick reads as done at once and is written when the Undo window passes, when the panel closes, or when the
            // app quits. A tick that was already waiting is written first, so a second tick never loses the first.
            if (_tick.Tick(id, DateTimeOffset.Now) is { } waiting) _ = WriteTickAsync(waiting);
            StartHoldClock();
            _ = LoadAsync();
        },
        Undo = () =>
        {
            // Nothing was written, so taking it back is only forgetting it.
            _tick.Undo();
            StopHoldClock();
            _ = LoadAsync();
        },
        // The parser the field's chips read: the same call the capture bar makes, so a kind the panel shows is a kind the core
        // read from the same words. A parse that fails draws no chip rather than a guess.
        Parse = async text =>
        {
            var answer = await _bridge.ParseCaptureAsync(
                new ParseCaptureRequest(Guid.NewGuid().ToString("N"), text));
            return answer.IsOk ? answer.Value : null;
        },
        Discreet = _discreet,
        Log = async (text, kind) =>
        {
            try
            {
                var result = await _bridge.LogEntryAsync(
                    new CaptureRequestDto(
                        Guid.NewGuid().ToString("N"), text, kind, Day: DateOnly.FromDateTime(DateTime.Now)));
                if (result is { IsOk: false })
                {
                    Issue = result.Error?.Message ?? "The line was not saved.";
                    await LoadAsync();
                    return false;
                }

                Issue = null;
                // The line was saved, so the capture's own sound plays: it is the one cue that confirms a write landed.
                _play?.Invoke(Cadence.DesignSystem.Sound.CadenceSound.CaptureSaved);
                await LoadAsync();
                return true;
            }
            catch (Exception failure)
            {
                Issue = failure.Message;
                await LoadAsync();
                return false;
            }
        },
        Action = action =>
        {
            ActionChosen?.Invoke(action);
            RunAction(action);
        },
        Note = button =>
        {
            NoteChosen?.Invoke(button);
            _ = NoteAsync(button);
        },
        WorkingAfterAll = () =>
        {
            WorkingAfterAllChosen?.Invoke();
            _ = WorkingAfterAllAsync();
        },
        DayOff = state => { DayOffChosen?.Invoke(state); if (Day is { } day) _ = DeclareOffAsync(state, day.Date); },
        OpenToday = () => Opened?.Invoke("Today"),
        OpenInsights = () => Opened?.Invoke("Insights"),
        OpenRecap = () => Opened?.Invoke("Recap"),
    };
}
