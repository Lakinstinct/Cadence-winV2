using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.Inbox;

/// <summary>
/// Inbox, wired to the core: it lists what a collector proposed, and accepts or dismisses it through the same bridge calls
/// the Mac's Inbox uses. A refusal is shown with the core's own reason, one line per proposal it would not take, rather
/// than the list silently keeping an item that was pressed.
/// </summary>
public sealed class InboxSection : UserControl, ISection
{
    private readonly ICadenceBridge _bridge;
    private readonly InboxView _view = new();
    private readonly TextBlock _notice;

    public InboxSection(ICadenceBridge bridge)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        _notice = CadenceTypeface.Current.Block(CadenceType.Body);
        _notice.Foreground = CadenceTheme.Current.Brush(CadenceColor.Warn);
        _notice.TextWrapping = TextWrapping.Wrap;
        _notice.Visibility = Visibility.Collapsed;
        _notice.Margin = new Thickness(CadenceSpace.WindowContent, CadenceSpace.S12, CadenceSpace.WindowContent, 0);

        _view.AcceptRequested += async (_, ids) => await DecideAsync(ids, accept: true);
        _view.DismissRequested += async (_, ids) => await DecideAsync(ids, accept: false);

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_notice, 0);
        root.Children.Add(_notice);
        Grid.SetRow(_view, 1);
        root.Children.Add(_view);
        Content = root;
    }

    /// <summary>The proposals showing, once the bridge has answered.</summary>
    public IReadOnlyList<InboxItemDto> Items { get; private set; } = [];

    public async Task LoadAsync()
    {
        var result = await _bridge.ListInboxAsync(new PlainRequest(Guid.NewGuid().ToString("N")));
        if (result is { IsOk: true, Value: { } items })
        {
            Items = items;
            _notice.Visibility = Visibility.Collapsed;
            _view.Show(items);
            return;
        }

        Items = [];
        _notice.Text = result.Error?.Message ?? "The core did not answer.";
        _notice.Visibility = Visibility.Visible;
    }

    /// <summary>Accepts or dismisses one proposal, then reads the list again so what is shown is what the store holds.</summary>
    private async Task DecideAsync(IReadOnlyList<string> ids, bool accept)
    {
        var id = Guid.NewGuid().ToString("N");
        var result = accept
            ? await _bridge.AcceptInboxAsync(new InboxAcceptRequest(id, ids))
            : await _bridge.DismissInboxAsync(new InboxDismissRequest(id, ids));

        if (result is { IsOk: true, Value: { } outcome } && outcome.Refused.Count > 0)
        {
            _notice.Text = string.Join(
                "\n",
                outcome.Refused.Select(refusal => $"Not accepted: {refusal.Reason}"));
            _notice.Visibility = Visibility.Visible;
        }
        else if (!result.IsOk)
        {
            _notice.Text = result.Error?.Message ?? "The core did not answer.";
            _notice.Visibility = Visibility.Visible;
        }
        else
        {
            _notice.Visibility = Visibility.Collapsed;
        }

        await LoadAsync();
    }
}
