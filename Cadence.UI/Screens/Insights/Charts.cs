using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;
// `Path` is a shape here and a file path in the BCL; the alias pins it at the top so a later using cannot change it.
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Cadence.UI.Screens.Insights;

/// <summary>
/// The nine pictures of Insights, ported from the Mac's <c>CadenceUI/Charts</c>. Every figure comes from the core's
/// <see cref="ChartFiguresDto"/>: nothing here counts, shares or ranks anything. The shapes are the Mac's own, because a
/// bar chart standing in for a calendar would look like a different chart from the one the Mac draws.
///
/// Two of the Mac's forms are approximated and say so: a bar's hatched top is clipped to the bar's rectangle rather than to
/// a top-only rounded corner, because WinUI rounds all four corners; and a dashed cell is a stroked rectangle over the cell
/// rather than a dashed border, because a Border has no dash.
/// </summary>
public static class InsightCharts
{
    /// <summary>The Mac's chart type roles, sized from the same scale as the rest of the window.</summary>
    private static class ChartType
    {
        public static readonly TypeToken Value = new("chart value", Face.Rounded, 13, 20, 800, 0, "86%");
        public static readonly TypeToken Inside = new("chart inside", Face.Rounded, 18, 24, 800, 0, "12");
        public static readonly TypeToken Layer = new("chart layer", Face.Rounded, 14, 20, 800, 0, "5");
        public static readonly TypeToken Word = new("chart word", Face.Text, 12, 16, 600, 0, "Self-started");
        public static readonly TypeToken Day = new("chart day", Face.Rounded, 11, 16, 700, 0, "29");
        public static readonly TypeToken Axis = new("chart axis", Face.Text, 11, 16, 600, 0, "W43");
        public static readonly TypeToken Tile = new("chart tile", Face.Rounded, 28, 32, 900, -0.025, "19");
    }

    /// <summary>The Mac's chart metrics (ChartSupport.swift), each a token or a sum of tokens.</summary>
    private static class Metrics
    {
        public const double Plot = CadenceSpace.S48 + CadenceSpace.S16;
        public const double MinBar = CadenceSpace.S4;
        public const double BarGap = CadenceSpace.S8;
        public const double SplitGap = CadenceSpace.S2;
        public const double ShapeTrack = CadenceSpace.S12;
        public const double ShapeLabel = CadenceSpace.S32;
        public const double LayerBase = CadenceSpace.S20 + CadenceSpace.S4;
        public const double LayerUnit = CadenceSpace.S8;
        public const double LayerGap = CadenceSpace.S2;
        public const double StrataMax = CadenceSpace.S48 * 4;
        public const double TileHeight = CadenceSpace.S48 + CadenceSpace.S32;
        public const double Swatch = CadenceSpace.S8;
    }

    /// <summary>Text on a work colour or a mixed brand fill: the light theme's ink in both themes, as the prototype has it.</summary>
    private static readonly Color OnAccent = Color.FromArgb(255, 0x12, 0x11, 0x16);

    public static FrameworkElement? Draw(ChartKind kind, ChartFiguresDto figures) => kind switch
    {
        ChartKind.PlanWeeks or ChartKind.WeekBars => WeekBars(figures),
        ChartKind.StreakRoad => Streak(figures),
        ChartKind.ConsistencyCalendar => Calendar(figures),
        ChartKind.SplitBar => Split(figures),
        ChartKind.Strata => Strata(figures),
        ChartKind.SlipReasons => Slips(figures),
        ChartKind.DayShape => DayShape(figures),
        ChartKind.CountTiles => Tiles(figures),
        _ => null,
    };

    // MARK: - Plan weeks and Reviews

