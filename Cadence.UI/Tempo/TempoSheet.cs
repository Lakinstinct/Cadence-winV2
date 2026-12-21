using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Tempo;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Tempo;

/// <summary>
/// Every Tempo pose on one page, with the note each one carries, and one state through a day (the Mac's
/// <c>Tempo/TempoSheet.swift</c>). It is a capture sheet, not a screen: it exists so a person can see all 49 poses at once
/// and so a run can prove they all draw.
///
/// The poses are held, never caught mid-gesture, which is the same rule the Mac's reference images follow. The three
/// stages at the bottom are the in-rhythm pose at three hours of one day, where the water is the plan and the beat slows
/// through the afternoon.
/// </summary>
public sealed class TempoSheet : StackPanel
{
    /// <summary>The page's width. Eight poses across, which is what the Mac's sheet lays out.</summary>
    public const double SheetWidth = 1180;

    private const int Columns = 8;
    private const double Stage = 128;
    private const double StageHeight = 200;

    /// <summary>One day in rhythm at three times: 10:00 with one of five done, 14:00 with two, 16:48 with four.</summary>
    private static readonly IReadOnlyList<(string Clock, int Hour, int Done, int Items, int UsualLow, int UsualHigh)> Day =
    [
        ("10:00", 10, 1, 1, 1, 1),
        ("14:00", 14, 2, 4, 4, 6),
        ("16:48", 16, 4, 7, 6, 8),
    ];

    public TempoSheet()
    {
        Spacing = CadenceSpace.S24;
        Padding = new Thickness(CadenceSpace.S24);
        Width = SheetWidth;
        Background = CadenceTheme.Current.Brush(CadenceColor.Canvas);

        Children.Add(Heading());
        Children.Add(Section("Day states", TempoPose.Moment.DayState));
        Children.Add(Section("First run", TempoPose.Moment.FirstRun));
        Children.Add(Section("Recap frames", TempoPose.Moment.Recap));
        Children.Add(Section("Other moments", TempoPose.Moment.Other));
        Children.Add(Strip());
    }

    /// <summary>The day's own numbers, as the core would give them: five planned, this many resolved and logged.</summary>
    public static TempoSpec InRhythm(int hour, int done, int items, int usualLow, int usualHigh) =>
        TempoSpec.Compose(
            DayState.InRhythm,
            new TempoDay(items, usualLow, usualHigh, Planned: 5, Resolved: done, SealedAt: null),
            hour);

    private static TextBlock Label(string text)
    {
        var block = CadenceTypeface.Current.Block(CadenceType.Label, text);
        block.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);
        return block;
    }

    private static TextBlock Heading()
    {
        var theme = CadenceTheme.Current.IsDark ? "dark" : "light";
        var block = CadenceTypeface.Current.Block(CadenceType.Section, $"Tempo, {theme}");
        block.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink);
        return block;
    }

    /// <summary>One moment's poses, eight to a row, each on its own quiet tile with the note it carries.</summary>
    private static FrameworkElement Section(string title, TempoPose.Moment moment)
    {
        var stack = new StackPanel { Spacing = CadenceSpace.S8 };
        stack.Children.Add(Label(title));

        var grid = new Grid { ColumnSpacing = CadenceSpace.S8, RowSpacing = CadenceSpace.S8 };
        for (var column = 0; column < Columns; column++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        var poses = new List<TempoPose>();
        foreach (var pose in TempoPose.All)
        {
            if (pose.Where == moment) poses.Add(pose);
        }

        for (var index = 0; index < poses.Count; index++)
        {
            var row = index / Columns;
            while (grid.RowDefinitions.Count <= row)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }
            var cell = Cell(poses[index]);
            Grid.SetColumn(cell, index % Columns);
            Grid.SetRow(cell, row);
            grid.Children.Add(cell);
        }

        stack.Children.Add(grid);
        return stack;
    }

    private static FrameworkElement Cell(TempoPose pose)
    {
        var stack = new StackPanel { Spacing = CadenceSpace.S4 };
        stack.Children.Add(new TempoView(TempoSpec.ForPose(pose.Name), CadenceTempoTokens.Size.Sheet)
        {
            HorizontalAlignment = HorizontalAlignment.Center,
        });

        var note = CadenceTypeface.Current.Block(CadenceType.Comparison, pose.Note);
        note.TextAlignment = TextAlignment.Center;
        note.TextWrapping = TextWrapping.Wrap;
        note.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink2);
        stack.Children.Add(note);

        return new Border
        {
            Background = CadenceTheme.Current.Brush(CadenceColor.Track),
            CornerRadius = new CornerRadius(CadenceRadius.Control),
            Padding = new Thickness(CadenceSpace.S4, CadenceSpace.S12, CadenceSpace.S4, CadenceSpace.S8),
            Child = stack,
        };
    }

    /// <summary>One state at three hours: the same pose, the water rising and the beat slowing through the day.</summary>
    private static FrameworkElement Strip()
    {
        var stack = new StackPanel { Spacing = CadenceSpace.S8 };
        stack.Children.Add(Label("The same state on one day: in rhythm"));

        var row = new Grid { ColumnSpacing = CadenceSpace.S12 };
        for (var column = 0; column < Day.Count; column++)
        {
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        for (var index = 0; index < Day.Count; index++)
        {
            var (clock, hour, done, items, usualLow, usualHigh) = Day[index];
            var spec = InRhythm(hour, done, items, usualLow, usualHigh);

            var stage = new Grid { Height = StageHeight };
            stage.Children.Add(new TempoView(spec, Stage) { HorizontalAlignment = HorizontalAlignment.Center });

            var caption = CadenceTypeface.Current.Block(
                CadenceType.Comparison,
                $"{clock}, {done} of 5 done, {items} {(items == 1 ? "item" : "items")}, {spec.Period} ms beat");
            caption.FontWeight = CadenceTypeface.Current.WeightFor(700);
            caption.Foreground = CadenceTheme.Current.Brush(ColorWorld.Coral.Ink);
            caption.HorizontalAlignment = HorizontalAlignment.Left;
            caption.VerticalAlignment = VerticalAlignment.Bottom;
            caption.Margin = new Thickness(CadenceSpace.S16, 0, 0, CadenceSpace.S12);
            stage.Children.Add(caption);

            var ground = new Border
            {
                Background = CadenceTheme.Current.Brush(ColorWorld.Coral.Bg),
                CornerRadius = new CornerRadius(CadenceRadius.Tile),
                Child = stage,
            };
            Grid.SetColumn(ground, index);
            row.Children.Add(ground);
        }

        stack.Children.Add(row);
        return stack;
    }
}
