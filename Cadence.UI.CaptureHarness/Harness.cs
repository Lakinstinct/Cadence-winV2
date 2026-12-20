using System.Runtime.InteropServices.WindowsRuntime;
using Cadence.Capture;
using Cadence.Contracts;
using TaskStatus = Cadence.Contracts.TaskStatus;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Mark;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Cadence.UI.Screens;
using Cadence.UI.Screens.Inbox;
using Cadence.UI.Screens.Insights;
using Cadence.UI.Screens.Log;
using Cadence.UI.Screens.Settings;
using Cadence.UI.Screens.Today;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics;

namespace Cadence.UI.CaptureHarness;

/// <summary>Draws every sheet, writes it to PNG, and refuses to call a blank or empty render a success.</summary>
internal static class Harness
{
    public static async Task<int> RunAsync(string output)
    {
        Directory.CreateDirectory(output);
        var window = new Window { Title = "Cadence captures" };
        var host = new Grid();
        window.Content = host;
        window.Activate();

        var verdict = new List<string>();
        var failures = 0;
        foreach (var sheet in Sheets.All())
        {
            // One bad sheet must not cost the others: each is caught, recorded and counted.
            try
            {
                host.Children.Clear();
                host.Background = new SolidColorBrush(CadenceTheme.ToColour(sheet.Background));
                host.Children.Add(sheet.Root);

                // Size the window to the sheet before rendering, so nothing is cut off at the window's edge, and give the
                // root an explicit size so the layout does not depend on the window's own default.
                host.Width = double.NaN;
                host.Height = double.NaN;
                host.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
                var desired = host.DesiredSize;
                var raster = host.XamlRoot?.RasterizationScale ?? 1.0;
                window.AppWindow.Resize(new SizeInt32(
                    Math.Max(1, (int)Math.Ceiling(desired.Width * raster)),
                    Math.Max(1, (int)Math.Ceiling(desired.Height * raster))));
                host.Width = desired.Width;
                host.Height = desired.Height;
                await Settle(host);

                var path = Path.Combine(output, sheet.Name + ".png");
                var (width, height, pixels) = await Capture(host, path, sheet.Scale);
                var check = PixelCheck.Check(width, height, pixels);
                var line = $"{sheet.Name}: {width}x{height} at {sheet.Scale}x, {check.DistinctColours} colours, " +
                           $"{check.InkFraction:P1} drawn, {(check.Passed ? "drawn" : "FAILED")}" +
                           (check.Reason is null ? "" : $" - {check.Reason}");
                verdict.Add(line);
                Console.WriteLine(line);
                if (!check.Passed) failures++;
            }
            catch (Exception error)
            {
                var line = $"{sheet.Name}: FAILED - {error.GetType().Name}: {error.Message}";
                verdict.Add(line);
                Console.Error.WriteLine(line);
                failures++;
            }
        }

        var summary = Path.Combine(output, "verdict.txt");
        await File.WriteAllLinesAsync(summary, verdict.Prepend(
            failures == 0 ? $"all {verdict.Count} sheets drawn" : $"{failures} of {verdict.Count} sheets failed"));
        return failures == 0 ? 0 : 1;
    }

    private static async Task Settle(FrameworkElement element)
    {
        if (!element.IsLoaded)
        {
            var loaded = new TaskCompletionSource();
            void OnLoaded(object sender, RoutedEventArgs e)
            {
                element.Loaded -= OnLoaded;
                loaded.TrySetResult();
            }
            element.Loaded += OnLoaded;
            await loaded.Task;
        }
        // A frame or three, so text has been measured and the composition has caught up before the pixels are read.
        for (var i = 0; i < 3; i++) await Task.Delay(120);
    }

    private static async Task<(int Width, int Height, byte[] Pixels)> Capture(FrameworkElement element, string path, int scale)
    {
        var width = Math.Max(1, (int)Math.Ceiling(element.ActualWidth));
        var height = Math.Max(1, (int)Math.Ceiling(element.ActualHeight));
        var target = new RenderTargetBitmap();
        await target.RenderAsync(element, width * scale, height * scale);
        var pixels = (await target.GetPixelsAsync()).ToArray();
        using (var file = File.Create(path))
        {
            PngWriter.WriteBgra(file, target.PixelWidth, target.PixelHeight, pixels);
        }
        return (target.PixelWidth, target.PixelHeight, pixels);
    }
}

