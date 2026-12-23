using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Insights;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Cadence.UI.Screens.Insights;

/// <summary>
/// Insights (the Mac's <c>Window/InsightsSection.swift</c>, <c>Insights/</c> and <c>Charts/</c>): the nine chapters in order,
/// each with the figure the core computed, the sentence it wrote about it, and the table behind it.
///
/// Each chapter draws the picture the core named in `ChartKind` (see <see cref="InsightCharts"/>) and prints the table twin
/// under it. A chapter with nothing to draw says why in the core's own note instead of drawing an empty box.
/// </summary>
public sealed class InsightsView : UserControl
{
    private readonly StackPanel _column = new() { Spacing = CadenceSpace.S16 };
    private readonly TextBlock _range;
    private readonly StackPanel _head = new() { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S12 };
    private readonly StackPanel _segment = new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = CadenceSpace.S2,
        Height = 28,
        VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>Raised when the segment asks for another range. The section answers it, because the read is the bridge's.</summary>
    public event EventHandler<Cadence.DesignSystem.Insights.InsightsRange>? RangeChosen;

    /// <summary>The range the segment is showing, so the chosen one reads as chosen.</summary>
    public Cadence.DesignSystem.Insights.InsightsRange Range { get; private set; } =
        Cadence.DesignSystem.Insights.InsightsRange.Month;

    public InsightsView()
    {
        _range = CadenceTypeface.Current.Block(CadenceType.Label);
        _range.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);

