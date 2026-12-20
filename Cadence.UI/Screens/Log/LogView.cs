using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace Cadence.UI.Screens.Log;

/// <summary>
/// Log (the Mac's <c>Window/LogSection.swift</c> and <c>Log/</c>): the entries in a range, newest first, one row each with
/// the family's own colour, its day and the time it happened.
///
/// The search field and the two chip rows narrow the list by asking the core again, never by filtering what is on screen:
/// the core owns what matches. The edit and link flows arrive with their own commits, so nothing here is a control that
/// does nothing.
/// </summary>
public sealed class LogView : UserControl
{
    private readonly StackPanel _column = new() { Spacing = CadenceSpace.S12 };
    private readonly StackPanel _rows = new() { Spacing = CadenceSpace.S4 };
    private readonly TextBlock _count;
    private readonly TextBox _search = new() { PlaceholderText = "Search titles, tickets and notes" };
    private readonly List<CadenceFilterChip> _familyChips = [];
    private readonly List<CadenceFilterChip> _originChips = [];
    private readonly CadenceButton _clear;
    private bool _quiet;

    public LogView()
    {
        _count = CadenceTypeface.Current.Block(CadenceType.Label);
        _count.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);

        _clear = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Clear filters", Visibility = Visibility.Collapsed };
        _clear.Click += (_, _) => ApplyFilter(new LogFilterState(), notify: true);

