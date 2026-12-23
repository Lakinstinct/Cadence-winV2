using Cadence.Contracts;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Recap;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.ApplicationModel.DataTransfer;
using Windows.UI.ViewManagement;
using Windows.UI;

namespace Cadence.UI.Screens.Recap;

/// <summary>
/// The recap story pager (the Mac's <c>Recap/StoryView.swift</c>): full bleed on the frame's deep colour, a progress bar,
/// the caption, the headline and the paragraph, and the frame's tiles. Back and Next page, and the last frame's button
/// says Done.
/// <para>
/// The tiles land one after another, 24 ms apart and growing from 0.86, as the Mac's do - unless the system has animations
/// turned off, which is the Windows form of Reduce Motion: then they are all there at once, which is what the Mac draws in
/// that case too.
/// </para>
/// </summary>
public sealed class StoryView : UserControl
{
    private readonly RecapDto _recap;
    private readonly StackPanel _root = new() { Spacing = 0 };
    private readonly StackPanel _progress = new() { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S4 };
    private readonly TextBlock _caption;
    private readonly TextBlock _headline;
    private readonly TextBlock _paragraph;
    private readonly Grid _tiles = new() { RowSpacing = CadenceSpace.S8, ColumnSpacing = CadenceSpace.S8 };
    private readonly CadenceButton _back;
    private readonly CadenceButton _next;
    private int _index;

    // The frame whose tiles are on screen, the ink they are drawn in, and the side they were last laid out at, so a size change
    // lays them out again at the new width and a second pass at the same width leaves the landing alone.
    private RecapFrameDto? _tileFrame;
    private SolidColorBrush? _tileInk;
    private double _tileSide = -1;

    /// <summary>Raised when the pager closes: by its close button, by Done on the last frame.</summary>
    public event Action? Closed;

    /// <summary>
    /// Whether the tiles land with their animation. A person sees them fade in over 360 ms; a capture taken in the first frame
    /// of that animation sees them at opacity zero, which is why five frame sheets showed the words and an empty space where the
    /// tiles belong. The harness turns this off so the sheet photographs the settled state, and the default is on because a
    /// person's view is the animated one.
    /// </summary>
    public bool Animates { get; set; } = true;

    /// <summary>The tiles this view has drawn for the frame it is showing. The harness checks it against what the frame supplies.</summary>
    public int TilesDrawn { get; private set; }

    /// <summary>
    /// Lays the tiles out again for the frame on screen. A window does this through SizeChanged when the view is given its width;
    /// a capture has no window and no layout pass, so it asks directly rather than depending on an event that may never fire.
    /// </summary>
    public void LayOutTiles()
    {
        if (_tileFrame is { } framed && _tileInk is { } tileInk) Tiles(framed, tileInk);
    }

    public StoryView(RecapDto recap, int startAt = 0)
    {
        _recap = recap;
        _index = Math.Clamp(startAt, 0, Math.Max(0, recap.Frames.Count - 1));

        _caption = Block(RecapTokens.Caption, "");
        _headline = Block(RecapTokens.Headline, "");
        _headline.TextWrapping = TextWrapping.Wrap;
        _headline.Margin = new Thickness(0, CadenceSpace.S8, 0, CadenceSpace.S12);
        _paragraph = Block(RecapTokens.Paragraph, "");
        _paragraph.TextWrapping = TextWrapping.Wrap;

        var top = new Grid { ColumnSpacing = CadenceSpace.S12 };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.Children.Add(_caption);

        var close = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Close", Height = CadenceSize.ControlSecondary };
        close.Click += (_, _) => Closed?.Invoke();
        Grid.SetColumn(close, 1);
        top.Children.Add(close);

        // The arrows page too, which is the Mac's own binding for a recap (docs/SPEC.md 4.8: "previous or next day, or page a
        // recap"). A field that is being typed in keeps its own arrows, because they move a caret before they page.
        KeyDown += (_, args) =>
        {
            if (XamlRoot is { } root && Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(root) is TextBox) return;
            switch (args.Key)
            {
                case Windows.System.VirtualKey.Left:
                    Go(-1);
                    args.Handled = true;
                    break;
                case Windows.System.VirtualKey.Right:
                    Go(1);
                    args.Handled = true;
                    break;
            }
        };

        // Tiles are sized from the view's width, which is only known after layout: ask again when it arrives.
        SizeChanged += (_, _) =>
        {
            if (_tileFrame is { } framed && _tileInk is { } tileInk) Tiles(framed, tileInk);
        };

        _back = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Back", Height = CadenceSize.ControlSecondary };
        _back.Click += (_, _) => Go(-1);
        var copy = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Copy as text", Height = CadenceSize.ControlSecondary };
        copy.Click += (_, _) => Copy();
        _next = new CadenceButton { Kind = ButtonKind.Primary, Label = "Next", Height = CadenceSize.ControlSecondary };
        _next.Click += (_, _) => Go(1);

        var foot = new Grid { ColumnSpacing = CadenceSpace.S12, Margin = new Thickness(0, CadenceSpace.S16, 0, 0) };
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(copy, 0);
        Grid.SetColumn(_back, 2);
        Grid.SetColumn(_next, 3);
        foot.Children.Add(copy);
        foot.Children.Add(_back);
        foot.Children.Add(_next);

        _root.Children.Add(_progress);
        _root.Children.Add(top);
        _root.Children.Add(_headline);
        _root.Children.Add(_paragraph);
        _root.Children.Add(_tiles);
        _root.Children.Add(foot);

        Content = new Border
        {
            Padding = new Thickness(CadenceSpace.S32, CadenceSpace.S16, CadenceSpace.S32, CadenceSpace.S16),
            CornerRadius = new CornerRadius(CadenceRadius.Card),
            Child = _root,
        };

        Draw();
    }

