using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Cadence.UI.Screens.Recap;

/// <summary>
/// The Recap hub (the Mac's <c>Recap/RecapView.swift</c> and <c>Recap/RecapTokens.swift</c>): the last full week on its
/// butter world, the month, the cycle once a start date is set, and since your last 1:1 - then the earlier recaps on a
/// card, then the line under them.
///
/// Every word and number comes from the core's own hub. This view lays the cards out and owns the one choice a person
/// makes here, the date the 1:1 card counts from.
/// </summary>
public sealed class RecapView : UserControl
{
    private readonly StackPanel _column = new() { Spacing = CadenceSpace.S12 };
    private readonly Grid _cards = new() { ColumnSpacing = CadenceSpace.S12, RowSpacing = CadenceSpace.S12 };
    private readonly StackPanel _earlier = new() { Spacing = 0 };
    private readonly TextBlock _note;
    private readonly TextBlock _failure;
    private DatePicker? _oneOnOne;

    public RecapView()
    {
        _note = Block(CadenceType.Comparison, "", CadenceColor.Ink3);
        _note.TextWrapping = TextWrapping.Wrap;

        _failure = Block(CadenceType.Sentence, "", CadenceColor.Ink2);
        _failure.TextWrapping = TextWrapping.Wrap;
        _failure.Visibility = Visibility.Collapsed;

        var header = new StackPanel { Spacing = 0 };
        var kicker = Block(CadenceType.Label, "RECAP", CadenceColor.Ink3);
        kicker.Height = CadenceSpace.S32;
        header.Children.Add(kicker);
        var title = Block(CadenceType.Section, "Your work, told back to you.", CadenceColor.Ink);
        title.MinHeight = CadenceSpace.S32;
        header.Children.Add(title);

        _cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var earlierCard = new CadenceSurface
        {
            Kind = SurfaceKind.Card,
            InnerPadding = new Thickness(CadenceSpace.S16),
            Inner = _earlier,
        };

        _column.Children.Add(header);
        _column.Children.Add(_cards);
        _column.Children.Add(earlierCard);
        _column.Children.Add(_note);
        _column.Children.Add(_failure);

        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(CadenceSpace.WindowContent),
            Content = _column,
        };
    }

    /// <summary>Raised when the 1:1 date is changed, so the section can rebuild the hub from that day.</summary>
    public event Action<DateOnly>? OneOnOneChosen;

    /// <summary>Raised when a card is opened, with the recap it shows.</summary>
    public event Action<RecapDto>? RecapOpened;

    /// <summary>Draws the hub.</summary>
    public void Show(RecapHubDto hub)
    {
        ArgumentNullException.ThrowIfNull(hub);

        _failure.Visibility = Visibility.Collapsed;
        _cards.Visibility = Visibility.Visible;
        _cards.Children.Clear();
        _cards.RowDefinitions.Clear();

        var cards = new List<FrameworkElement>
        {
            Card(hub.Weekly, ColorWorld.Butter, $"{hub.Weekly.Name ?? "Your last full week"}, your last full week", lead: true),
            Card(hub.Monthly, ColorWorld.Forest, hub.Monthly.Title ?? "This month", lead: false),
        };
        if (hub.Cycle is { } cycle)
        {
            // The core's title already says what the recap covers ("This cycle, 1 Oct to 30 Oct"), so the kicker is the
            // title alone; appending ", this cycle" doubled it.
            cards.Add(Card(cycle, ColorWorld.Teal, cycle.Title ?? cycle.Name ?? "This cycle", lead: false));
        }
        cards.Add(OneOnOneCard(hub));

        // The lead card takes two shares and the others one each; below the compact width they stack.
        _cards.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _cards.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (var i = 0; i < cards.Count; i++)
        {
            var row = i / 2;
            var column = i % 2;
            if (row > 0 && _cards.RowDefinitions.Count <= row)
            {
                _cards.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }
            Grid.SetRow(cards[i], row);
            Grid.SetColumn(cards[i], column);
            _cards.Children.Add(cards[i]);
        }

        _earlier.Children.Clear();
        var kicker = Block(CadenceType.Label, "EARLIER", CadenceColor.Ink3);
        kicker.Margin = new Thickness(0, 0, 0, CadenceSpace.S4);
        _earlier.Children.Add(kicker);
        // The place is the row's place in the list, counted here rather than taken from the children: the kicker above is a
        // child too, so counting children made the first earlier recap "Item 2" and there was no "Item 1" on the page at all.
        // A person would have seen that as a bug, and it took a capture to see it.
        for (var place = 0; place < hub.Earlier.Count; place++)
        {
            _earlier.Children.Add(EarlierRow(hub.Earlier[place], place));
        }
        if (hub.Earlier.Count == 0)
        {
            _earlier.Children.Add(Block(CadenceType.Comparison, "No earlier recaps yet.", CadenceColor.Ink3));
        }

        _note.Text = hub.Note;
        if (_oneOnOne is not null)
        {
            _oneOnOne.Date = new DateTimeOffset(hub.OneOnOneDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        }
    }

    /// <summary>What the section says when the core could not build a hub.</summary>
    public void ShowFailure(string message)
    {
        _cards.Visibility = Visibility.Collapsed;
        _note.Text = "";
        _failure.Text = message;
        _failure.Visibility = Visibility.Visible;
    }

    // ---- Parts -----------------------------------------------------------------------------------------------------

    /// <summary>
    /// A hub card on its colour world: the kicker, "Plan done" and the share, then the core's own line. The whole card is
    /// a button, and a card with no frames is disabled rather than opening an empty story.
    /// </summary>
    private FrameworkElement Card(RecapDto recap, ColorWorld world, string kickerText, bool lead)
    {
        var body = new StackPanel { Spacing = CadenceSpace.S2 };

        var kick = Block(CadenceType.Label, kickerText.ToUpperInvariant(), world.Ink);
        kick.TextTrimming = TextTrimming.CharacterEllipsis;
        body.Children.Add(kick);

        body.Children.Add(Block(CadenceType.Sentence, "Plan done", world.Ink));
        var figure = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 0 };
        var numeral = Block(lead ? CadenceType.NumeralLarge : CadenceType.Numeral, recap.PlanPercent?.ToString() ?? "-", world.Ink);
        figure.Children.Add(numeral);
        if (recap.PlanPercent is not null)
        {
            figure.Children.Add(Block(lead ? CadenceType.NumeralUnit : CadenceType.NumeralUnit, "%", world.Ink));
        }
        body.Children.Add(figure);

        if (!string.IsNullOrEmpty(recap.Note))
        {
            var note = Block(CadenceType.Comparison, recap.Note!, world.Ink);
            note.TextWrapping = TextWrapping.Wrap;
            note.Margin = new Thickness(0, CadenceSpace.S4, 0, 0);
            body.Children.Add(note);
        }

        var card = new Button
        {
            Content = body,
            Background = CadenceTheme.Current.Brush(world.Bg),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(CadenceRadius.Card),
            Padding = new Thickness(CadenceSpace.S16),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Top,
            MinHeight = 148,
            IsEnabled = recap.Frames.Count > 0,
            UseSystemFocusVisuals = true,
        };
        card.Resources["ButtonBackground"] = CadenceTheme.Current.Brush(world.Bg);
        card.Resources["ButtonBackgroundPointerOver"] = CadenceTheme.Current.Brush(world.Bg);
        card.Resources["ButtonBackgroundPressed"] = CadenceTheme.Current.Brush(world.Bg);
        // The card's content is a StackPanel, so the platform cannot name it: it would announce "button" three times over.
        // The card's own words are its name - the kicker, the range and the figure - in the order a person reads them.
        // A name is read aloud, so it is redacted with the same rule as the words on the card: a screen reader is a surface.
        AutomationProperties.SetName(
            card,
            $"{kickerText}. {Privacy.Title(recap.Title ?? string.Empty, 0)}. Plan done {recap.PlanPercent?.ToString() ?? "unknown"} per cent.");
        card.Click += (_, _) => RecapOpened?.Invoke(recap);
        return card;
    }

    /// <summary>The 1:1 card: the kicker, the date field, the core's line and the button that opens the story.</summary>
    private FrameworkElement OneOnOneCard(RecapHubDto hub)
    {
        var body = new StackPanel { Spacing = CadenceSpace.S2 };
        var kick = Block(CadenceType.Label, "SINCE YOUR LAST 1:1", ColorWorld.Plum.Ink);
        body.Children.Add(kick);

        _oneOnOne = new DatePicker
        {
            Date = new DateTimeOffset(hub.OneOnOneDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            Margin = new Thickness(0, CadenceSpace.S8, 0, CadenceSpace.S8),
        };
        _oneOnOne.DateChanged += (_, e) =>
        {
            var picked = DateOnly.FromDateTime(e.NewDate.DateTime);
            if (picked != hub.OneOnOneDate) OneOnOneChosen?.Invoke(picked);
        };
        body.Children.Add(_oneOnOne);

        if (!string.IsNullOrEmpty(hub.OneOnOne.Note))
        {
            var note = Block(CadenceType.Comparison, hub.OneOnOne.Note!, ColorWorld.Plum.Ink);
            note.TextWrapping = TextWrapping.Wrap;
            body.Children.Add(note);
        }

        var open = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Open recap", Height = CadenceSize.ControlSecondary };
        open.Margin = new Thickness(0, CadenceSpace.S8, 0, 0);
        open.IsEnabled = hub.OneOnOne.Frames.Count > 0;
        open.Click += (_, _) => RecapOpened?.Invoke(hub.OneOnOne);
        body.Children.Add(open);

        return new Border
        {
            Background = CadenceTheme.Current.Brush(ColorWorld.Plum.Bg),
            CornerRadius = new CornerRadius(CadenceRadius.Card),
            Padding = new Thickness(CadenceSpace.S16),
            MinHeight = 148,
            Child = body,
        };
    }

    /// <summary>One row of earlier recaps: the name, the days, and the plan line or the first frame's headline.</summary>
    /// <summary>
    /// Discreet mode (docs/SPEC.md 6.7, Recap.swift:97-112): a recap is named after what happened, so its titles become their
    /// place in the list.
    /// </summary>
    public bool Discreet { get; set; }

    /// <summary>The rules, from the one place the Log, Today and the Inbox use too.</summary>
    private Cadence.DesignSystem.Privacy.Discreet Privacy => new(Discreet);

    private FrameworkElement EarlierRow(RecapRefDto recap, int place)
    {
        var grid = new Grid { MinHeight = CadenceSize.FoundRow, ColumnSpacing = CadenceSpace.S8 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var name = Block(CadenceType.Body, Privacy.Title(recap.Title, place), CadenceColor.Ink);
        Grid.SetColumn(name, 0);
        grid.Children.Add(name);

        var span = Block(CadenceType.Comparison, $"{recap.From:d MMM} to {recap.To:d MMM}", CadenceColor.Ink3);
        Grid.SetColumn(span, 1);
        grid.Children.Add(span);
        return grid;
    }

    private static TextBlock Block(TypeToken token, string text, ColorToken colour)
    {
        var block = CadenceTypeface.Current.Block(token, text);
        block.Foreground = CadenceTheme.Current.Brush(colour);
        return block;
    }
}
