using Cadence.Contracts;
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
    }

    /// <summary>The page showing, once the bridge has answered.</summary>
    public InsightsDto? Insights { get; private set; }

    public async Task LoadAsync()
    {
        var to = DateOnly.FromDateTime(DateTime.Now);
        var from = to.AddDays(-DaysBack);
        var range = new RangeDto(RangeKind.Cycle, from, to, $"{from:d MMM} to {to:d MMM}");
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