    /// <summary>Which frame is showing, from zero.</summary>
    public int Index => _index;

    /// <summary>
    /// Copy as text: the core's own plain text and Markdown on the clipboard together, so each app takes the one it reads.
    /// Both come from the core rather than being rebuilt from the frames here, which is where a second vocabulary of the
    /// recap's words would creep in.
    /// </summary>
    private void Copy()
    {
        var package = new DataPackage { RequestedOperation = DataPackageOperation.Copy };
        package.SetText(_recap.PlainText ?? "");
        if (!string.IsNullOrEmpty(_recap.Markdown)) package.SetData("text/markdown", _recap.Markdown);
        Clipboard.SetContent(package);
    }

    private void Go(int step)
    {
        var wanted = _index + step;
        if (wanted < 0) return;
        if (wanted >= _recap.Frames.Count)
        {
            Closed?.Invoke();
            return;
        }
        _index = wanted;
        Draw();
    }

    private void Draw()
    {
        if (_recap.Frames.Count == 0) return;
        var frame = _recap.Frames[_index];
        var ink = Brush(frame.Deep?.Ink ?? "#FFFFFF");

        if (Content is Border border) border.Background = Brush(frame.Deep?.Background ?? "#1B1500");
        _caption.Foreground = ink;
        _headline.Foreground = ink;
        _paragraph.Foreground = ink;

        _caption.Text = frame.Caption;
        _headline.Text = frame.Headline ?? frame.Text;
        _headline.FontSize = StoryLayout.Stacks(ActualWidth) ? RecapTokens.HeadlineCompact.Size : RecapTokens.Headline.Size;
        _paragraph.Text = frame.Paragraph ?? "";
        _paragraph.Visibility = string.IsNullOrEmpty(_paragraph.Text) ? Visibility.Collapsed : Visibility.Visible;

        Progress(ink);
        Tiles(frame, ink);
        _back.Visibility = _index == 0 ? Visibility.Collapsed : Visibility.Visible;
        _next.Label = _index >= _recap.Frames.Count - 1 ? "Done" : "Next";
    }

    /// <summary>One capsule per frame: the ones already seen at full strength, the rest faint.</summary>
    private void Progress(SolidColorBrush ink)
    {
        _progress.Children.Clear();
        for (var i = 0; i < _recap.Frames.Count; i++)
        {
            _progress.Children.Add(new Border
            {
                Width = 24,
                Height = RecapTokens.BarHeight,
                CornerRadius = new CornerRadius(RecapTokens.BarHeight / 2),
                Background = ink,
                Opacity = i <= _index ? 1 : RecapTokens.BarRest,
            });
        }
    }

