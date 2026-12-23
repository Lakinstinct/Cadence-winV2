using Cadence.Contracts;
using Cadence.DesignSystem.Inbox;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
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
    private readonly CadenceButton _acceptAll;

    public InboxView()
    {
        // The headline is the page's title, not a small caption: the Mac's SectionHead puts the label and the control on the
        // first line and the title on the second, and the title here is what is waiting (InboxView.swift:96-106,
        // InboxContent.swift:60-65).
        _count = CadenceTypeface.Current.Block(CadenceType.Section);
        _count.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink);
        _count.TextTrimming = TextTrimming.CharacterEllipsis;
        _count.MaxLines = 1;

        // Accept all sits beside the count and only when something is waiting (InboxView.swift:96-106), because a button that
        // accepts nothing is a control that does nothing.
        _acceptAll = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Accept all", Visibility = Visibility.Collapsed };
        AutomationProperties.SetName(_acceptAll, "Accept all");
        _acceptAll.Click += (_, _) => AcceptAllRequested?.Invoke(this, EventArgs.Empty);
        var head = new StackPanel { Spacing = 0 };
        head.Children.Add(new CadenceSectionHead { Label = "INBOX", Action = _acceptAll });
        head.Children.Add(_count);

        var column = new StackPanel { Spacing = CadenceSpace.S12 };
        column.Children.Add(head);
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

    /// <summary>Raised when every waiting proposal is to be accepted at once.</summary>
    public event EventHandler? AcceptAllRequested;

    /// <summary>Raised with the proposal whose title is to be edited in place.</summary>
    public event EventHandler<string>? EditRequested;

    /// <summary>Raised with the proposal and the title it now carries, when Done is pressed.</summary>
    public event EventHandler<(string Id, string Title)>? TitleSaved;

    /// <summary>Raised when Escape leaves the title as it was.</summary>
    public event EventHandler? EditCancelled;

    /// <summary>The field the open card is using, so Return can read the words that are in it.</summary>
    private Control? _field;

    /// <summary>The proposal whose title is a field right now, or null when every card shows its words.</summary>
    private string? _editingId;

    /// <summary>Opens the field on one proposal. The list is redrawn, so the card that is editing draws its field.</summary>
    public void BeginEdit(string id, IReadOnlyList<InboxItemDto> items)
    {
        _editingId = id;
        Show(items);
    }

    /// <summary>Closes the field without writing: the title stays as it was.</summary>
    public void EndEdit(IReadOnlyList<InboxItemDto> items)
    {
        _editingId = null;
        Show(items);
    }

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

        _acceptAll.Visibility = items.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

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
        var editing = _editingId == item.Id;
        if (editing)
        {
            // The title becomes a field in the place it was drawn (InboxView.swift:168-176): the card does not jump, and the
            // origin badge beside it is untouched, which is the whole point of the row - an edit changes the words, not where
            // the entry came from.
            var field = Field(item.Title);
            Grid.SetColumn(field, 1);
            head.Children.Add(field);
        }
        else
        {
            var title = Text(CadenceType.Claim, Privacy.Title(item.Title, place), CadenceColor.Ink);
            Grid.SetColumn(title, 1);
            head.Children.Add(title);
        }
        stack.Children.Add(head);

        // Why the collector proposed it, in the collector's own words, and where it came from.
        stack.Children.Add(Text(CadenceType.Sentence, item.Why, CadenceColor.Ink2));
        stack.Children.Add(Text(
            CadenceType.Comparison,
            $"{item.Day:ddd d MMM} · proposed by {item.Origin.ToString().ToLowerInvariant()}",
            CadenceColor.Ink3));

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S8 };
        if (editing)
        {
            // Done writes, and the words it writes are the field's: only the title changes, and the row says so by leaving the
            // origin line exactly where it is (InboxModel.swift:91-118).
            // The Mac's Done is a choice button, not the primary one (InboxView.swift:203-205): while a card is being edited,
            // Accept is still the thing the row is for, and two filled buttons side by side would say otherwise.
            var done = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Done" };
            done.Click += (_, _) =>
            {
                var text = FieldText();
                if (text.Trim().Length == 0)
                {
                    // An empty title is refused here rather than sent: the core would refuse it too, and a round trip to be
                    // told what the screen can see is a worse answer than the field staying open.
                    return;
                }
                TitleSaved?.Invoke(this, (item.Id, text.Trim()));
            };
            actions.Children.Add(done);
        }
        else
        {
            var edit = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Edit" };
            edit.Click += (_, _) => EditRequested?.Invoke(this, item.Id);
            actions.Children.Add(edit);
        }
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

    /// <summary>The title as a field, in the type and place the title had, so the card does not move when it opens.</summary>
    private Control Field(string title)
    {
        Control field;
        if (Discreet)
        {
            // The platform's own masked field, for the same reason the Log's link field uses one: a title shown while it is
            // typed is the leak the mode exists to stop.
            var masked = new PasswordBox { Password = title };
            masked.KeyDown += OnFieldKey;
            field = masked;
        }
        else
        {
            var plain = new TextBox { Text = title };
            plain.KeyDown += OnFieldKey;
            field = plain;
        }

        field.HorizontalAlignment = HorizontalAlignment.Stretch;
        field.VerticalAlignment = VerticalAlignment.Center;
        field.FontSize = CadenceType.Claim.Size;

        // The Mac's inline field is a plain text field on a rounded track with a focus ring, not a boxed control with an
        // underline (LogParts.swift:131-155): the field has to sit where the title was without turning the card into a form.
        CadenceField.Dress(field);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(field, "The entry's title");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(field, "Return saves the title. Escape leaves it as it was.");
        _field = field;
        field.Loaded += (_, _) => field.Focus(FocusState.Programmatic);
        return field;
    }

    /// <summary>Return saves, Escape leaves the title as it was: the Mac's InlineTitleField, which is the same two keys.</summary>
    private void OnFieldKey(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs args)
    {
        // The rule is Cadence.DesignSystem.Inbox.InlineTitle, so both directions are pinned by a test rather than by a key
        // handler no suite can reach. An empty title is refused where it is typed: the core would refuse it too, and a round trip
        // to be told what the screen can already see is a worse answer than the field staying open.
        var action = InlineTitle.For(
            escape: args.Key == Windows.System.VirtualKey.Escape,
            enter: args.Key == Windows.System.VirtualKey.Enter,
            text: FieldText(),
            editing: _editingId is not null);
        if (action == TitleKeyAction.None) return;
        args.Handled = true;
        if (action == TitleKeyAction.Cancel)
        {
            EditCancelled?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (_editingId is not { } id) return;
        TitleSaved?.Invoke(this, (id, InlineTitle.Clean(FieldText())));
    }

    private string FieldText() => _field switch
    {
        PasswordBox masked => masked.Password,
        TextBox plain => plain.Text,
        _ => string.Empty,
    };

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
