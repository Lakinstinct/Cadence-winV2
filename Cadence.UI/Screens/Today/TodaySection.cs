using Cadence.Contracts;
using TaskStatus = Cadence.Contracts.TaskStatus;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Panel;
using Cadence.DesignSystem.Sheets;
using Cadence.DesignSystem.Today;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.Screens;
using Cadence.UI.Screens.Sheets;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.Today;

/// <summary>
/// Today, wired to the core: it asks the bridge for the day, draws what came back, and says plainly when the call failed
/// rather than drawing an empty day that looks like a quiet one. The failure's own words are the core's, so a refusal is
/// never reworded into something friendlier.
/// </summary>
public sealed class TodaySection : UserControl, ISection
{
    private readonly ICadenceBridge _bridge;
    private readonly TodayView _view = new();
    private readonly TextBlock _notice;
    private Action<string>? _openSection;

    /// <summary>Whether this build of the page is redacted, kept so the sheets it opens read the same way the page does.</summary>
    private readonly bool _discreet;

    /// <summary>Which day the page is on: the live day, or an earlier one stepped back to (DayBrowser.swift).</summary>
    private readonly Cadence.DesignSystem.Today.DayBrowser _browser = new();

    /// <summary>Whether Tempo is on in Settings, kept so the sealing moment draws it or leaves its slot empty.</summary>
    private readonly bool _showsTempo;

    public TodaySection(
        ICadenceBridge bridge, Func<bool>? showStreak = null, Func<bool>? showTempo = null, Action<string>? openSection = null,
        Func<bool>? discreet = null)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        _view.ShowTempo = showTempo?.Invoke() ?? true;
        _showsTempo = _view.ShowTempo;
        // Read once, when the section is built: the frame rebuilds a section on every open, so a mode that changes while the
        // window is open reaches the page the next time it is opened rather than never.
        _discreet = discreet?.Invoke() ?? false;
        _view.Discreet = _discreet;
        _view.StepRequested += by => _ = StepAsync(by);
        _view.BackToTodayRequested += () => _ = BackToTodayAsync();
        _view.ReopenRequested += () => _ = ReopenAsync();
        _view.WrapUpYesterday = yesterday => _ = WrapUpYesterdayAsync(yesterday);

