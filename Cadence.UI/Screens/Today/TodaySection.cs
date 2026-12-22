using Cadence.Contracts;
using TaskStatus = Cadence.Contracts.TaskStatus;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Today;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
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

    public TodaySection(
        ICadenceBridge bridge, Func<bool>? showStreak = null, Func<bool>? showTempo = null, Action<string>? openSection = null)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        _view.ShowStreak = showStreak?.Invoke() ?? true;
        _view.ShowTempo = showTempo?.Invoke() ?? true;

        // Today's own field saves through the same call the panel uses, and its found card leads to the Log rather than to a
        // second list. Both are the host's, so this section stays a reader of the bridge and a drawer of the day.
        _view.Save = async text =>
        {
            var result = await _bridge.LogEntryAsync(
                new CaptureRequestDto(Guid.NewGuid().ToString("N"), text, Day: DateOnly.FromDateTime(DateTime.Now)));
            if (result is { IsOk: false }) return result.Error?.Message ?? "The line was not saved.";
            await LoadAsync();
            return null;
        };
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

    /// <summary>The frame's way in: load today.</summary>
    public Task LoadAsync() => LoadAsync(null);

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