/// <summary>One picture to draw: its name, what to draw, the ground it is drawn on, and how many pixels per point.</summary>
internal sealed record Sheet(string Name, FrameworkElement Root, Rgba Background, int Scale);

internal static class Sheets
{
    /// <summary>The menu bar's own grounds, taken from the reviewed previews rather than invented.</summary>
    private static readonly Rgba LightBarGround = Rgba.FromHex("#E4E4EA");
    private static readonly Rgba DarkBarGround = Rgba.FromHex("#27272D");

    public static IEnumerable<Sheet> All()
    {
        yield return new Sheet("marks-light", Marks(MarkDrawing.LightBar), LightBarGround, 4);
        yield return new Sheet("marks-dark", Marks(MarkDrawing.DarkBar), DarkBarGround, 4);
        yield return new Sheet("marks-contrast-light", Marks(new MarkDrawing.BarStyle(Bar.LightMore, MarkDrawing.LightBar.Ink)), LightBarGround, 4);
        yield return new Sheet("marks-contrast-dark", Marks(new MarkDrawing.BarStyle(Bar.DarkMore, MarkDrawing.DarkBar.Ink)), DarkBarGround, 4);
        yield return new Sheet("glyphs-24", Glyphs(24, MarkDrawing.LightBar.Ink), LightBarGround, 3);
        yield return new Sheet("glyphs-16", Glyphs(16, MarkDrawing.LightBar.Ink), LightBarGround, 3);
        yield return new Sheet("type-specimen", TypeSpecimen(), Rgba.FromHex("#F7F6FA"), 2);
        yield return new Sheet("components-light", Components(), CadenceColor.Canvas.Value(false), 2);
        yield return new Sheet("components-dark", Components(), CadenceColor.Canvas.Value(true), 2);
        // Today, populated, from a specimen day: the screen the app opens on. A blank render fails the harness, so this is
        // evidence that the screen draws rather than a claim that it does.
        yield return new Sheet("today-populated", Today(), CadenceColor.Canvas.Value(false), 2);
        // The frame with Today in it: the toolbar and the section host, which is what the app opens on.
        yield return new Sheet("window-frame", Frame(), CadenceColor.Canvas.Value(false), 2);
        // The other layouts Today draws, each from the state that decides it.
        yield return new Sheet("today-unplanned", TodayFor(Specimen(DayState.NothingLogged, [], 0)), CadenceColor.Canvas.Value(false), 2);
        yield return new Sheet("today-day-off", TodayFor(Specimen(DayState.Weekend, [], 3)), CadenceColor.Canvas.Value(false), 2);
        yield return new Sheet("today-store-problem", TodayFor(Specimen(DayState.StoreProblem, [], 0)), CadenceColor.Canvas.Value(false), 2);
        yield return new Sheet("log-entries", Log(), CadenceColor.Canvas.Value(false), 2);
        yield return new Sheet("inbox-proposals", Inbox(), CadenceColor.Canvas.Value(false), 2);
        yield return new Sheet("settings-general", Settings(), CadenceColor.Canvas.Value(false), 2);
        yield return new Sheet("insights-chapters", Insights(), CadenceColor.Canvas.Value(false), 2);
    }

    /// <summary>The Log with a few entries, one per family so every colour is on the sheet.</summary>
    private static FrameworkElement Log()
    {
        var day = new DateOnly(2026, 10, 30);
        var view = new LogView { Width = 720 };
        view.Show(
        [
            Entry("01JA0000000000000000000011", day, EntryKind.PrMerged, Family.Delivery, "Merged the retry budget for the capture path", new DateTimeOffset(2026, 10, 30, 14, 2, 0, TimeSpan.FromHours(5.5))),
            Entry("01JA0000000000000000000012", day, EntryKind.ReviewGiven, Family.Review, "Reviewed the ADR for the pipe", new DateTimeOffset(2026, 10, 30, 11, 40, 0, TimeSpan.FromHours(5.5))),
            Entry("01JA0000000000000000000013", day.AddDays(-1), EntryKind.IncidentHandled, Family.Ownership, "On call: paged twice, both resolved", null),
            Entry("01JA0000000000000000000014", day.AddDays(-1), EntryKind.GenaiSession, Family.Ai, "Claude Code session on the migration", new DateTimeOffset(2026, 10, 29, 16, 15, 0, TimeSpan.FromHours(5.5))),
        ]);
        return view;
    }

