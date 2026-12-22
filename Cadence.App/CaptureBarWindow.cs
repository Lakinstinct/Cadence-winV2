using Cadence.Contracts;
using Cadence.UI.Screens.Capture;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace Cadence.App;

/// <summary>
/// The floating capture bar (the Mac's <c>CaptureBarWindow</c>): one line, the chips the core parsed from it, and Enter to
/// save. It is its own window rather than a section, because the whole point is that it appears over whatever the person is
/// doing without bringing the main window forward.
///
/// The Mac's bar is 620 wide and sits near the top of the screen. This one is the same size and is centred on the display the
/// app is on; the rest of the Mac's chrome - the non-activating behaviour, the shadow margin, the grow-downward rule - is not
/// built yet and the row for it says so.
/// </summary>
public sealed class CaptureBarWindow : Window
{
    /// <summary>The Mac's bar width, from the design system's own constant so a capture and the window cannot disagree.</summary>
    public const int Width = Cadence.DesignSystem.Capture.CaptureBar.BarWidth;

    /// <summary>Tall enough for the field, one row of chips and the line under them, and no taller until there is more.</summary>
    public const int Height = 132;

    private readonly CaptureBarView _view = new();

    public CaptureBarWindow(ICadenceBridge bridge, Action<Cadence.DesignSystem.Sound.CadenceSound>? play = null)
    {
        ArgumentNullException.ThrowIfNull(bridge);
        Title = "Cadence";
        Content = _view;

        _view.Parse = async text =>
        {
            var result = await bridge.ParseCaptureAsync(new ParseCaptureRequest(Guid.NewGuid().ToString("N"), text));
            return result.IsOk ? result.Value : null;
        };

        _view.Save = async text =>
        {
            var result = await bridge.LogEntryAsync(
                new CaptureRequestDto(Guid.NewGuid().ToString("N"), text, Day: DateOnly.FromDateTime(DateTime.Now)));
            if (result is { IsOk: false }) return result.Error?.Message ?? "The line was not saved.";

            // The capture's own sound: it is the one cue that confirms a write landed.
            play?.Invoke(Cadence.DesignSystem.Sound.CadenceSound.CaptureSaved);
            return null;
        };

        _view.Closed += Hide;

        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(false, false);
            presenter.IsResizable = false;
            presenter.IsAlwaysOnTop = true;
        }
    }

    /// <summary>Shows the bar near the top of the display and puts the caret in the field.</summary>
    public void ShowBar()
    {
        var display = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
        var area = display.WorkArea;
        AppWindow.MoveAndResize(new RectInt32(
            area.X + ((area.Width - Width) / 2),
            area.Y + (area.Height / 6),
            Width,
            Height));
        Activate();
        _view.FocusField();
    }

    /// <summary>Puts the bar away without saving. The line is kept, as the Mac keeps it, so the next open continues it.</summary>
    public void Hide() => AppWindow.Hide();
}
