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

    /// <summary>Whether this build of the screen is redacted, so the window can tell a stale one from a current one.</summary>
    public bool Discreet { get; }
    private readonly TextBlock _notice;

    public InboxSection(ICadenceBridge bridge, Func<bool>? discreet = null)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        // Read when the section is built: the frame builds a section again on every open, so turning the mode on and coming
        // back is a fresh build rather than a list that has to remember to redraw itself.
        Discreet = discreet?.Invoke() ?? false;
        _view.Discreet = Discreet;
        _notice = CadenceTypeface.Current.Block(CadenceType.Body);
        _notice.Foreground = CadenceTheme.Current.Brush(CadenceColor.Warn);
        _notice.TextWrapping = TextWrapping.Wrap;
        _notice.Visibility = Visibility.Collapsed;
        _notice.Margin = new Thickness(CadenceSpace.WindowContent, CadenceSpace.S12, CadenceSpace.WindowContent, 0);

        _view.AcceptRequested += async (_, ids) => await DecideAsync(ids, accept: true);
        _view.DismissRequested += async (_, ids) => await DecideAsync(ids, accept: false);

        // An edit happens on the card, not on another screen: the title becomes a field where it was and the origin beside it
        // never moves (InboxView.swift:155-215, InboxModel.swift:91-118). So the screen asks the core for nothing until Done.
        // Accept all is the same write as one accept with every id, so it goes through the same path and reports refusals the
        // same way rather than having a second way to fail.
        _view.AcceptAllRequested += async (_, _) => await DecideAsync(Items.Select(item => item.Id).ToList(), accept: true);
        _view.EditRequested += (_, id) => _view.BeginEdit(id, Items);
        _view.EditCancelled += (_, _) => _view.EndEdit(Items);
        _view.TitleSaved += async (_, change) => await SaveTitleAsync(change.Id, change.Title);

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

    /// <summary>
    /// Writes a proposal's new title through the one write path, then reads the list again. Only the title changes: the origin
    /// and the status stay, which is the promise the footnote under the list makes.
    /// </summary>
    private async Task SaveTitleAsync(string id, string title)
    {
        var result = await _bridge.UpdateEntryAsync(new UpdateEntryRequest(
            Guid.NewGuid().ToString("N"), id, Title: title));

        if (result is { IsOk: true })
        {
            _notice.Visibility = Visibility.Collapsed;
            _view.EndEdit(Items);
        }
        else
        {
            // The field stays open with its words, and the line above says why the write did not land. Closing the card would
            // lose what the person typed to a refusal they could not see.
            _notice.Text = result.Error?.Message ?? "The title was not saved.";
            _notice.Visibility = Visibility.Visible;
        }

        await LoadAsync();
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