    private static EntryDto Entry(string id, DateOnly day, EntryKind kind, Family family, string title, DateTimeOffset? at) =>
        new(id, day, kind, family, title, at, null, 1, null, Array.Empty<LinkDto>(), Array.Empty<string>(),
            Origin.SelfReported, null, null, EntryStatus.Accepted, false, false, ExportPolicy.TitlesAndKeys);

    /// <summary>The Inbox with two proposals: what a collector saw, and why it thought it counted.</summary>
    private static FrameworkElement Inbox()
    {
        var day = new DateOnly(2026, 10, 30);
        var view = new InboxView { Width = 720 };
        view.Show(
        [
            new InboxItemDto("01JA0000000000000000000021", Family.Delivery, "Merged the retry budget for the capture path",
                day, new DateTimeOffset(2026, 10, 30, 14, 2, 0, TimeSpan.FromHours(5.5)),
                "A pull request of yours was merged in acme/ledger.", Origin.Collected),
            new InboxItemDto("01JA0000000000000000000022", Family.Review, "Reviewed the ADR for the pipe",
                day, new DateTimeOffset(2026, 10, 30, 11, 40, 0, TimeSpan.FromHours(5.5)),
                "You approved a review on someone else's change.", Origin.Collected),
        ]);
        return view;
    }

    /// <summary>Settings' General pane, with the rows a real config answers.</summary>
    private static FrameworkElement Settings()
    {
        string[] panes = ["General", "Reminders", "Capture", "Sources", "Tickets", "Privacy", "Data", "About"];
        var rows = new Dictionary<string, IReadOnlyList<(string Label, string Value)>>(StringComparer.Ordinal)
        {
            ["General"] =
            [
                ("Day starts at", "04:00"),
                ("Wrap-up reminders", "17:30, 18:00"),
                ("Notification titles", "Hidden"),
                ("Sounds", "Subtle"),
            ],
        };
        return new SettingsView(panes, rows) { Width = 820, Height = 520 };
    }

    /// <summary>Insights with three of its nine chapters: the figure, the claim and the table behind it.</summary>
    private static FrameworkElement Insights()
    {
        var day = new DateOnly(2026, 10, 30);
        var range = new RangeDto(RangeKind.Cycle, day.AddDays(-90), day, "1 Aug to 30 Oct");
        var view = new InsightsView { Width = 720 };
        view.Show(new InsightsDto(range,
        [
            Chapter(InsightsChapter.Plan, "Plan", "84", "%", "Most of what you plan gets done.",
                "Usually 78 to 88 percent.", [["Week", "Planned", "Done"], ["42", "5", "4"], ["43", "6", "5"]]),
            Chapter(InsightsChapter.Streak, "Streak", "12", "days", "Twelve sealed workdays in a row.",
                "Your best is 19.", [["Week", "Sealed"], ["42", "5"], ["43", "5"]]),
            Chapter(InsightsChapter.Delivery, "Delivery", "23", "PRs", "Merged work, mostly small.",
                "Usually 18 to 26 a week.", [["Week", "Merged"], ["42", "11"], ["43", "12"]]),
        ], false));
        return view;
    }

    private static InsightsChapterDto Chapter(
        InsightsChapter id, string label, string number, string? unit, string claim, string comparison,
        IReadOnlyList<IReadOnlyList<string>> rows) =>
        new(id, label, number, unit, claim, comparison, ChartKind.PlanWeeks,
            new ChartFiguresDto(claim, Array.Empty<string>(), Array.Empty<ChartSeriesDto>()), rows);

    /// <summary>The window's frame with Today registered, which is the app's own shape.</summary>
    private static FrameworkElement Frame()
    {
        var frame = new WindowFrame { Width = 960, Height = 600 };
        frame.Register("Today", () => Today());
        frame.Open("Today");
        return frame;
    }

