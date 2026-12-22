using Cadence.Contracts;
using Cadence.DesignSystem.Insights;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.Insights;

/// <summary>
/// Insights, wired to the core: it asks for the last ninety days - the Mac's own default cycle - and draws the chapters the
/// core computed. The core decides whether there are enough workdays to say anything; this screen does not second-guess it,
/// it shows the note instead.
/// </summary>
public sealed class InsightsSection : UserControl, ISection
{
    private const int DaysBack = 90;

    private readonly ICadenceBridge _bridge;
    private readonly InsightsView _view = new();
    private readonly TextBlock _notice;

    public InsightsSection(ICadenceBridge bridge)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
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
        Content = root;

        // The segment asks for a range and the section reads it: the view draws, the bridge is asked, and the two cannot drift
        // apart because the range the page shows comes back from the core with its own label.
        _view.RangeChosen += (_, range) =>
        {
            _view.SetRange(range);
            _ = ShowAsync(range);
        };
    }

    /// <summary>The page showing, once the bridge has answered.</summary>
    public InsightsDto? Insights { get; private set; }

    /// <summary>The range the page is showing, from the segment's own choice. Month is the Mac's opening range.</summary>
    public Cadence.DesignSystem.Insights.InsightsRange Range { get; private set; } = Cadence.DesignSystem.Insights.InsightsRange.Month;

    /// <summary>Switches the range and reads it again, which is what the segment's three choices do.</summary>
    public Task ShowAsync(Cadence.DesignSystem.Insights.InsightsRange range)
    {
        Range = range;
        return LoadAsync();
    }

    public async Task LoadAsync()
    {
        // The range's own days are the core's rule, ported to InsightsRanges: a week from Monday, a month from the first, a
        // cycle from the review cycle's start. Nothing here counts back a number of days.
        var range = Range.ToRange(DateOnly.FromDateTime(DateTime.Now));
        var result = await _bridge.GetInsightsAsync(new RangeRequest(Guid.NewGuid().ToString("N"), range));
        if (result is { IsOk: true, Value: { } insights })
        {
            Insights = insights;
            _notice.Visibility = Visibility.Collapsed;
            _view.Show(insights);
            return;
        }

        Insights = null;
        _notice.Text = result.Error?.Message ?? "The core did not answer.";
        _notice.Visibility = Visibility.Visible;
    }
}
