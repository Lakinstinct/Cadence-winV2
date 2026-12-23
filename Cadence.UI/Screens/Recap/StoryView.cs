using Cadence.Contracts;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Recap;
using Cadence.DesignSystem.Tempo;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Cadence.UI.Tempo;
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
/// the caption, Tempo, the headline and the paragraph, and the frame's tiles with the legend that prints every count.
/// Back and Next page, and the last frame's button says Done.
/// <para>
/// The frame is laid out the way the Mac lays it out: above 720 points the words take 1.25 shares of the inner width and the
/// tiles take the rest, aligned right; below it the tiles go under the words. Both cases come from
/// <see cref="StoryLayout"/>, which holds the Mac's own arithmetic, so the two sides cannot drift apart in a view.
/// </para>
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
    private readonly StackPanel _progress = new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = CadenceSpace.S4,
        // The Mac's progress has 16 points under it before the caption, which is the frame's own spacing (StoryView.swift).
        Margin = new Thickness(0, 0, 0, CadenceSpace.S16),
    };
    private readonly TextBlock _caption;
    private readonly TextBlock _headline;
    private readonly TextBlock _paragraph;

    // The frame's two halves: the words on the left and the figures on the right, which is the Mac's HStack of a text stack
    // and a tile grid. They are held apart from the body so a width change moves them rather than rebuilding them, because
    // rebuilding the tile grid would restart the landing on every resize.
    private readonly Grid _body = new() { ColumnSpacing = CadenceSpace.S32, RowSpacing = CadenceSpace.S16 };
    private readonly StackPanel _words = new() { Spacing = 0 };
    private readonly StackPanel _figures = new() { Spacing = CadenceSpace.S12 };
    private readonly StackPanel _legend = new() { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S12 };
    private readonly Grid _tiles = new() { RowSpacing = CadenceSpace.S8, ColumnSpacing = CadenceSpace.S8 };
    private readonly CadenceButton _back;
    private readonly CadenceButton _next;
    private int _index;

    // The frame whose tiles are on screen, the ink they are drawn in, and the side they were last laid out at, so a size change
    // lays them out again at the new width and a second pass at the same width leaves the landing alone.
    private RecapFrameDto? _tileFrame;
    private SolidColorBrush? _tileInk;
    private double _tileSide = -1;
    private double _tileWidth = -1;
    private double _layoutWidth = -1;
    private bool _stacked;

    /// <summary>Raised when the pager closes: by its close button, by Done on the last frame.</summary>
    public event Action? Closed;

    /// <summary>
    /// Whether the tiles land with their animation. A person sees them fade in over 360 ms; a capture taken in the first frame
    /// of that animation sees them at opacity zero, which is why five frame sheets showed the words and an empty space where the
    /// tiles belong. The harness turns this off so the sheet photographs the settled state, and the default is on because a
    /// person's view is the animated one.
    /// </summary>
    public bool Animates { get; set; } = true;

    /// <summary>
    /// Discreet mode: the Mac hides Tempo on a shared screen (section 6.7), so a frame on one carries no figure. The words and
    /// the tiles are the frame's own and stay.
    /// </summary>
    public bool Discreet { get; set; }

    /// <summary>The tiles this view has drawn for the frame it is showing. The harness checks it against what the frame supplies.</summary>
    public int TilesDrawn { get; private set; }

    /// <summary>
    /// Lays the frame out again at the width it has. A window does this through SizeChanged when the view is given its width;
    /// a capture has no window and no layout pass, so it asks directly rather than depending on an event that may never fire.
    /// </summary>
    public void LayOutTiles()
    {
        var width = CurrentWidth;
        if (width > 0) Layout(width);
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
            var width = CurrentWidth;
            if (width > 0) Layout(width);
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

        _words.Children.Add(_headline);
        _words.Children.Add(_paragraph);
        _figures.Children.Add(_tiles);
        _figures.Children.Add(_legend);

        _body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0) });
        _body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _body.Children.Add(_words);
        _body.Children.Add(_figures);

        _root.Children.Add(_progress);
        _root.Children.Add(top);
        _root.Children.Add(_body);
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
    /// The width the frame lays itself out at. A view is laid out after it is built, so ActualWidth is zero when the frame is
    /// first drawn; the view's own Width answers before layout does, and a size change lays everything out again once the real
    /// width is known.
    /// </summary>
    private double CurrentWidth => ActualWidth > 0 ? ActualWidth : (double.IsNaN(Width) ? 0 : Width);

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
        _paragraph.Text = frame.Paragraph ?? "";
        _paragraph.Visibility = string.IsNullOrEmpty(_paragraph.Text) ? Visibility.Collapsed : Visibility.Visible;

        Progress(ink);
        DrawTempo(frame);
        Legend(frame, ink);
        Layout(CurrentWidth);
        _headline.FontSize = _stacked ? RecapTokens.HeadlineCompact.Size : RecapTokens.Headline.Size;
        Tiles(frame, ink);
        _back.Visibility = _index == 0 ? Visibility.Collapsed : Visibility.Visible;
        _next.Label = _index >= _recap.Frames.Count - 1 ? "Done" : "Next";
    }

    /// <summary>
    /// Where the words and the figures sit, from the Mac's own rule: side by side above 720 points, with the words taking
    /// 1.25 shares of the inner width, and the tiles under the words below it.
    /// </summary>
    private void Layout(double width)
    {
        if (width <= 0) return;
        var stacked = StoryLayout.Stacks(width);
        if (width == _layoutWidth && stacked == _stacked) return;
        _layoutWidth = width;
        _stacked = stacked;

        if (stacked)
        {
            _body.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            _body.ColumnDefinitions[1].Width = new GridLength(0);
            Grid.SetRow(_words, 0);
            Grid.SetColumn(_words, 0);
            Grid.SetColumnSpan(_words, 2);
            Grid.SetRow(_figures, 1);
            Grid.SetColumn(_figures, 0);
            Grid.SetColumnSpan(_figures, 2);
            _words.Margin = new Thickness(0, 0, 0, CadenceSpace.S16);
            _words.VerticalAlignment = VerticalAlignment.Top;
            _figures.HorizontalAlignment = HorizontalAlignment.Left;
            _figures.VerticalAlignment = VerticalAlignment.Top;
            _tiles.HorizontalAlignment = HorizontalAlignment.Left;
        }
        else
        {
            _body.ColumnDefinitions[0].Width = new GridLength(StoryLayout.WordsWidth(width));
            _body.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);
            Grid.SetRow(_words, 0);
            Grid.SetColumn(_words, 0);
            Grid.SetColumnSpan(_words, 1);
            Grid.SetRow(_figures, 0);
            Grid.SetColumn(_figures, 1);
            Grid.SetColumnSpan(_figures, 1);
            _words.Margin = new Thickness(0);
            _words.VerticalAlignment = VerticalAlignment.Center;
            _figures.HorizontalAlignment = HorizontalAlignment.Right;
            _figures.VerticalAlignment = VerticalAlignment.Center;
            _tiles.HorizontalAlignment = HorizontalAlignment.Right;
        }
        _headline.FontSize = stacked ? RecapTokens.HeadlineCompact.Size : RecapTokens.Headline.Size;
    }

    /// <summary>
    /// The frame's Tempo, above the headline as the Mac draws it. Discreet mode hides it, and a frame whose pose name is not
    /// one Tempo knows draws nothing rather than a stand-in figure: a wrong drawing is worse than an absent one.
    /// </summary>
    private void DrawTempo(RecapFrameDto frame)
    {
        // The figure is the frame's own, so it is rebuilt per frame rather than restyled: a pose is a different drawing.
        if (_words.Children.Count > 0 && ReferenceEquals(_words.Children[0], _tempo)) _words.Children.RemoveAt(0);
        _tempo = null;

        if (Discreet || string.IsNullOrEmpty(frame.Pose)) return;
        if (TempoPose.FromWire(frame.Pose) is not { } pose) return;

        // Fully qualified on purpose: Cadence.UI.Components also has a TempoView, a static helper that returns an Image with a
        // ground baked into it. This frame's ground is its own deep colour, which changes per frame, so the figure has to be the
        // transparent one that draws over whatever is behind it, and the one that takes the frame's level.
        _tempo = new Cadence.UI.Tempo.TempoView(TempoSpec.ForPose(pose.Name, frame.Level), RecapTokens.Tempo)
        {
            Margin = new Thickness(0, 0, 0, CadenceSpace.S4),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        _words.Children.Insert(0, _tempo);
    }

    private Cadence.UI.Tempo.TempoView? _tempo;

    /// <summary>
    /// The legend the Mac prints under the tiles: one small tile of the run's own style beside "count label", so the picture
    /// has its table beside it rather than only in the accessibility label.
    /// </summary>
    private void Legend(RecapFrameDto frame, SolidColorBrush ink)
    {
        _legend.Children.Clear();
        var runs = 0;
        foreach (var tile in frame.Tiles ?? [])
        {
            if (tile.Count <= 0) continue;
            var item = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S6 };
            item.Children.Add(Swatch(StyleOf(tile), ink, CadenceIcon.Small));
            var words = Block(CadenceType.Comparison, $"{tile.Count} {tile.Label}");
            words.Foreground = ink;
            item.Children.Add(words);
            _legend.Children.Add(item);
            runs++;
        }
        _legend.Visibility = runs == 0 ? Visibility.Collapsed : Visibility.Visible;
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

    /// <summary>
    /// A tile's style. The wire sends it as a word; a tile that carries only <see cref="RecapTileDto.Outlined"/> is the outlined
    /// one, which is how the second run of a frame travels when the core leaves the style off. Reading only the style word drew
    /// an outlined tile as an empty square with no edge at all, which is a tile that is not there.
    /// </summary>
    private static string StyleOf(RecapTileDto tile) =>
        string.IsNullOrEmpty(tile.Style) ? (tile.Outlined ? "outlined" : "solid") : tile.Style;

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

        // The tiles are drawn into the space the layout gives them: the right-hand column above 720 points, the frame's own
        // inner width below it. Both come from StoryLayout, so the view does not carry a second copy of the Mac's arithmetic.
        var width = CurrentWidth;
        var available = _stacked ? StoryLayout.Inner(width) : StoryLayout.TilesWidth(width);
        var side = StoryLayout.TileSideInGrid(available, columns);

        if (side <= 0)
        {
            // Nothing to draw yet: no width has been offered. The size change will ask again.
            _tileFrame = frame;
            _tileInk = ink;
            _tileSide = -1;
            ClearTiles();
            return;
        }
        // The frame is part of the guard, not only the geometry: two frames at the same width have different tiles, and
        // keeping the old ones would page a frame's counts onto the next frame's page.
        if (ReferenceEquals(_tileFrame, frame) && side == _tileSide && available == _tileWidth) return;
        _tileFrame = frame;
        _tileInk = ink;
        _tileSide = side;
        _tileWidth = available;

        ClearTiles();
        TilesDrawn = 0;
        for (var c = 0; c < columns; c++) _tiles.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var board = new Storyboard();
        var at = 0;
        foreach (var tile in frame.Tiles ?? [])
        {
            var style = StyleOf(tile);
            for (var n = 0; n < Math.Max(0, tile.Count); n++, at++)
            {
                var row = at / columns;
                while (_tiles.RowDefinitions.Count <= row) _tiles.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var square = Swatch(style, ink, side, RecapTokens.TileFrom);
                Landing(board, square, at);
                Grid.SetColumn(square, at % columns);
                Grid.SetRow(square, row);
                _tiles.Children.Add(square);
                TilesDrawn++;
            }
        }
        board.Begin();
    }

    /// <summary>
    /// One tile at a side: solid filled with the ink, outlined by a stroke, or faint with a full-ink hairline so it meets 3:1 on
    /// every deep ground. The same shape the legend's small tiles take, so the two cannot disagree about what a run looks like.
    /// </summary>
    private static Border Swatch(string style, SolidColorBrush ink, double side, double scale = 1) => new()
    {
        Width = side,
        Height = side,
        CornerRadius = new CornerRadius(side * RecapTokens.TileCorner),
        Background = style == "solid" ? ink : null,
        BorderBrush = style is "outlined" or "faint" ? ink : null,
        BorderThickness = style switch
        {
            "outlined" => new Thickness(RecapTokens.TileStroke),
            "faint" => new Thickness(RecapTokens.FaintStroke),
            _ => new Thickness(0),
        },
        Opacity = style == "faint" ? RecapTokens.FaintOpacity : 1,
        RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5),
        RenderTransform = new ScaleTransform { ScaleX = scale, ScaleY = scale },
        VerticalAlignment = VerticalAlignment.Center,
    };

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
