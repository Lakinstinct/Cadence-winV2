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
/// Two things are not wired yet and are named rather than left as dead controls: Undo, because the Mac's Undo exists to
/// cancel a tick that is waiting, and that waiting state has no home on this side yet; and the one action, which raises
/// <see cref="ActionChosen"/> for the host to answer, because each action opens a different surface and those surfaces are
/// the sheets (B11) that are not built yet.
/// </para>
/// </summary>
public sealed class PanelSection : UserControl, ISection
{
    private readonly ICadenceBridge _bridge;
    private readonly Func<bool> _showTempo;
    private readonly Grid _root = new();
    private readonly Cadence.DesignSystem.Sound.SoundCueTracker _cues = new();
    private readonly Action<Cadence.DesignSystem.Sound.CadenceSound>? _play;
    private readonly Func<IReadOnlySet<int>>? _playedMilestones;
    private readonly Action<IReadOnlySet<int>>? _recordMilestones;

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
        Action<IReadOnlySet<int>>? recordMilestones = null)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        _showTempo = showTempo ?? (() => true);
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

        var view = new PanelView(content, Handlers());

        // The character the core named, drawn only when the setting is on and there is a pose to draw. A day whose pose the
        // core did not send says so in the panel's own note instead of showing a different character.
        if (Cadence.DesignSystem.Settings.GeneralPane.TempoVisible(_showTempo(), content.Pose))
        {
            view.Tempo = TempoView.For(content.Pose, dark: CadenceTheme.Current.IsDark);
        }
        else if (_showTempo() && content.ShowsTempo && content.Pose.Length == 0)
        {
            Issue ??= "The core did not name a Tempo pose for this day, so no character is drawn.";
        }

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

                var sheet = new PlanSheetView(model);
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

            case PanelActionKind.WrapUp:
            {
                var merged = (day.Context?.Entries ?? [])
                    .Where(entry => entry.Kind == EntryKind.PrMerged && entry.Ticket is not null)
                    .Select(entry => entry.Ticket!.Key)
                    .ToHashSet();

                var flow = new WrapUpFlow(new WrapUpDay(day.Date, day.Date, day.Tasks, day.Context?.Entries.Count ?? 0, merged));
                var writer = new BridgeWrapUpWriter(_bridge, () => _play?.Invoke(Cadence.DesignSystem.Sound.CadenceSound.RingClosed));
                var sheet = new WrapUpSheetView(flow, writer);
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
        var kind = state switch
        {
            DayState.Leave => DayKind.LeavePlanned,
            DayState.Sick => DayKind.LeaveUnplanned,
            DayState.Holiday => DayKind.Holiday,
            _ => DayKind.Weekend,
        };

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
            Plan = day?.Tasks ?? [],
            // Carried tasks are not on the wire yet: the contract sends the plan, and carrying is a property of a plan that
            // has not been committed. The panel's carried area therefore stays empty until the contract carries them.
            Carried = [],
        };

        return input;
    }

    /// <summary>A local clock time such as "09:41", or null when the core did not send one.</summary>
    private static string? Clock(DateTimeOffset? at) => at?.ToLocalTime().ToString("HH:mm");

    private PanelHandlers Handlers() => new()
    {
        Tick = async id =>
        {
            // An async void handler: nothing awaits it, so it is the one place an exception would go unhandled and take the
            // app down. It is caught and becomes the panel's own note instead.
            try
            {
                var result = await _bridge.ResolvePlanTaskAsync(
                    new ResolvePlanTaskRequest(Guid.NewGuid().ToString("N"), id, TaskResolution.Done));
                if (result is { IsOk: false }) Issue = result.Error?.Message ?? "The tick was not saved.";
                await LoadAsync();
            }
            catch (Exception failure)
            {
                Issue = failure.Message;
                await LoadAsync();
            }
        },
        Log = async text =>
        {
            try
            {
                var result = await _bridge.LogEntryAsync(
                    new CaptureRequestDto(Guid.NewGuid().ToString("N"), text, Day: DateOnly.FromDateTime(DateTime.Now)));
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
        Note = button => NoteChosen?.Invoke(button),
        WorkingAfterAll = () => WorkingAfterAllChosen?.Invoke(),
        DayOff = state => { DayOffChosen?.Invoke(state); if (Day is { } day) _ = DeclareOffAsync(state, day.Date); },
        OpenToday = () => Opened?.Invoke("Today"),
        OpenInsights = () => Opened?.Invoke("Insights"),
        OpenRecap = () => Opened?.Invoke("Recap"),
    };
}