        // The bar stays put and the list scrolls under it, which is the Mac's own arrangement: its search field sits in the
        // section head and its filters above the ScrollView, not inside it. A search field that scrolls away is a control
        // you cannot reach while reading the thing you searched.
        _column.Children.Add(_count);
        _column.Children.Add(_rows);
        var scroller = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _column,
            Padding = new Thickness(CadenceSpace.WindowContent, 0, CadenceSpace.WindowContent, CadenceSpace.WindowContent),
        };

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var bar = FilterBar();
        bar.Margin = new Thickness(CadenceSpace.WindowContent, CadenceSpace.WindowContent, CadenceSpace.WindowContent, CadenceSpace.S12);
        root.Children.Add(bar);
        Grid.SetRow(scroller, 1);
        root.Children.Add(scroller);
        Content = root;
    }

    /// <summary>The filter the list is showing, and the one the core was asked about.</summary>
    public LogFilterState Filter { get; private set; } = new();

    /// <summary>Raised when the person changes the filter, so the section can ask the core again.</summary>
    public event Action<LogFilterState>? FilterChanged;

    /// <summary>Draws the entries. Every string is one the core answered; the only words added are the count's.</summary>
    public void Show(IReadOnlyList<EntryDto> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        _rows.Children.Clear();
        _count.Text = entries.Count == 1 ? "1 ENTRY" : $"{entries.Count} ENTRIES";
        if (entries.Count == 0)
        {
            // Two different facts, so two different sentences: nothing logged, or nothing matching what was asked for.
            var filtered = !Filter.IsClear;
            _rows.Children.Add(Text(
                CadenceType.Body,
                filtered ? "Nothing matches." : "Nothing is logged in this range.",
                CadenceColor.Ink3));
            if (filtered)
            {
                var clear = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Clear filters" };
                clear.Click += (_, _) => ApplyFilter(new LogFilterState(), notify: true);
                _rows.Children.Add(clear);
            }
            return;
        }

        foreach (var entry in entries)
        {
            _rows.Children.Add(Row(entry));
        }
    }

    /// <summary>
    /// The search field, the two chip rows and Clear. A chip row picks one value or none: pressing the one that is on turns
    /// it off, which is the Mac's own behaviour.
    /// </summary>
    private FrameworkElement FilterBar()
    {
        var bar = new StackPanel { Spacing = CadenceSpace.S8 };
        _search.TextChanged += (_, _) =>
        {
            if (_quiet) return;
            ApplyFilter(Filter.WithSearch(_search.Text), notify: true);
        };
        bar.Children.Add(_search);

        var families = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S8 };
        foreach (var family in LogFilterState.Families)
        {
            var chip = new CadenceFilterChip { Label = family.ToString() };
            chip.Toggled += (_, on) =>
            {
                if (_quiet) return;
                ApplyFilter(Filter.WithFamily(on ? family : null), notify: true);
            };
            _familyChips.Add(chip);
            families.Children.Add(chip);
        }
        bar.Children.Add(families);

        var origins = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S8 };
        foreach (var origin in LogFilterState.Origins)
        {
            var chip = new CadenceFilterChip { Label = OriginName(origin) };
            chip.Toggled += (_, on) =>
            {
                if (_quiet) return;
                ApplyFilter(Filter.WithOrigin(on ? origin : null), notify: true);
            };
            _originChips.Add(chip);
            origins.Children.Add(chip);
        }
        origins.Children.Add(_clear);
        bar.Children.Add(origins);
        return bar;
    }

    /// <summary>
    /// Sets the filter and paints it. `notify` is false when the caller is drawing a capture or restoring a filter, so the
    /// controls are set without asking the core again for what it already answered.
    /// </summary>
    public void ApplyFilter(LogFilterState filter, bool notify = false)
    {
        ArgumentNullException.ThrowIfNull(filter);
        Filter = filter;
        _quiet = true;
        if (_search.Text != filter.Search) _search.Text = filter.Search;
        for (var i = 0; i < _familyChips.Count; i++) _familyChips[i].IsOn = LogFilterState.Families[i] == filter.Family;
        for (var i = 0; i < _originChips.Count; i++) _originChips[i].IsOn = LogFilterState.Origins[i] == filter.Origin;
        _quiet = false;
        _clear.Visibility = filter.IsClear ? Visibility.Collapsed : Visibility.Visible;
        if (notify) FilterChanged?.Invoke(filter);
    }

    /// <summary>The origin as the chip reads it: "Self-reported", not "SelfReported".</summary>
    private static string OriginName(Origin origin) => origin switch
    {
        Origin.SelfReported => "Self-reported",
        _ => origin.ToString(),
    };

    /// <summary>Raised when a row is opened, so the section can show the entry's detail and its versions.</summary>
    public event Action<EntryDto>? EntrySelected;

    private UIElement Row(EntryDto entry)
    {
        var row = new Grid { ColumnSpacing = CadenceSpace.S8, Padding = new Thickness(0, CadenceSpace.S6, 0, CadenceSpace.S6) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var dot = new Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = CadenceTheme.Current.Brush(ColourFor(entry.Family)),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(dot, 0);
        row.Children.Add(dot);

        // The title, and beside it the Mac's after-wrap-up mark: an entry logged after its day was wrapped is a fact about
        // the entry, so it is printed rather than implied.
        var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S6, VerticalAlignment = VerticalAlignment.Center };
        var title = Text(CadenceType.Body, entry.Title, CadenceColor.Ink);
        title.VerticalAlignment = VerticalAlignment.Center;
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        line.Children.Add(title);
        if (entry.AfterSeal) line.Children.Add(AfterWrapUp());
        Grid.SetColumn(line, 1);
        row.Children.Add(line);

        // The day and the time as the entry records them; an entry with no time shows only its day.
        var when = entry.OccurredAt is { } at
            ? $"{entry.Day:ddd d MMM} {at:HH:mm}"
            : $"{entry.Day:ddd d MMM}";
        var stamp = Text(CadenceType.Figure, when, CadenceColor.Ink3);
        stamp.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(stamp, 2);
        row.Children.Add(stamp);

        // A row is a button that happens to look like a row: the platform then supplies focus, the keyboard and the
        // automation peer, and the paint comes from the template's own brush names so Windows' grey never shows.
        var theme = CadenceTheme.Current;
        var button = new Button
        {
            Content = row,
            Background = theme.Brush(CadenceColor.Card),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(CadenceRadius.Small),
            Padding = new Thickness(CadenceSpace.S8, 0, CadenceSpace.S8, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            UseSystemFocusVisuals = true,
        };
        button.Resources["ButtonBackground"] = theme.Brush(CadenceColor.Card);
        button.Resources["ButtonBackgroundPointerOver"] = theme.Brush(CadenceColor.Track);
        button.Resources["ButtonBackgroundPressed"] = theme.Brush(CadenceColor.Track);
        button.Resources["ButtonBorderBrush"] = theme.Brush(CadenceColor.Line);
        button.Resources["ButtonBorderBrushPointerOver"] = theme.Brush(CadenceColor.Line);
        button.Resources["ButtonBorderBrushPressed"] = theme.Brush(CadenceColor.Line);
        button.Click += (_, _) => EntrySelected?.Invoke(entry);
        return button;
    }

    /// <summary>
    /// The Mac's after-wrap-up mark (LogParts.swift, AfterWrapUpMark): an 11/16 badge on the brand at 18 per cent, so the
    /// mark reads as a note beside the title rather than as a warning about it.
    /// </summary>
    private static FrameworkElement AfterWrapUp()
    {
        var badge = CadenceTypeface.Current.Block(new TypeToken("list badge", Face.Text, 11, 16, 600, 0, "collected"), "After wrap-up");
        badge.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink);
        badge.VerticalAlignment = VerticalAlignment.Center;
        var brand = CadenceTheme.Current.Brush(CadenceColor.Brand).Color;
        return new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(46, brand.R, brand.G, brand.B)),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(CadenceSpace.S6, 0, CadenceSpace.S6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = badge,
        };
    }

    /// <summary>The family's colour, from the six the design system defines plus presence's own.</summary>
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
