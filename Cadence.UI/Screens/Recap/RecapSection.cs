using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.Recap;

/// <summary>
/// Recap, wired to the core: one call for the whole hub, then the screen draws it. The 1:1 date is the only choice this
/// section makes, and changing it asks the core again for a hub counted from that day.
/// </summary>
public sealed class RecapSection : UserControl, ISection
{
    private readonly ICadenceBridge _bridge;
    private readonly RecapView _view = new();
    private readonly Grid _overlay = new() { Visibility = Visibility.Collapsed };
    private readonly TextBlock _notice;
    private DateOnly? _oneOnOne;

    public RecapSection(ICadenceBridge bridge, Func<bool>? discreet = null)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        _view.Discreet = discreet?.Invoke() ?? false;
        _notice = CadenceTypeface.Current.Block(CadenceType.Body);
        _notice.Foreground = CadenceTheme.Current.Brush(CadenceColor.Warn);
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
        // The story pages over the hub rather than replacing it, so closing one lands back where it was opened, with the
        // hub still holding the answer it already had - no second call to the core to come back to.
        Grid.SetRow(_overlay, 0);
        Grid.SetRowSpan(_overlay, 2);
        root.Children.Add(_overlay);
        Content = root;

        _view.RecapOpened += OpenStory;

        _view.OneOnOneChosen += async day =>
        {
            _oneOnOne = day;
            await LoadAsync();
        };
    }

    /// <summary>Opens a recap's story over the hub. A recap with no frames has nothing to page, so it opens nothing.</summary>
    public void OpenStory(RecapDto recap)
    {
        ArgumentNullException.ThrowIfNull(recap);
        if (recap.Frames.Count == 0) return;

        // Discreet mode is the screen's, not the hub's: a story opened from a discreet recap hides Tempo, as the Mac does.
        var story = new StoryView(recap) { Discreet = _view.Discreet };
        story.Closed += CloseStory;
        _overlay.Children.Clear();
        _overlay.Children.Add(story);
        _overlay.Visibility = Visibility.Visible;
    }

    /// <summary>Closes the story and puts the hub back, as it was.</summary>
    public void CloseStory()
    {
        _overlay.Children.Clear();
        _overlay.Visibility = Visibility.Collapsed;
    }

    /// <summary>The hub the core last answered, or null before the first answer.</summary>
    public RecapHubDto? Hub { get; private set; }

    public async Task LoadAsync()
    {
        var result = await _bridge.GetRecapHubAsync(new RecapHubRequest(Guid.NewGuid().ToString("N"), _oneOnOne));
        if (result is { IsOk: true, Value: { } hub })
        {
            Hub = hub;
            _oneOnOne = hub.OneOnOneDate;
            _notice.Visibility = Visibility.Collapsed;
            _view.Show(hub);
            return;
        }

        Hub = null;
        var message = result.Error?.Message ?? "The core did not answer.";
        _notice.Text = message;
        _notice.Visibility = Visibility.Visible;
        _view.ShowFailure(message);
    }
}
