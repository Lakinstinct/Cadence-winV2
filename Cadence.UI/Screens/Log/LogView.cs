using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;

namespace Cadence.UI.Screens.Log;

/// <summary>
/// Log (the Mac's <c>Window/LogSection.swift</c> and <c>Log/</c>): the entries in a range, newest first, one row each with
/// the family's own colour, its day and the time it happened.
///
/// This first cut reads and draws; the filters, the search field and the edit and link flows arrive with their own
/// commits, so nothing here is a control that does nothing. What it does not do is say it does something it does not.
/// </summary>
public sealed class LogView : UserControl
{
    private readonly StackPanel _column = new() { Spacing = CadenceSpace.S12 };
    private readonly StackPanel _rows = new() { Spacing = CadenceSpace.S4 };
    private readonly TextBlock _count;

    public LogView()
    {
        _count = CadenceTypeface.Current.Block(CadenceType.Label);
        _count.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);
        _column.Children.Add(_count);
        _column.Children.Add(_rows);
        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _column,
            Padding = new Thickness(CadenceSpace.WindowContent),
        };
    }

    /// <summary>Draws the entries. Every string is one the core answered; the only words added are the count's.</summary>
    public void Show(IReadOnlyList<EntryDto> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        _rows.Children.Clear();
        _count.Text = entries.Count == 1 ? "1 ENTRY" : $"{entries.Count} ENTRIES";
        if (entries.Count == 0)
        {
            _rows.Children.Add(Text(CadenceType.Body, "Nothing is logged in this range.", CadenceColor.Ink3));
            return;
        }

        foreach (var entry in entries)
        {
            _rows.Children.Add(Row(entry));
        }
    }

    private static UIElement Row(EntryDto entry)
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

        var title = Text(CadenceType.Body, entry.Title, CadenceColor.Ink);
        title.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(title, 1);
        row.Children.Add(title);

        // The day and the time as the entry records them; an entry with no time shows only its day.
        var when = entry.OccurredAt is { } at
            ? $"{entry.Day:ddd d MMM} {at:HH:mm}"
            : $"{entry.Day:ddd d MMM}";
        var stamp = Text(CadenceType.Figure, when, CadenceColor.Ink3);
        stamp.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(stamp, 2);
        row.Children.Add(stamp);

        return row;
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