        // Today's own field saves through the same call the panel uses, and its found card leads to the Log rather than to a
        // second list. Both are the host's, so this section stays a reader of the bridge and a drawer of the day.
        _view.Parse = async text =>
        {
            var answer = await _bridge.ParseCaptureAsync(
                new ParseCaptureRequest(Guid.NewGuid().ToString("N"), text));
            return answer.IsOk ? answer.Value : null;
        };
        _view.Save = async (text, kind) =>
        {
            var result = await _bridge.LogEntryAsync(
                new CaptureRequestDto(Guid.NewGuid().ToString("N"), text, kind, Day: DateOnly.FromDateTime(DateTime.Now)));
            if (result is { IsOk: false })
            {
                // A write that did not land is the window's to say, once, at the top: the Mac's IssueBanner, with the reason,
                // the text that is still safe in the field, and the two things a person can do about it.
                var error = result.Error ?? CadenceError.Other("The line was not saved.");
                Notice?.Invoke(new IssueBanner(
                    error,
                    canCopy: text.Length > 0,
                    copy: () =>
                    {
                        var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
                        package.SetText(text);
                        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
                    },
                    dismiss: () => Notice?.Invoke(null)));
                return error.Message;
            }

            Notice?.Invoke(null);
            await LoadAsync();
            return null;
        };
        _openSection = openSection;
        _view.OpenLog = () => openSection?.Invoke("Log");
        _notice = CadenceTypeface.Current.Block(CadenceType.Body);
        _notice.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink2);
        _notice.TextWrapping = TextWrapping.Wrap;
        _notice.Visibility = Visibility.Collapsed;
        _notice.Margin = new Thickness(CadenceSpace.WindowContent, CadenceSpace.S12, CadenceSpace.WindowContent, 0);

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_notice, 0);
        root.Children.Add(_notice);
        Grid.SetRow(_view, 1);
        root.Children.Add(_view);
        Content = root;
    }

    /// <summary>The day showing, once the bridge has answered.</summary>
    public DayStateDto? Day { get; private set; }

    /// <summary>
    /// Where the window shows a banner, or null to take one away. The frame owns the notice row, so the section asks it rather
    /// than drawing a second banner of its own.
    /// </summary>
    public Action<UIElement?>? Notice { get; set; }

    /// <summary>A sheet the day's action asked for. The window hosts it, because a sheet belongs to the window.</summary>
    public event Action<UIElement>? SheetRequested;

    /// <summary>The sheet is done with; the window takes it away.</summary>
    public event Action? SheetClosed;

    /// <summary>The frame's way in: load today.</summary>
    public Task LoadAsync() => LoadAsync(null);

    /// <summary>Steps a day back or forward. The arrows stop at today, so the live day is the last one they reach.</summary>
    private async Task StepAsync(int by)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        _browser.Follow(today);
        if (!_browser.Step(by, today)) return;
        await LoadAsync(_browser.Shown(today));
    }

    /// <summary>
    /// Reopens the sealed day on the page, so it can be changed and sealed again. The core decides whether that is allowed; a
    /// refusal is the window's notice rather than a page that pretends the day opened.
    /// </summary>
    private async Task ReopenAsync()
    {
        if (Day is not { } day) return;
        var result = await _bridge.ReopenDayAsync(new DayRequest(Guid.NewGuid().ToString("N"), day.Date));
        if (result is { IsOk: true, Value: { } reopened })
        {
            Day = reopened;
            _view.Action = ActionFor(reopened);
            _view.Show(reopened);
            return;
        }

        var error = result.Error ?? CadenceError.Other("The day was not reopened.");
        Notice?.Invoke(new IssueBanner(error, canCopy: false, copy: () => { }, dismiss: () => Notice?.Invoke(null)));
    }

    /// <summary>Escape, or leaving the page: the live day comes back.</summary>
    private async Task BackToTodayAsync()
    {
        if (_browser.Shown(DateOnly.FromDateTime(DateTime.Now)) is null) return;
        _browser.BackToToday();
        await LoadAsync(null);
    }

    /// <summary>
    /// The day's one action, from the same table the panel uses. Today asks PanelContent rather than deciding for itself, so the
    /// page and the panel cannot offer two different next steps for the same day.
    /// </summary>
    public static PanelAction? ActionFor(DayStateDto day) => new PanelContent(new PanelInput
    {
        Date = day.Date,
        Story = day.Story,
        Items = day.Context?.Entries.Count ?? 0,
        StartedAt = Clock(day.StartedAt),
        SealedAt = Clock(day.SealedAt),
        Plan = day.Tasks,
        Carried = day.Carried ?? [],
        Behind = day.Behind is { } behind ? new PanelBehind(behind.Source, behind.LastSync) : null,
        ReminderPassed = day.WrapUpReminder is not null,
    }).Action;

    /// <summary>A local clock time such as "09:41", or null when the core did not send one.</summary>
    private static string? Clock(DateTimeOffset? at) => at?.ToLocalTime().ToString("HH:mm");

    /// <summary>
    /// The day's action, run from the page. The same paths the panel takes: the plan sheet and the wrap-up are sheets, a seal is
    /// a call, and the rest are places in the window.
    /// </summary>
    private void RunAction(PanelAction action)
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
                    Title = (text, index) => new Cadence.DesignSystem.Privacy.Discreet(_discreet).Title(text, index, "Task"),
                };
                sheet.Started += async () =>
                {
                    var committed = await _bridge.CommitPlanAsync(new DayRequest(Guid.NewGuid().ToString("N"), day.Date));
                    if (committed is { IsOk: false }) _notice.Text = committed.Error?.Message ?? "The plan was not saved.";
                    SheetClosed?.Invoke();
                    await LoadAsync(day.Date);
                };
                sheet.Later += () => SheetClosed?.Invoke();
                sheet.DayOffChosen += async state => await DeclareOffAsync(state, day.Date);
                SheetRequested?.Invoke(sheet);
                break;
            }

            case PanelActionKind.WrapUp:
                PresentWrapUp(day, reload: day.Date);
                break;

            case PanelActionKind.SealAsEmpty:
                _ = SealAsEmptyAsync(day.Date);
                break;

            case PanelActionKind.LastWeekRecap:
                _openSection?.Invoke("Recap");
                break;

            case PanelActionKind.FinishSetup:
            case PanelActionKind.Fix:
                _openSection?.Invoke("Settings");
                break;
        }
    }

    /// <summary>
    /// The wrap-up sheet for one day, whether the page is on it or it is the last workday offered by its card. The day being
    /// wrapped up is the day passed in; today is today. On an earlier day those differ, and that is what makes it yesterday's
    /// wrap-up inside its grace window rather than today's (WrapUpSheet.swift:13-37).
    ///
    /// <paramref name="reload"/> is the day the page reads again once the sheet closes: the day the page is on, not necessarily
    /// the day that was wrapped up, because wrapping up the last workday from today's page leaves the page on today.
    /// </summary>
    private void PresentWrapUp(DayStateDto day, DateOnly reload)
    {
        var merged = (day.Context?.Entries ?? [])
            .Where(entry => entry.Kind == EntryKind.PrMerged && entry.Ticket is not null)
            .Select(entry => entry.Ticket!.Key)
            .ToHashSet();
        var flow = new WrapUpFlow(new WrapUpDay(
            day.Date, DateOnly.FromDateTime(DateTime.Now), day.Tasks, day.Context?.Entries.Count ?? 0, merged));
        var writer = new BridgeWrapUpWriter(_bridge, () => { });
        var sheet = new WrapUpSheetView(flow, writer)
        {
            Title = (text, index) => new Cadence.DesignSystem.Privacy.Discreet(_discreet).Title(text, index, "Task"),
            DiscreetMode = _discreet,
            ShowsTempo = _showsTempo && !_discreet,
        };
        sheet.Closed += async () =>
        {
            SheetClosed?.Invoke();
            await LoadAsync(reload);
        };
        SheetRequested?.Invoke(sheet);
    }

    /// <summary>
    /// The last workday's card asks for its own day: the page is on today, so the sheet needs the previous day's plan and items,
    /// which only the core can give. The read is the same call the page makes, and a refusal is said in the window's notice
    /// rather than opening a sheet with nothing in it.
    /// </summary>
    private async Task WrapUpYesterdayAsync(YesterdayDto yesterday)
    {
        var result = await _bridge.GetDayStateAsync(new DayRequest(Guid.NewGuid().ToString("N"), yesterday.Date));
        if (result is { IsOk: true, Value: { } state })
        {
            PresentWrapUp(state, reload: DateOnly.FromDateTime(DateTime.Now));
            return;
        }

        var error = result.Error ?? CadenceError.Other("The last workday could not be read.");
        _notice.Text = error.Message;
        _notice.Visibility = Visibility.Visible;
    }

    /// <summary>Seals a day with nothing in it, which is a real answer rather than an empty day.</summary>
    private async Task SealAsEmptyAsync(DateOnly date)
    {
        var result = await _bridge.SealDayAsync(new SealDayRequest(Guid.NewGuid().ToString("N"), date, CopyStandup: false));
        if (result is { IsOk: false }) _notice.Text = result.Error?.Message ?? "The day was not sealed.";
        await LoadAsync(date);
    }

    /// <summary>Declares a day off from the plan sheet's own submenu.</summary>
    private async Task DeclareOffAsync(DayState state, DateOnly date)
    {
        // One rule, shared with the panel: DayOff.KindOf answers null for a state that is not a day-off reason. Anything else used
        // to fall through to Weekend here and in PanelSection, so a state nobody meant to pass declared a weekend - a plausible
        // answer to a question that was never asked.
        if (DayOff.KindOf(state) is not { } kind)
        {
            _notice.Text = "That is not a day-off reason, so nothing was declared.";
            SheetClosed?.Invoke();
            return;
        }

        var result = await _bridge.DeclareDayAsync(new DeclareDayRequest(Guid.NewGuid().ToString("N"), date, kind));
        if (result is { IsOk: false }) _notice.Text = result.Error?.Message ?? "The day was not declared.";
        SheetClosed?.Invoke();
        await LoadAsync(date);
    }

    /// <summary>
    /// Ticks a plan row. The write is the bridge's, and the day is read again afterwards, so a tick the store refused never
    /// stands on the page.
    /// </summary>
    private async void Tick(PlanTaskDto task)
    {
        var result = await _bridge.ResolvePlanTaskAsync(
            new ResolvePlanTaskRequest(Guid.NewGuid().ToString("N"), task.Id, TaskResolution.Done));
        if (result is { IsOk: false }) _notice.Text = result.Error?.Message ?? "The tick was not saved.";
        await LoadAsync(Day?.Date);
    }

    /// <summary>
    /// The day a failed read draws: no tasks, no story of its own, and the store-problem state, so the layout is the failure's
    /// and the hero says what the core said rather than a day's sentence it does not have.
    /// </summary>
    private static DayStateDto EmptyDay(DateOnly? day, CadenceError? error)
    {
        var date = day ?? DateOnly.FromDateTime(DateTime.Now);
        return new DayStateDto(
            date, DayKind.Workday, null, null, null, null, [], new DayRingDto(0, 0, 0, 0, []),
            null, new DayStoryDto(DayState.StoreProblem, "", error?.Message ?? "The core did not answer.", "", ""));
    }

    /// <summary>Asks the core for the day and draws it.</summary>
    public async Task LoadAsync(DateOnly? day)
    {
        var request = new DayRequest(Guid.NewGuid().ToString("N"), day ?? DateOnly.FromDateTime(DateTime.Now));
        var result = await _bridge.GetDayAsync(request);
        if (result is { IsOk: true, Value: { } state })
        {
            Day = state;
            _notice.Visibility = Visibility.Collapsed;
            _view.Action = ActionFor(state);
            _view.RunAction = RunAction;
            _view.Tick = Tick;
            // The page is told which day it is looking at, because the way back is the page's to draw and the section's to know.
            _view.EarlierDay = state.Date != DateOnly.FromDateTime(DateTime.Now);
            _view.Show(state);
            return;
        }

        Day = null;
        _notice.Text = result.Error?.Message ?? "The core did not answer.";
        _notice.Visibility = Visibility.Visible;

        // The failure card is drawn from the error's own kind, and its first action asks the same question again. A read that
        // fails again lands here again, which is the Mac's behaviour: the card stays until the store answers.
        _view.FailureKind = FailureCopy.KindOf(result.Error);
        _view.OnFailure = action =>
        {
            if (action is FailureAction.TryAgain or FailureAction.RestoreBackup) _ = LoadAsync(day);
        };
        _view.Show(EmptyDay(day, result.Error));
    }
}
