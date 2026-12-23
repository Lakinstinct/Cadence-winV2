using Cadence.Contracts;
using Cadence.DesignSystem;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Today;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Cadence.UI.Screens.Today;

/// <summary>
/// The band and its table twin (the Mac's <c>BandBlock</c>, TodayBandView.swift:9-60): the label "Items logged per workday",
/// the pill that switches the picture for the table, the chart or the table, and the legend under the chart.
///
/// The table is the same figures the picture prints - one column per counted workday, today last, three rows: Day, Items and
/// Usual - and it is not a fallback: it is the form of the same data for a person who reads tables rather than pictures.
/// </summary>
public sealed class BandBlock : StackPanel
{
    private readonly TodayBandDto _band;
    private readonly ColorToken _ink;
    private readonly StackPanel _body = new() { Spacing = 0 };
    private readonly FrameworkElement _chart;
    private readonly FrameworkElement _legend;

    /// <param name="band">The core's own figures: the picture and the table are drawn from one set.</param>
    /// <param name="ink">The world's ink, because the band lives on the hero's ground.</param>
    /// <param name="showTable">Opens on the table rather than the chart, which is how a capture shows both.</param>
    public BandBlock(TodayBandDto band, ColorToken ink, bool showTable = false, ColorWorld? world = null)
    {
        ArgumentNullException.ThrowIfNull(band);
        _band = band;
        _ink = ink;
        Orientation = Orientation.Vertical;
        Spacing = 0;

        var header = new Grid { Height = CadenceSize.Chip, ColumnSpacing = CadenceSpace.S8 };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var label = CadenceTypeface.Current.Block(CadenceType.Label, "Items logged per workday");
        label.Foreground = CadenceTheme.Current.Brush(_ink);
        label.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
        label.VerticalAlignment = VerticalAlignment.Center;
        header.Children.Add(label);

        // The chart and the legend exist before the pill is wired, so the pill's handler is closing over values rather than over
        // fields that are still null at that moment - which the nullable analysis was right to flag.
        _chart = new TodayBandView(band, world);
        _legend = Legend();

        var toggle = new TwinToggle(_ink, CadenceColor.Track) { HorizontalAlignment = HorizontalAlignment.Right };
        // A block that opens on its table must say so on its own pill: a toggle reading "Table" while the table is showing is a
        // control that lies about what pressing it does. Set before the handler is wired, so opening the table is not a press.
        toggle.IsTable = showTable;
        toggle.Toggled += table =>
        {
            _chart.Visibility = table ? Visibility.Collapsed : Visibility.Visible;
            _legend.Visibility = table ? Visibility.Collapsed : Visibility.Visible;
            _body.Children.Clear();
            _body.Children.Add(table ? Table() : _chart);
            if (!table) _body.Children.Add(_legend);
        };
        Grid.SetColumn(toggle, 1);
        header.Children.Add(toggle);
        Children.Add(header);

        _body.Children.Add(showTable ? Table() : _chart);
        if (!showTable) _body.Children.Add(_legend);
        Children.Add(_body);
    }

    /// <summary>
    /// The legend under the chart: the first date, the words, and today's date, in the Mac's order. Hidden from a screen
    /// reader because the chart already says all of it in one sentence.
    /// </summary>
    private FrameworkElement Legend()
    {
        var line = new Grid { ColumnSpacing = CadenceSpace.S8, Margin = new Thickness(0, CadenceSpace.S4, 0, CadenceSpace.S8) };
        line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var first = CadenceTypeface.Current.Block(CadenceType.Comparison, _band.History.Count > 0 ? ShortDate(_band.History[0].Date) : string.Empty);
        first.Foreground = CadenceTheme.Current.Brush(_ink);
        line.Children.Add(first);

        var words = CadenceTypeface.Current.Block(CadenceType.Comparison, _band.Legend);
        words.Foreground = CadenceTheme.Current.Brush(_ink);
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        words.MaxLines = 1;
        words.HorizontalAlignment = HorizontalAlignment.Center;
        Grid.SetColumn(words, 1);
        line.Children.Add(words);

        var last = CadenceTypeface.Current.Block(CadenceType.Comparison, ShortDate(_band.Date));
        last.Foreground = CadenceTheme.Current.Brush(_ink);
        Grid.SetColumn(last, 2);
        line.Children.Add(last);

        AutomationProperties.SetAccessibilityView(line, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
        return line;
    }

    /// <summary>
    /// The table twin: one column per counted workday, today last, and the three rows the Mac draws - the day, the items
    /// logged, and that day's usual range, with "-" where there was none rather than a zero the picture never printed.
    /// </summary>
    private FrameworkElement Table()
    {
        var grid = new Grid { ColumnSpacing = CadenceSpace.S12, Padding = new Thickness(0, CadenceSpace.S8, 0, CadenceSpace.S8) };
        var rows = _band.TableRows;
        for (var column = 0; column <= rows.Count; column++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        }

        string[][] lines =
        [
            ["Day", .. rows.Select(row => row.Count > 0 ? row[0] : string.Empty)],
            ["Items", .. rows.Select(row => row.Count > 1 ? row[1] : string.Empty)],
            ["Usual", .. rows.Select(row => row.Count > 2 ? row[2] : string.Empty)],
        ];
        TypeToken[] roles = [CadenceType.Label, CadenceType.Body, CadenceType.Comparison];

        for (var row = 0; row < lines.Length; row++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (var column = 0; column < lines[row].Length; column++)
            {
                var cell = CadenceTypeface.Current.Block(roles[row], lines[row][column]);
                cell.Foreground = CadenceTheme.Current.Brush(row == 0 && column == 0 ? _ink : CadenceColor.Ink);
                cell.Margin = new Thickness(0, 0, 0, CadenceSpace.S8);
                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, column);
                grid.Children.Add(cell);
            }
        }

        var scroller = new ScrollViewer
        {
            Content = grid,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Auto,
        };
        AutomationProperties.SetName(scroller, "Items logged per workday, as a table");
        return scroller;
    }

    private static string ShortDate(DateOnly date) => date.ToString("d MMM", System.Globalization.CultureInfo.CurrentCulture);
}