    /// <summary>The frame's tiles: the style decides fill, outline or faint, and the count decides how many.</summary>
    private void Tiles(RecapFrameDto frame, SolidColorBrush ink)
    {
        var total = 0;
        foreach (var tile in frame.Tiles ?? []) total += Math.Max(0, tile.Count);
        if (!StoryLayout.DrawsTiles(total))
        {
            _tileFrame = null;
            _tileInk = null;
            _tileSide = -1;
            ClearTiles();
            TilesDrawn = 0;
            return;
        }

        var columns = StoryLayout.Columns(Math.Max(1, (int)Math.Ceiling(Math.Sqrt(total))));

        // A view is laid out after it is built, so ActualWidth is zero when the frame is first drawn: the tiles were sized from
        // nothing, came out a fraction of a point wide, and every frame sheet showed the words with an empty space where the
        // tiles belong. The view's own Width answers before layout does, and a size change lays them out again once the real
        // width is known. The side is remembered so a second pass at the same size does not restart the landing.
        var frameWidth = ActualWidth > 0 ? ActualWidth : (double.IsNaN(Width) ? 0 : Width);
        // The grid width, the column cap and the 56-point tile cap are the layout's own rule, so the view asks for the side
        // rather than clamping it here: a clamp in a Windows-only view is one no test on the design side can hold.
        var side = StoryLayout.TileSideInGrid(frameWidth - (3 * CadenceSpace.S32), columns);

        _tileFrame = frame;
        _tileInk = ink;
        if (side <= 0)
        {
            // Nothing to draw yet: no width has been offered. The size change will ask again.
            _tileSide = -1;
            ClearTiles();
            return;
        }
        if (side == _tileSide) return;
        _tileSide = side;

        ClearTiles();
        TilesDrawn = 0;
        for (var c = 0; c < columns; c++) _tiles.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var board = new Storyboard();
        var at = 0;
        foreach (var tile in frame.Tiles ?? [])
        {
            for (var n = 0; n < Math.Max(0, tile.Count); n++, at++)
            {
                var row = at / columns;
                while (_tiles.RowDefinitions.Count <= row) _tiles.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var square = new Border
                {
                    Width = side,
                    Height = side,
                    CornerRadius = new CornerRadius(side * RecapTokens.TileCorner),
                    Background = tile.Style == "solid" ? ink : null,
                    BorderBrush = tile.Style is "outlined" or "faint" ? ink : null,
                    BorderThickness = tile.Style switch
                    {
                        "outlined" => new Thickness(RecapTokens.TileStroke),
                        "faint" => new Thickness(RecapTokens.FaintStroke),
                        _ => new Thickness(0),
                    },
                    Opacity = tile.Style == "faint" ? RecapTokens.FaintOpacity : 1,
                    RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5),
                    RenderTransform = new ScaleTransform { ScaleX = RecapTokens.TileFrom, ScaleY = RecapTokens.TileFrom },
                };
                Landing(board, square, at);
                Grid.SetColumn(square, at % columns);
                Grid.SetRow(square, row);
                _tiles.Children.Add(square);
                TilesDrawn++;
            }
        }
        board.Begin();
    }

    private void ClearTiles()
    {
        _tiles.Children.Clear();
        _tiles.RowDefinitions.Clear();
        _tiles.ColumnDefinitions.Clear();
    }

    /// <summary>
    /// One tile's landing: it fades in and grows from 0.86, starting 24 ms after the one before it. With animations turned
    /// off - the Windows form of Reduce Motion - nothing is scheduled and the tiles are simply there, which is what the Mac
    /// draws in that case.
    /// </summary>
    private void Landing(Storyboard board, Border tile, int index)
    {
        if (!Animations) return;
        var delay = StoryLayout.TileDelay(index);
        var fade = new DoubleAnimation
        {
            From = 0,
            To = tile.Opacity,
            Duration = new Duration(TimeSpan.FromMilliseconds(360)),
            BeginTime = delay,
        };
        Storyboard.SetTarget(fade, tile);
        Storyboard.SetTargetProperty(fade, "Opacity");
        board.Children.Add(fade);

        foreach (var axis in new[] { "ScaleX", "ScaleY" })
        {
            var grow = new DoubleAnimation
            {
                From = RecapTokens.TileFrom,
                To = 1,
                Duration = new Duration(TimeSpan.FromMilliseconds(360)),
                BeginTime = delay,
            };
            Storyboard.SetTarget(grow, tile);
            Storyboard.SetTargetProperty(grow, $"(UIElement.RenderTransform).(ScaleTransform.{axis})");
            board.Children.Add(grow);
        }
    }

    /// <summary>Whether the system has animations turned on. Reduce Motion turns them off, and the Mac honours it too.</summary>
    private bool Animations
    {
        get
        {
            if (!Animates) return false;
            try
            {
                return new UISettings().AnimationsEnabled;
            }
            catch
            {
                return false;
            }
        }
    }

    private static TextBlock Block(TypeToken token, string text) => CadenceTypeface.Current.Block(token, text);

    /// <summary>A brush from the hex the core sends: the deep worlds belong to the frame, not to a theme token.</summary>
    private static SolidColorBrush Brush(string hex)
    {
        var value = hex.TrimStart('#');
        var (r, g, b) = value.Length >= 6
            ? (Convert.ToByte(value[..2], 16), Convert.ToByte(value.Substring(2, 2), 16), Convert.ToByte(value.Substring(4, 2), 16))
            : ((byte)0, (byte)0, (byte)0);
        return new SolidColorBrush(Color.FromArgb(255, r, g, b));
    }
}