    /// <summary>Bars on one shared baseline, the value over each, the week under it. A partial week is hatched.</summary>
    private static FrameworkElement WeekBars(ChartFiguresDto figures)
    {
        var scale = Math.Max(1, figures.Scale);
        var bars = new Grid { ColumnSpacing = Metrics.BarGap, VerticalAlignment = VerticalAlignment.Bottom };
        var labels = new Grid { ColumnSpacing = Metrics.BarGap, Margin = new Thickness(0, CadenceSpace.S2, 0, 0) };
        for (var i = 0; i < figures.Marks.Count; i++)
        {
            bars.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            labels.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        for (var i = 0; i < figures.Marks.Count; i++)
        {
            var mark = figures.Marks[i];
            var column = new StackPanel { Spacing = CadenceSpace.S4, VerticalAlignment = VerticalAlignment.Bottom };
            var value = Text(ChartType.Value, mark.Text ?? "-", mark.Value is null ? CadenceColor.Ink3 : CadenceColor.Ink);
            value.HorizontalAlignment = HorizontalAlignment.Center;
            column.Children.Add(value);
            if (mark.Value is > 0)
            {
                var height = Math.Max(Metrics.MinBar, Math.Min(mark.Value.Value, scale) / scale * Metrics.Plot);
                var bar = new Grid { Height = height, CornerRadius = new CornerRadius(CadenceRadius.Small) };
                if (mark.Partial)
                {
                    // The Mac's hatching: a light fill with stronger stripes, and an edge when Increase Contrast is on.
                    bar.Children.Add(new Border
                    {
                        Background = CadenceTheme.Current.Brush(Brand(mark.Family)),
                        Opacity = 0.4,
                        CornerRadius = new CornerRadius(CadenceRadius.Small),
                    });
                    bar.Children.Add(new HatchOverlay(Brand(mark.Family)));
                    bar.Children.Add(new Border
                    {
                        BorderBrush = CadenceTheme.Current.Brush(CadenceColor.Ink),
                        BorderThickness = new Thickness(CadenceStroke.Hair),
                        CornerRadius = new CornerRadius(CadenceRadius.Small),
                        Opacity = 0.6,
                    });
                }
                else
                {
                    bar.Children.Add(new Border
                    {
                        Background = CadenceTheme.Current.Brush(Brand(mark.Family)),
                        CornerRadius = new CornerRadius(CadenceRadius.Small),
                    });
                }
                column.Children.Add(bar);
            }
            Grid.SetColumn(column, i);
            bars.Children.Add(column);

            var label = Text(ChartType.Axis, mark.Label, CadenceColor.Ink3);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetColumn(label, i);
            labels.Children.Add(label);
        }

        var plot = new Grid { Height = Metrics.Plot + 20 + CadenceSpace.S4, Children = { bars } };
        var stack = new StackPanel { Spacing = 0 };
        stack.Children.Add(plot);
        stack.Children.Add(new Rectangle { Height = CadenceStroke.Hair, Fill = CadenceTheme.Current.Brush(CadenceColor.Line) });
        stack.Children.Add(labels);
        if (figures.Marks.Any(m => m.Partial))
        {
            stack.Children.Add(Text(CadenceType.Comparison, "Hatched weeks are partial.", CadenceColor.Ink3, top: CadenceSpace.S4));
        }
        return stack;
    }

    // MARK: - The streak road

    /// <summary>
    /// The road: three rows joined by half turns, filled as far as the run reaches, every milestone a numbered stop. Days off
    /// pause the run and never break it, so the road has no breaks to show.
    /// </summary>
    private static FrameworkElement Streak(ChartFiguresDto figures)
    {
        const double stroke = CadenceSpace.S16;
        const double turn = CadenceSpace.S20;
        const double head = CadenceSize.ControlToolbar;
        const double stop = CadenceSize.Chip;
        const double ring = CadenceSpace.S2;
        const double height = 2 * 2 * turn + head;

        var road = new Road(0, turn, head);
        var track = new Path
        {
            Stroke = CadenceTheme.Current.Brush(CadenceColor.Track),
            StrokeThickness = stroke,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
        };
        var fill = new Path
        {
            Stroke = CadenceTheme.Current.Brush(CadenceColor.Brand),
            StrokeThickness = stroke,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
        };
        var canvas = new Canvas();
        canvas.Children.Add(track);
        canvas.Children.Add(fill);

        var length = Math.Max(1, figures.Scale);
        var current = figures.Current ?? 0;
        var stops = new List<(int Value, FrameworkElement Mark, bool Passed)>();
        foreach (var mark in figures.Marks)
        {
            var value = (int)(mark.Value ?? 0);
            var passed = mark.State == "passed";
            var label = Text(ChartType.Day, mark.Label, passed ? CadenceColor.OnBrand : CadenceColor.Ink2);
            var circle = new Border
            {
                Width = stop,
                Height = stop,
                CornerRadius = new CornerRadius(stop / 2),
                Background = CadenceTheme.Current.Brush(passed ? CadenceColor.Brand : CadenceColor.Card),
                BorderBrush = CadenceTheme.Current.Brush(passed ? CadenceColor.Card : CadenceColor.Ink3),
                BorderThickness = new Thickness(ring),
                Child = label,
            };
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            canvas.Children.Add(circle);
            stops.Add((value, circle, passed));
        }

        FrameworkElement? headMark = null;
        if (current > 0)
        {
            var label = Text(ChartType.Value, current.ToString(), CadenceColor.OnBrand);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.Margin = new Thickness(CadenceSpace.S12, 0, CadenceSpace.S12, 0);
            headMark = new Border
            {
                MinWidth = head,
                MinHeight = head,
                CornerRadius = new CornerRadius(head / 2),
                Background = CadenceTheme.Current.Brush(CadenceColor.Brand),
                BorderBrush = CadenceTheme.Current.Brush(CadenceColor.Card),
                BorderThickness = new Thickness(ring),
                Child = label,
            };
            canvas.Children.Add(headMark);
        }

        void Place(double width)
        {
            if (width <= 0) return;
            road = new Road(width, turn, head);
            track.Data = road.Path();
            fill.Data = road.Path(Math.Min(1, (double)current / length));
            foreach (var (value, mark, _) in stops)
            {
                var point = road.PointAt(Math.Min(1, (double)value / length));
                Canvas.SetLeft(mark, point.X - stop / 2);
                Canvas.SetTop(mark, point.Y - stop / 2);
            }
            if (headMark is not null)
            {
                var point = road.PointAt(Math.Min(1, (double)current / length));
                headMark.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var size = headMark.DesiredSize;
                Canvas.SetLeft(headMark, point.X - size.Width / 2);
                Canvas.SetTop(headMark, point.Y - size.Height / 2);
            }
        }

        var host = new Grid { Height = height };
        host.Children.Add(canvas);
        host.SizeChanged += (_, e) => Place(e.NewSize.Width);
        return host;
    }

    /// <summary>Three rows of road joined by half turns, inset so the head and the caps stay inside the frame.</summary>
    private sealed class Road
    {
        private readonly double _width;
        private readonly double _turn;
        private readonly double _inset;

        public Road(double width, double turn, double head)
        {
            _width = width;
            _turn = turn;
            _inset = head / 2;
        }

        private double Left => _inset + _turn;
        private double Right => _width - _inset - _turn;
        private double Row(int n) => _inset + n * 2 * _turn;

        private (double Length, Func<double, Point> At)[] Pieces()
        {
            var r = _turn;
            var straight0 = Right - _inset;
            var straight1 = Right - Left;
            var straight2 = _width - _inset - Left;
            var arc = Math.PI * r;
            return
            [
                (straight0, d => new Point(_inset + d, Row(0))),
                (arc, d =>
                {
                    var a = -Math.PI / 2 + d / r;
                    return new Point(Right + r * Math.Cos(a), Row(0) + r + r * Math.Sin(a));
                }),
                (straight1, d => new Point(Right - d, Row(1))),
                (arc, d =>
                {
                    var a = -Math.PI / 2 - d / r;
                    return new Point(Left + r * Math.Cos(a), Row(1) + r + r * Math.Sin(a));
                }),
                (straight2, d => new Point(Left + d, Row(2))),
            ];
        }

        /// <summary>The point `fraction` of the way along the road.</summary>
        public Point PointAt(double fraction)
        {
            var pieces = Pieces();
            var total = pieces.Sum(p => p.Length);
            var d = Math.Max(0, Math.Min(1, fraction)) * total;
            foreach (var (length, at) in pieces)
            {
                if (d <= length) return at(d);
                d -= length;
            }
            return new Point(_width - _inset, Row(2));
        }

        /// <summary>The road, or the part of it up to `fraction` when the run has not filled it.</summary>
        public PathGeometry Path(double fraction = 1)
        {
            var pieces = Pieces();
            var total = pieces.Sum(p => p.Length);
            var left = Math.Max(0, Math.Min(1, fraction)) * total;
            var figure = new PathFigure { StartPoint = new Point(_inset, Row(0)), IsClosed = false, IsFilled = false };
            var r = _turn;
            var placed = 0.0;
            for (var i = 0; i < pieces.Length; i++)
            {
                var (length, at) = pieces[i];
                if (left <= placed) break;
                var take = Math.Min(length, left - placed);
                var end = at(take);
                if (i % 2 == 0)
                {
                    figure.Segments.Add(new LineSegment { Point = end });
                }
                else
                {
                    // The first turn bulges right and the second left, so they sweep opposite ways.
                    var clockwise = i == 1;
                    figure.Segments.Add(new ArcSegment
                    {
                        Point = end,
                        Size = new Size(r, r),
                        IsLargeArc = take > Math.PI * r,
                        SweepDirection = clockwise ? SweepDirection.Clockwise : SweepDirection.Counterclockwise,
                    });
                }
                placed += take;
            }
            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);
            return geometry;
        }
    }