    /// <summary>Today with a day in it. The specimen is the Mac's own ACME example, not a production path.</summary>
    private static FrameworkElement Today() => TodayFor(Specimen(DayState.InRhythm, [], 0, withPlan: true));

    private static FrameworkElement TodayFor(DayStateDto day)
    {
        var view = new TodayView { Width = 720 };
        view.Show(day);
        return view;
    }

    /// <summary>One specimen day. <paramref name="withPlan"/> adds the three tasks and the ring the populated sheet shows.</summary>
    private static DayStateDto Specimen(DayState state, IReadOnlyList<EntryDto> entries, int sealedThisWeek, bool withPlan = false)
    {
        var day = new DateOnly(2026, 10, 30);
        IReadOnlyList<PlanTaskDto> tasks = withPlan
            ? new PlanTaskDto[]
              {
                  new("01JA0000000000000000000001", day, 1, "Ship the retry budget for the capture path", Origin.SelfReported, TaskStatus.Done),
                  new("01JA0000000000000000000002", day, 2, "Review the ADR for the pipe", Origin.SelfReported, TaskStatus.Slipped, SlipReason: SlipReason.Blocked),
                  new("01JA0000000000000000000003", day, 3, "Write the migration note", Origin.Agent, TaskStatus.Open),
              }
            : Array.Empty<PlanTaskDto>();
        var ring = withPlan
            ? new DayRingDto(3, 1, 1, 0, new[] { TaskStatus.Done, TaskStatus.Slipped, TaskStatus.Open })
            : new DayRingDto(0, 0, 0, 0, Array.Empty<TaskStatus>());
        WeekSealsDto? week = sealedThisWeek == 0
            ? null
            : new WeekSealsDto(
                Enumerable.Range(1, sealedThisWeek).Select(i => day.AddDays(-i)).ToArray(),
                day.AddDays(-4));
        return new DayStateDto(
            day,
            state == DayState.Weekend ? DayKind.Weekend : DayKind.Workday,
            null,
            null,
            new DateTimeOffset(2026, 10, 30, 9, 12, 0, TimeSpan.FromHours(5.5)),
            null,
            tasks,
            ring,
            new StreakDto(12, day.AddDays(-1)),
            new DayStoryDto(
                state,
                "steady",
                HeadlineFor(state),
                "One of three done, and it is not noon yet.",
                "Log it while it is fresh."),
            new DayContextDto(entries, Array.Empty<PresenceSpanDto>(), null, null, Array.Empty<FindingDto>(), null, null, week, 0));
    }

    /// <summary>The hero's headline for a state, as the core writes it.</summary>
    private static string HeadlineFor(DayState state) => state switch
    {
        DayState.NothingLogged => "Nothing yet today.",
        DayState.Weekend => "A day off.",
        DayState.StoreProblem => "The store cannot be read.",
        _ => "Right in your rhythm.",
    };

