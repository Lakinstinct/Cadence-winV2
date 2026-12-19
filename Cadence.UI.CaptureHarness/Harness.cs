using System.Runtime.InteropServices.WindowsRuntime;
using Cadence.Capture;
using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Mark;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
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
    }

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