    // MARK: - Consistency

    /// <summary>Every workday of the range by week: sealed filled, not sealed outlined, still open dashed, a day off bare.</summary>
    private static FrameworkElement Calendar(ChartFiguresDto figures)
    {
        var heads = figures.Heads ?? Array.Empty<string>();
        var days = figures.Marks
            .Select(mark => (Date: DateOnly.TryParse(mark.Label, out var date) ? date : (DateOnly?)null, Mark: mark))
            .Where(pair => pair.Date is not null)
            .Select(pair => (Date: pair.Date!.Value, pair.Mark))
            .ToList();
        var mondayOf = (DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
        var mondays = days.Select(d => mondayOf(d.Date)).Distinct().OrderBy(d => d).ToList();
        var byKey = days.ToDictionary(d => d.Date, d => d.Mark);

        var grid = new Grid { ColumnSpacing = CadenceSpace.S4, RowSpacing = CadenceSpace.S4 };
        for (var c = 0; c < heads.Count; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var head = Text(ChartType.Axis, heads[c], CadenceColor.Ink3);
            head.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetColumn(head, c);
            grid.Children.Add(head);
        }
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (var r = 0; r < mondays.Count; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (var c = 0; c < heads.Count; c++)
            {
                var date = mondays[r].AddDays(c);
                var cell = Cell(byKey.TryGetValue(date, out var mark) ? mark : null, date);
                Grid.SetRow(cell, r + 1);
                Grid.SetColumn(cell, c);
                grid.Children.Add(cell);
            }
        }

        var stack = new StackPanel { Spacing = CadenceSpace.S8 };
        stack.Children.Add(grid);
        var legend = new List<string> { "Filled: sealed." };
        if (days.Any(d => d.Mark.State == "not_sealed")) legend.Add("Outlined: not sealed.");
        if (days.Any(d => d.Mark.State == "open")) legend.Add("Dashed: still open.");
        stack.Children.Add(Text(CadenceType.Comparison, string.Join(" ", legend), CadenceColor.Ink3));
        return stack;
    }

    private static FrameworkElement Cell(ChartMarkDto? mark, DateOnly date)
    {
        var state = mark?.State ?? "off";
        var text = Text(ChartType.Day, date.Day.ToString(), state switch
        {
            "sealed" => CadenceColor.OnBrand,
            "not_sealed" or "open" => CadenceColor.Ink,
            _ => CadenceColor.Ink3,
        });
        text.HorizontalAlignment = HorizontalAlignment.Center;
        text.VerticalAlignment = VerticalAlignment.Center;

        var box = new Grid { Height = CadenceSize.ControlToolbar, MinWidth = CadenceSize.ControlToolbar };
        switch (state)
        {
            case "sealed":
                box.Children.Add(new Border
                {
                    Background = CadenceTheme.Current.Brush(CadenceColor.Brand),
                    CornerRadius = new CornerRadius(CadenceRadius.Small),
                });
                break;
            case "not_sealed":
                box.Children.Add(new Border
                {
                    BorderBrush = CadenceTheme.Current.Brush(CadenceColor.Ink),
                    BorderThickness = new Thickness(CadenceSpace.S2),
                    CornerRadius = new CornerRadius(CadenceRadius.Small),
                });
                break;
            case "open":
                box.Children.Add(new Rectangle
                {
                    Stroke = CadenceTheme.Current.Brush(CadenceColor.Ink3),
                    StrokeThickness = CadenceSpace.S2,
                    StrokeDashArray = new DoubleCollection { CadenceSpace.S4 / CadenceSpace.S2, CadenceSpace.S4 / CadenceSpace.S2 },
                    RadiusX = CadenceRadius.Small,
                    RadiusY = CadenceRadius.Small,
                });
                break;
        }
        box.Children.Add(text);
        return box;
    }

    // MARK: - Delivery

    /// <summary>Merged PRs as assigned, self-started and no ticket, each part as wide as its count and labelled inside.</summary>
    private static FrameworkElement Split(ChartFiguresDto figures)
    {
        var grid = new Grid { ColumnSpacing = Metrics.SplitGap, Height = CadenceSpace.S48 + CadenceSpace.S40 };
        var parts = figures.Marks.Where(m => (m.Value ?? 0) > 0).ToList();
        for (var i = 0; i < parts.Count; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(1, parts[i].Value ?? 0), GridUnitType.Star) });
        }
        for (var i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            var fill = part.Family is { } family ? FamilyColour(family) : CadenceColor.Track;
            var content = new StackPanel { Spacing = 0, VerticalAlignment = VerticalAlignment.Center };
            content.Children.Add(TextOnAccent(ChartType.Inside, part.Text ?? ""));
            content.Children.Add(TextOnAccent(ChartType.Word, part.Label));
            var cell = new Border
            {
                Background = CadenceTheme.Current.Brush(fill),
                CornerRadius = new CornerRadius(CadenceRadius.Small),
                Padding = new Thickness(CadenceSpace.S12, CadenceSpace.S8, CadenceSpace.S12, CadenceSpace.S8),
                Child = content,
            };
            Grid.SetColumn(cell, i);
            grid.Children.Add(cell);
        }
        return grid;
    }

    // MARK: - Beyond the plan

    /// <summary>Kinds of one thing stacked as layers, each as thick as its count, with the count and the kind printed inside.</summary>
    private static FrameworkElement Strata(ChartFiguresDto figures)
    {
        var layers = figures.Marks.Where(m => (m.Value ?? 0) > 0).ToList();
        var counts = layers.Sum(m => m.Value ?? 0);
        var room = Metrics.StrataMax - layers.Count * Metrics.LayerBase;
        var unit = counts > 0 ? Math.Min(Metrics.LayerUnit, Math.Max(0, room) / counts) : 0;

        var stack = new StackPanel { Spacing = Metrics.LayerGap };
        foreach (var layer in layers)
        {
            var count = layer.Value ?? 0;
            var row = new Grid { Padding = new Thickness(CadenceSpace.S16, 0, CadenceSpace.S16, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.Children.Add(TextOnAccent(ChartType.Layer, layer.Text ?? count.ToString()));
            var label = TextOnAccent(ChartType.Word, layer.Label);
            label.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(label, 1);
            row.Children.Add(label);
            stack.Children.Add(new Border
            {
                Height = Metrics.LayerBase + count * unit,
                Background = CadenceTheme.Current.Brush(layer.Family is { } family ? FamilyColour(family) : CadenceColor.Track),
                Child = row,
            });
        }
        return new Border { CornerRadius = new CornerRadius(CadenceRadius.Tile), Child = stack };
    }

    // MARK: - Slipped

    /// <summary>One bar per reason, largest first, the count printed inside and the reason under it.</summary>
    private static FrameworkElement Slips(ChartFiguresDto figures)
    {
        var top = Math.Max(1, figures.Scale > 0 ? figures.Scale : figures.Marks.FirstOrDefault()?.Value ?? 1);
        var mix = new[] { 1.0, 0.84, 0.76 };
        var stack = new StackPanel { Spacing = CadenceSpace.S4 };
        for (var i = 0; i < figures.Marks.Count; i++)
        {
            var reason = figures.Marks[i];
            var share = Math.Max(0.0, Math.Min(1.0, (reason.Value ?? 0) / top));
            var track = new Grid { Height = CadenceSize.Chip };
            track.Children.Add(new Border
            {
                Background = CadenceTheme.Current.Brush(CadenceColor.Track),
                CornerRadius = new CornerRadius(CadenceRadius.Small),
            });
            // The bar fills the track and its two star columns divide it: share of the width to the fill, the rest to
            // nothing. It was left-aligned before, which sized it to its own text, so every bar collapsed to a sliver at
            // the track's left edge.
            var bar = new Grid();
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(share, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - share, GridUnitType.Star) });
            var filled = new Border
            {
                Background = Mixed(CadenceColor.Brand, mix[Math.Min(i, mix.Length - 1)]),
                CornerRadius = new CornerRadius(CadenceRadius.Small),
                Padding = new Thickness(CadenceSpace.S8, 0, 0, 0),
                Child = Text(ChartType.Word, reason.Text ?? "", i == 0 ? CadenceColor.OnBrand : CadenceColor.Ink),
            };
            Grid.SetColumn(filled, 0);
            bar.Children.Add(filled);
            track.Children.Add(bar);
            stack.Children.Add(track);
            stack.Children.Add(Text(CadenceType.Comparison, reason.Label, CadenceColor.Ink3, bottom: CadenceSpace.S4));
        }
        return stack;
    }

    // MARK: - Day shape

    /// <summary>The usual first and last activity for each weekday, from workdays only, on one shared clock axis.</summary>
    private static FrameworkElement DayShape(ChartFiguresDto figures)
    {
        var ticks = figures.Ticks ?? Array.Empty<string>();
        var from = ticks.Count > 0 ? Minutes(ticks[0]) : 9 * 60;
        var to = ticks.Count > 2 ? Minutes(ticks[^1]) : 18 * 60;
        var span = Math.Max(60, to - from);

        var stack = new StackPanel { Spacing = CadenceSpace.S6 };
        foreach (var row in figures.Marks)
        {
            var line = new Grid { ColumnSpacing = CadenceSpace.S8 };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Metrics.ShapeLabel) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var day = Text(ChartType.Axis, row.Label, CadenceColor.Ink3);
            day.VerticalAlignment = VerticalAlignment.Center;
            line.Children.Add(day);

            var start = row.Text is null ? (double?)null : Minutes(row.Text);
            var end = row.Detail is null ? (double?)null : Minutes(row.Detail);
            var track = new SpanBar(
                start is null ? null : (start.Value - from) / span,
                end is null ? null : (end.Value - from) / span)
            {
                Height = Metrics.ShapeTrack,
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(track, 1);
            line.Children.Add(track);

            var text = Text(
                CadenceType.Figure,
                $"{row.Text ?? "-"} to {row.Detail ?? "-"}",
                row.Text is null && row.Detail is null ? CadenceColor.Ink3 : CadenceColor.Ink2);
            text.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(text, 2);
            line.Children.Add(text);
            stack.Children.Add(line);
        }

        var axis = new Grid { ColumnSpacing = CadenceSpace.S8 };
        axis.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Metrics.ShapeLabel) });
        axis.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (var i = 0; i < ticks.Count; i++)
        {
            var tick = Text(ChartType.Axis, ticks[i], CadenceColor.Ink3);
            tick.HorizontalAlignment = i switch
            {
                0 => HorizontalAlignment.Left,
                _ when i == ticks.Count - 1 => HorizontalAlignment.Right,
                _ => HorizontalAlignment.Center,
            };
            if (i > 0) axis.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(tick, i);
            axis.Children.Add(tick);
        }
        stack.Children.Add(axis);
        return stack;
    }

    /// <summary>A bar from one fraction of its width to another, on the axis it shares with every other day.</summary>
    private sealed class SpanBar : Canvas
    {
        private readonly double? _from;
        private readonly double? _to;
        private readonly Rectangle _bar;
        private readonly Border _track;

        public SpanBar(double? from, double? to)
        {
            _from = from;
            _to = to;
            _track = new Border
            {
                Background = CadenceTheme.Current.Brush(CadenceColor.Track),
                CornerRadius = new CornerRadius(CadenceRadius.Small),
            };
            Children.Add(_track);
            _bar = new Rectangle
            {
                Fill = CadenceTheme.Current.Brush(CadenceColor.Brand),
                RadiusX = CadenceRadius.Small,
                RadiusY = CadenceRadius.Small,
            };
            Children.Add(_bar);
            SizeChanged += (_, e) => Place(e.NewSize.Width);
        }

        private void Place(double width)
        {
            if (width <= 0) return;
            _track.Width = width;
            _track.Height = ActualHeight;
            if (_from is null || _to is null)
            {
                _bar.Visibility = Visibility.Collapsed;
                return;
            }
            var start = Math.Max(0, Math.Min(1, _from.Value));
            var end = Math.Max(start, Math.Min(1, _to.Value));
            _bar.Width = Math.Max(CadenceSpace.S4, (end - start) * width);
            SetLeft(_bar, start * width);
            SetTop(_bar, 0);
            _bar.Height = ActualHeight;
        }
    }

    // MARK: - AI

    /// <summary>A few small counts, each in its own tile with its words. A count that is unknown gets no tile.</summary>
    private static FrameworkElement Tiles(ChartFiguresDto figures)
    {
        var row = new Grid { ColumnSpacing = CadenceSpace.S8 };
        for (var i = 0; i < figures.Marks.Count; i++)
        {
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }
        for (var i = 0; i < figures.Marks.Count; i++)
        {
            var tile = figures.Marks[i];
            var content = new StackPanel { Spacing = CadenceSpace.S4 };
            content.Children.Add(Text(ChartType.Tile, tile.Text ?? "", CadenceColor.Ink));
            var words = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S6 };
            words.Children.Add(new Border
            {
                Width = Metrics.Swatch,
                Height = Metrics.Swatch,
                CornerRadius = new CornerRadius(CadenceSpace.S2),
                Background = CadenceTheme.Current.Brush(tile.Family is { } family ? FamilyColour(family) : CadenceColor.Ink),
                VerticalAlignment = VerticalAlignment.Center,
            });
            var label = Text(ChartType.Word, tile.Label, CadenceColor.Ink2);
            label.TextWrapping = TextWrapping.Wrap;
            words.Children.Add(label);
            content.Children.Add(words);
            var box = new Border
            {
                Background = CadenceTheme.Current.Brush(CadenceColor.Track),
                CornerRadius = new CornerRadius(CadenceRadius.Tile),
                Padding = new Thickness(CadenceSpace.S12),
                MinHeight = Metrics.TileHeight,
                VerticalAlignment = VerticalAlignment.Top,
                Child = content,
            };
            Grid.SetColumn(box, i);
            row.Children.Add(box);
        }
        return row;
    }

    // MARK: - Shared

    /// <summary>Diagonal stripes for a partial week, clipped to the bar they fill.</summary>
    private sealed class HatchOverlay : Grid
    {
        private readonly Canvas _canvas = new();
        private readonly ColorToken _colour;

        public HatchOverlay(ColorToken colour)
        {
            _colour = colour;
            Children.Add(_canvas);
            SizeChanged += (_, _) => Draw();
        }

        private void Draw()
        {
            _canvas.Children.Clear();
            var width = ActualWidth;
            var height = ActualHeight;
            if (width <= 0 || height <= 0) return;
            Clip = new RectangleGeometry { Rect = new Rect(0, 0, width, height) };
            for (var x = -height; x < width; x += CadenceSpace.S6)
            {
                _canvas.Children.Add(new Line
                {
                    X1 = x,
                    Y1 = height,
                    X2 = x + height,
                    Y2 = 0,
                    StrokeThickness = CadenceSpace.S6 / 2,
                    Stroke = CadenceTheme.Current.Brush(_colour),
                    Opacity = 0.85,
                });
            }
        }
    }

    /// <summary>The brand for a chart about you, or the kind of work's own colour.</summary>
    private static ColorToken Brand(Family? family) => family is { } known ? FamilyColour(known) : CadenceColor.Brand;

    private static ColorToken FamilyColour(Family family) => family switch
    {
        Family.Delivery => CadenceColor.Delivery,
        Family.Review => CadenceColor.Review,
        Family.Initiative => CadenceColor.Initiative,
        Family.Ownership => CadenceColor.Ownership,
        Family.Leadership => CadenceColor.Leadership,
        Family.Ai => CadenceColor.Ai,
        _ => CadenceColor.Ink3,
    };

    /// <summary>Text on a work colour: the light theme's ink in both themes, as the prototype's on-accent is.</summary>
    private static TextBlock TextOnAccent(TypeToken token, string text)
    {
        var block = CadenceTypeface.Current.Block(token, text);
        block.Foreground = new SolidColorBrush(OnAccent);
        block.TextWrapping = TextWrapping.NoWrap;
        return block;
    }

    /// <summary>The brand mixed toward the track, as the slip bars after the first are (prototype: 100, 84, 76).</summary>
    private static SolidColorBrush Mixed(ColorToken token, double weight)
    {
        var colour = CadenceTheme.Current.Brush(token).Color;
        return new SolidColorBrush(Color.FromArgb((byte)Math.Round(255 * weight), colour.R, colour.G, colour.B));
    }

    private static TextBlock Text(TypeToken token, string text, ColorToken colour, double top = 0, double bottom = 0)
    {
        var block = CadenceTypeface.Current.Block(token, text);
        block.Foreground = CadenceTheme.Current.Brush(colour);
        block.TextWrapping = TextWrapping.NoWrap;
        block.Margin = new Thickness(0, top, 0, bottom);
        return block;
    }

    /// <summary>Minutes after midnight of "HH:MM".</summary>
    private static int Minutes(string text)
    {
        var parts = text.Split(':');
        return parts.Length == 2 && int.TryParse(parts[0], out var hours) && int.TryParse(parts[1], out var minutes)
            ? hours * 60 + minutes
            : 0;
    }
}
