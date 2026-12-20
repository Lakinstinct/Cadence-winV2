using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.Log;

/// <summary>
/// Log, wired to the core: it asks for the entries in the last thirty days and draws what came back. A refusal is shown
/// in the core's own words rather than as an empty list, because an empty list reads as "you logged nothing" and that is
/// a different fact.
/// </summary>
public sealed class LogSection : UserControl, ISection
{
    /// <summary>How far back the screen reads when it opens. The Mac's Log opens on the current cycle.</summary>
    private const int DaysBack = 30;

    private readonly ICadenceBridge _bridge;
    private readonly LogView _view = new();
    private readonly TextBlock _notice;

    public LogSection(ICadenceBridge bridge)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        _notice = CadenceTypeface.Current.Block(CadenceType.Body);
        _notice.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink2);
        _notice.TextWrapping = TextWrapping.Wrap;
        _notice.Visibility = Visibility.Collapsed;
        _notice.Margin = new Thickness(CadenceSpace.WindowContent, CadenceSpace.S12, CadenceSpace.WindowContent, 0);

        // The parameter is named rather than left as `_`: a lambda parameter called `_` is a real variable of the event's
        // own type, so `_ = LoadAsync()` tried to assign a Task to it.
        _view.FilterChanged += filter => _ = LoadAsync();

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_notice, 0);
        root.Children.Add(_notice);
        Grid.SetRow(_view, 1);
        root.Children.Add(_view);
        Content = root;
    }

    /// <summary>The entries showing, once the bridge has answered.</summary>
    public IReadOnlyList<EntryDto> Entries { get; private set; } = [];

    public async Task LoadAsync()
    {
        var to = DateOnly.FromDateTime(DateTime.Now);
        // The filter becomes the query: the core decides what matches, so the screen and the CLI agree by construction.
        var filter = _view.Filter;
        var request = new QueryEntriesRequest(
            Guid.NewGuid().ToString("N"), to.AddDays(-DaysBack), to,
            // Written as arrays rather than collection expressions: a conditional whose other branch is null has no
            // natural type for a collection expression to take.
            Families: filter.Family is { } family ? new[] { family } : null,
            Origins: filter.Origin is { } origin ? new[] { origin } : null,
            Search: filter.SearchText);
        var result = await _bridge.QueryEntriesAsync(request);
        if (result is { IsOk: true, Value: { } page })
        {
            Entries = page.Items;
            _notice.Visibility = Visibility.Collapsed;
            _view.Show(page.Items);
            return;
        }

        Entries = [];
        _notice.Text = result.Error?.Message ?? "The core did not answer.";
        _notice.Visibility = Visibility.Visible;
    }
}