    /// <summary>Every day state's mark on one bar, at tray size and at four times it, so a stroke can be judged and counted.</summary>
    private static FrameworkElement Marks(MarkDrawing.BarStyle bar)
    {
        var grid = new Grid { Padding = new Thickness(16) };
        var states = Enum.GetValues<DayState>();
        var columns = 6;
        for (var i = 0; i < columns; i++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        for (var r = 0; r <= states.Length / columns; r++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (var i = 0; i < states.Length; i++)
        {
            var form = MarkForm.ForState(states[i], 0.6, allResolved: false, discreet: false);
            var drawing = MarkDrawing.Of(form, bar);
            var cell = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(8) };
            var large = new MarkView { PixelSize = CadenceMarkTokens.Side * 4 };
            large.Show(drawing);
            var small = new MarkView();
            small.Show(drawing);
            cell.Children.Add(large);
            cell.Children.Add(small);
            Grid.SetColumn(cell, i % columns);
            Grid.SetRow(cell, i / columns);
            grid.Children.Add(cell);
        }
        return grid;
    }

    private static FrameworkElement Glyphs(double size, Rgba ink)
    {
        var grid = new Grid { Padding = new Thickness(16) };
        const int columns = 9;
        for (var i = 0; i < columns; i++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        for (var r = 0; r <= Cadence.DesignSystem.Icons.IconSet.All.Count / columns; r++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (var i = 0; i < Cadence.DesignSystem.Icons.IconSet.All.Count; i++)
        {
            var view = new GlyphView { Glyph = Cadence.DesignSystem.Icons.IconSet.All[i], Size = size, Ink = ink, Margin = new Thickness(10) };
            Grid.SetColumn(view, i % columns);
            Grid.SetRow(view, i / columns);
            grid.Children.Add(view);
        }
        return grid;
    }

    /// <summary>The component set on one sheet: a card with a header, rows in each kind, chips, the plan bar and the buttons.</summary>
    private static FrameworkElement Components()
    {
        var card = new CadenceCard { Title = "Your plan", Width = 320 };
        card.HeaderTrailing = new CadenceChip { Text = "Table" };
        card.AddRow(new CadenceRow { Label = "Ship retry budget for capture path", Trailing = new CadenceChip { Text = "ACME-482913" }, Done = true });
        card.AddRow(new CadenceRow { Label = "Review settlement batching RFC", Trailing = new CadenceChip { Text = "SELF-114" }, Done = true });
        card.AddRow(new CadenceRow { Label = "Draft webhook replay prototype", Trailing = new CadenceChip { Text = "Reprioritised" } });
        card.AddRow(new CadenceRow { Label = "Update the on-call runbook" });
        card.AddRow(new CadenceRow { Label = "Prepare design review notes" });

        var bar = new CadenceProgressBar { DoneShare = 0.4, PlannedShare = 0.3, Margin = new Thickness(0, 12, 0, 12) };

        var settings = new CadenceCard { Title = "Settings rows", Width = 320 };
        settings.AddRow(new CadenceRow { Kind = RowKind.Settings, Label = "Show Tempo", Detail = "A figure that follows the day", Trailing = new CadenceChip { Text = "On" } });
        settings.AddRow(new CadenceRow { Kind = RowKind.Found, Label = "Merged: ledger test clock fix", Detail = "collected" });

        var tiles = new CadenceCard { Title = "Tiles", Width = 320 };
        var tileRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
        tileRow.Children.Add(new CadenceTile { Label = "You have merged", Figure = "≥2", Unit = "PRs", Sentence = "Merged pull requests today" });
        tileRow.Children.Add(new CadenceTile { Label = "Day length", Figure = "7", Unit = "h 07 m", Sentence = "First activity to now" });
        tiles.AddRow(tileRow);

        var toggleRow = new CadenceRow { Kind = RowKind.Settings, Label = "Show Tempo", Detail = "A figure that follows the day" };
        toggleRow.Trailing = CadenceToggle.Create();

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(new CadenceButton { Kind = ButtonKind.Primary, Label = "Wrap up" });
        buttons.Children.Add(new CadenceButton { Kind = ButtonKind.Secondary, Label = "Plan your day" });
        buttons.Children.Add(new CadenceButton { Kind = ButtonKind.Quiet, Label = "Undo" });

        var column = new StackPanel { Padding = new Thickness(16), Spacing = 12, Width = 360 };
        column.Children.Add(card);
        column.Children.Add(bar);
        column.Children.Add(settings);
        column.Children.Add(tiles);
        column.Children.Add(toggleRow);
        column.Children.Add(buttons);
        return column;
    }

    private static FrameworkElement TypeSpecimen()
    {
        var typeface = new CadenceTypeface();
        var stack = new StackPanel { Padding = new Thickness(24), Spacing = 10, Width = 900 };
        foreach (var token in CadenceType.All)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
            line.Children.Add(new TextBlock
            {
                Text = token.ToString(),
                Width = 260,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                Foreground = new SolidColorBrush(CadenceTheme.ToColour(MarkDrawing.LightBar.Ink.WithAlpha(0.6))),
                VerticalAlignment = VerticalAlignment.Center,
            });
            var sample = typeface.Block(token, token.Sample.Length == 0 ? "Type it" : token.Sample);
            sample.Foreground = new SolidColorBrush(CadenceTheme.ToColour(MarkDrawing.LightBar.Ink));
            line.Children.Add(sample);
            stack.Children.Add(line);
        }
        return stack;
    }
}