        // The segment is the Mac's own: Week, Month, Cycle, 28 high, with the chosen one in ink and the others quiet. The row
        // that holds it is built once and kept: a UIElement has one parent, so a fresh row on every draw would take the segment
        // away from the row it already belongs to and the collection would refuse it.
        _head.Children.Add(_segment);
        _head.Children.Add(_range);
        _column.Children.Add(_head);
        DrawSegment();
        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _column,
            Padding = new Thickness(CadenceSpace.WindowContent),
        };
    }

    /// <summary>Draws the segment: one button per range, the chosen one in ink.</summary>
    private void DrawSegment()
    {
        _segment.Children.Clear();
        foreach (var range in Cadence.DesignSystem.Insights.InsightsRanges.All)
        {
            var chosen = range == Range;
            var button = new Button
            {
                Content = range.Title(),
                Height = 24,
                Padding = new Thickness(CadenceSpace.S8, 0, CadenceSpace.S8, 0),
                Background = chosen
                    ? CadenceTheme.Current.Brush(CadenceColor.Line)
                    : new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                BorderThickness = new Thickness(0),
                Foreground = CadenceTheme.Current.Brush(chosen ? CadenceColor.Ink : CadenceColor.Ink2),
            };
            var picked = range;
            button.Click += (_, _) => RangeChosen?.Invoke(this, picked);
            _segment.Children.Add(button);
        }
    }

    /// <summary>The segment a core range belongs to, or null for one the segment does not offer.</summary>
    private static Cadence.DesignSystem.Insights.InsightsRange? RangeFor(RangeKind kind) => kind switch
    {
        RangeKind.Week => Cadence.DesignSystem.Insights.InsightsRange.Week,
        RangeKind.Month => Cadence.DesignSystem.Insights.InsightsRange.Month,
        RangeKind.Cycle => Cadence.DesignSystem.Insights.InsightsRange.Cycle,
        _ => null,
    };

    /// <summary>Marks the range the page is showing, so the segment and the chapters cannot disagree.</summary>
    public void SetRange(Cadence.DesignSystem.Insights.InsightsRange range)
    {
        Range = range;
        DrawSegment();
    }

    /// <summary>
    /// Whether the streak chapter is drawn. The setting is the person's, and the streak is the only chapter it can take away:
    /// off hides the chapter rather than drawing a zero (InsightsView.swift:39-52).
    /// </summary>
    public bool ShowsStreak { get; set; } = true;

    /// <summary>Draws the page. A range with too few workdays says so in the core's own note instead of drawing chapters.</summary>
    public void Show(InsightsDto insights)
    {
        ArgumentNullException.ThrowIfNull(insights);
        _column.Children.Clear();
        // The segment follows the range the core answered with, not the last one anybody clicked: the page opens on a cycle,
        // and a segment still reading "Month" over a label reading "1 AUG TO 30 OCT" is the page disagreeing with itself.
        // Custom and SinceDate have no segment of their own, so the segment keeps the range it was showing for those.
        if (RangeFor(insights.Range.Kind) is { } shown) SetRange(shown);
        _range.Text = insights.Range.Label.ToUpperInvariant();
        _column.Children.Add(_head);

        if (insights.Forming)
        {
            _column.Children.Add(FormingCard(insights));
            return;
        }

        foreach (var chapter in Cadence.DesignSystem.Insights.InsightsChapters.Shown(insights.Chapters, ShowsStreak))
        {
            _column.Children.Add(Chapter(chapter));
        }
    }

    /// <summary>
    /// The Mac's <c>FormingCard</c> (InsightsView.swift:385-411): under fifteen counted workdays the page does not say only
    /// that patterns are forming. It gives the count it has - "Your patterns, 5 of 15 workdays" - then the reason and what is
    /// still true, in a card of the same shape as a chapter. The sentence this replaces said one thing and gave the person
    /// nothing to read, and the count is the whole point of the state.
    ///
    /// The Mac draws Tempo beside the words when the page is wide; this page has no figure yet, so the words stand alone,
    /// which is the Mac's own layout for a narrow page or a page without Tempo.
    /// </summary>
    private static CadenceSurface FormingCard(InsightsDto insights)
    {
        var stack = new StackPanel { Spacing = CadenceSpace.S8 };

        stack.Children.Add(Text(CadenceType.Label, "YOUR PATTERNS", CadenceColor.Ink3));

        var figure = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S6 };
        figure.Children.Add(Text(CadenceType.Numeral, insights.FormingWorkdays.ToString(System.Globalization.CultureInfo.InvariantCulture), CadenceColor.Ink));
        var unit = Text(CadenceType.NumeralUnit, $"of {insights.FormingOf} workdays", CadenceColor.Ink3);
        unit.VerticalAlignment = VerticalAlignment.Bottom;
        unit.Margin = new Thickness(0, 0, 0, CadenceSpace.S6);
        figure.Children.Add(unit);
        stack.Children.Add(figure);

        stack.Children.Add(Text(
            CadenceType.Claim,
            insights.FormingNote ?? "Trends appear after three weeks, because two points are not a pattern.",
            CadenceColor.Ink));
        stack.Children.Add(Text(CadenceType.Comparison, "Until then, here is what is already true.", CadenceColor.Ink3));

        return new CadenceSurface
        {
            Kind = SurfaceKind.Card,
            InnerPadding = new Thickness(CadenceSpace.S16),
            Inner = stack,
        };
    }

    private static CadenceSurface Chapter(InsightsChapterDto chapter)
    {
        var stack = new StackPanel { Spacing = CadenceSpace.S8 };

        stack.Children.Add(Text(CadenceType.Label, chapter.Label.ToUpperInvariant(), CadenceColor.Ink3));

        // The figure, its unit beside it, and the claim underneath: the Mac's own order.
        var figure = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S6 };
        figure.Children.Add(Text(CadenceType.Numeral, chapter.Number, CadenceColor.Ink));
        if (!string.IsNullOrEmpty(chapter.Unit))
        {
            var unit = Text(CadenceType.NumeralUnit, chapter.Unit, CadenceColor.Ink3);
            unit.VerticalAlignment = VerticalAlignment.Bottom;
            unit.Margin = new Thickness(0, 0, 0, CadenceSpace.S6);
            figure.Children.Add(unit);
        }

        stack.Children.Add(figure);
        stack.Children.Add(Text(CadenceType.Claim, chapter.Claim, CadenceColor.Ink));
        if (!string.IsNullOrEmpty(chapter.Comparison))
        {
            stack.Children.Add(Text(CadenceType.Comparison, chapter.Comparison, CadenceColor.Ink3));
        }

        // The picture, then the table twin behind it: the Mac's own order, and the table stays even when there is no
        // picture, because it carries the same figures the picture would.
        if (chapter.Chart is { } kind && chapter.Figures is { } figures && InsightCharts.Draw(kind, figures) is { } picture)
        {
            stack.Children.Add(picture);
        }
        else if (!string.IsNullOrEmpty(chapter.Note))
        {
            stack.Children.Add(Text(CadenceType.Comparison, chapter.Note, CadenceColor.Ink3));
        }

        if (chapter.TableRows.Count > 0)
        {
            stack.Children.Add(Table(chapter));
        }

        return new CadenceSurface
        {
            Kind = SurfaceKind.Card,
            InnerPadding = new Thickness(CadenceSpace.S16),
            Inner = stack,
        };
    }

    /// <summary>The chapter's own table: the header row the core named, then its rows.</summary>
    private static UIElement Table(InsightsChapterDto chapter)
    {
        var grid = new Grid { ColumnSpacing = CadenceSpace.S12, RowSpacing = CadenceSpace.S4 };
        var columns = chapter.TableRows.Max(row => row.Count);
        for (var i = 0; i < columns; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        for (var r = 0; r < chapter.TableRows.Count; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var row = chapter.TableRows[r];
            for (var c = 0; c < row.Count; c++)
            {
                var cell = Text(
                    r == 0 ? CadenceType.Label : CadenceType.Comparison,
                    row[c],
                    r == 0 ? CadenceColor.Ink3 : CadenceColor.Ink);
                Grid.SetRow(cell, r);
                Grid.SetColumn(cell, c);
                grid.Children.Add(cell);
            }
        }

        return grid;
    }

    private static TextBlock Text(TypeToken token, string text, ColorToken colour)
    {
        var block = CadenceTypeface.Current.Block(token, text);
        block.Foreground = CadenceTheme.Current.Brush(colour);
        block.TextWrapping = TextWrapping.Wrap;
        return block;
    }
}
