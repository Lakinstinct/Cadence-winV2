using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;

namespace Cadence.UI.Screens.Inbox;

/// <summary>
/// Inbox (the Mac's <c>Window/InboxSection.swift</c> and <c>Inbox/</c>): what a collector proposed, why it proposed it, and
/// the two things a person can do about it. A proposal counts for nothing until it is accepted, so this is the only place
/// a collected entry enters the day.
/// </summary>
public sealed class InboxView : UserControl
{
    private readonly StackPanel _rows = new() { Spacing = CadenceSpace.S8 };

    /// <summary>
    /// Discreet mode (docs/SPEC.md section 6.7). An inbox title is "Item 1", "Item 2" in the order shown, which is the Mac's
    /// own rule for this list (InboxContent.swift:35-44): the collector's words about a thing are as telling as the thing.
    /// </summary>
    public bool Discreet { get; set; }

    /// <summary>The rules, from the one place the Log and Today use too.</summary>
    private Cadence.DesignSystem.Privacy.Discreet Privacy => new(Discreet);
    private readonly TextBlock _count;

    public InboxView()
    {
        _count = CadenceTypeface.Current.Block(CadenceType.Label);
        _count.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);

        var column = new StackPanel { Spacing = CadenceSpace.S12 };
        column.Children.Add(_count);
        column.Children.Add(_rows);
        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = column,
            Padding = new Thickness(CadenceSpace.WindowContent),
        };
    }

    /// <summary>Raised with the proposals to accept.</summary>
    public event EventHandler<IReadOnlyList<string>>? AcceptRequested;

    /// <summary>Raised with the proposals to dismiss.</summary>
    public event EventHandler<IReadOnlyList<string>>? DismissRequested;

    /// <summary>Draws the proposals. Nothing here decides anything; the buttons ask the core.</summary>
    public void Show(IReadOnlyList<InboxItemDto> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _rows.Children.Clear();
        // The count line is the Mac's own: one entry waiting, several, or all clear.
        _count.Text = items.Count switch
        {
            0 => "All clear.",
            1 => "1 entry waiting for you.",
            _ => $"{items.Count} entries waiting for you.",
        };

        if (items.Count == 0)
        {
            // The Mac's own empty state (InboxView.swift line 127, InboxContent.emptyTitle and .emptyLine), drawn by the
            // same component the Log uses rather than two hand-placed lines: one shape for an empty list everywhere.
            _rows.Children.Add(new Cadence.UI.Screens.Log.ListEmptyState(
                "Nothing to review.",
                "Entries from agents, dictation and backfill wait here for your yes."));
            return;
        }

        var place = 0;
        foreach (var item in items)
        {
            _rows.Children.Add(Card(item, place));
            place++;
        }

        // The Mac's footnote under the list (InboxView.swift:144-147, InboxContent.swift:29-30): what a proposal is worth until
        // it is accepted, and the promise that accepting does not rewrite where it came from.
        var footnote = Text(
            CadenceType.Comparison,
            "Proposed entries count for nothing until you accept them. Their origin never changes, even after you edit them.",
            CadenceColor.Ink3);
        footnote.TextWrapping = TextWrapping.Wrap;
        footnote.Margin = new Thickness(0, CadenceSpace.S8, 0, 0);
        _rows.Children.Add(footnote);
    }

    private CadenceSurface Card(InboxItemDto item, int place)
    {
        var stack = new StackPanel { Spacing = CadenceSpace.S8 };

        var head = new Grid { ColumnSpacing = CadenceSpace.S8 };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var dot = new Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = CadenceTheme.Current.Brush(ColourFor(item.Family)),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(dot, 0);
        head.Children.Add(dot);
        var title = Text(CadenceType.Claim, Privacy.Title(item.Title, place), CadenceColor.Ink);
        Grid.SetColumn(title, 1);
        head.Children.Add(title);
        stack.Children.Add(head);

        // Why the collector proposed it, in the collector's own words, and where it came from.
        stack.Children.Add(Text(CadenceType.Sentence, item.Why, CadenceColor.Ink2));
        stack.Children.Add(Text(
            CadenceType.Comparison,
            $"{item.Day:ddd d MMM} · proposed by {item.Origin.ToString().ToLowerInvariant()}",
            CadenceColor.Ink3));

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S8 };
        var accept = new CadenceButton { Kind = ButtonKind.Primary, Label = "Accept" };
        accept.Click += (_, _) => AcceptRequested?.Invoke(this, [item.Id]);
        var dismiss = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Dismiss" };
        dismiss.Click += (_, _) => DismissRequested?.Invoke(this, [item.Id]);
        actions.Children.Add(accept);
        actions.Children.Add(dismiss);
        stack.Children.Add(actions);

        return new CadenceSurface
        {
            Kind = SurfaceKind.Card,
            InnerPadding = new Thickness(CadenceSpace.S16),
            Inner = stack,
        };
    }

    private static ColorToken ColourFor(Family family) => family switch
    {
        Family.Delivery => CadenceColor.Delivery,
        Family.Review => CadenceColor.Review,
        Family.Initiative => CadenceColor.Initiative,
        Family.Ownership => CadenceColor.Ownership,
        Family.Leadership => CadenceColor.Leadership,
        Family.Ai => CadenceColor.Ai,
        _ => CadenceColor.Ink3,
    };

    private static TextBlock Text(TypeToken token, string text, ColorToken colour)
    {
        var block = CadenceTypeface.Current.Block(token, text);
        block.Foreground = CadenceTheme.Current.Brush(colour);
        block.TextWrapping = TextWrapping.Wrap;
        return block;
    }
}
