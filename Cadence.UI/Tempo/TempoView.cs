using System.Runtime.InteropServices.WindowsRuntime;
using Cadence.Capture;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Tempo;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Cadence.UI.Tempo;

/// <summary>
/// Tempo at the width it is given (the Mac's <c>Tempo/TempoView.swift</c>). It is 1.24 times as tall as it is wide, and it
/// draws past its own box - a wrench, a plug, a body lying down - so the frame it paints is a quarter of the width wider
/// on every side than the space it takes in a layout.
///
/// The drawing comes from <see cref="TempoRenderer"/>, the same code the pose comparison measures against the Mac's own
/// reference images. That is deliberate: one drawing path means the figure on the screen and the figure in the measurement
/// cannot drift, and a pose that differs from its reference differs on the screen for the same reason. The renderer is a
/// rasteriser, so the view rasterises at the display's own scale and shows the result; nothing is redrawn until the pose
/// or the size changes, because the held pose reads no clock.
///
/// What this does not do yet: the gesture. The renderer draws the held pose and takes no elapsed time, so there is no
/// eight-beat gesture to play and nothing for Reduce Motion to suppress. That is a gap in the renderer, named in
/// docs/native-windows/TEMPO-PORT.md, not a decision about the view.
/// </summary>
public sealed class TempoView : Grid
{
    private readonly Image _picture = new() { Stretch = Stretch.Fill };
    private TempoSpec _spec;
    private double _size;

    /// <param name="spec">Which pose, and the water level and beat it carries.</param>
    /// <param name="size">The drawing's width in device-independent pixels; its height follows.</param>
    /// <param name="label">A name for assistive technology. Without one the figure is decorative and hidden from it.</param>
    public TempoView(TempoSpec spec, double size, string? label = null)
    {
        _spec = spec;
        _size = size;
        IsHitTestVisible = false;
        Children.Add(_picture);
        Accessibility(label);
        ApplySize();
        Draw();
        // The first draw happens before the view has a window, so it cannot know the display's scale. Loading is when it
        // can, and a figure rasterised at the wrong scale is the one thing that reads as a mistake at any size.
        Loaded += (_, _) => Draw();
    }

    /// <summary>The height a drawing of this width takes: the view box's own proportion, 100 by 124.</summary>
    public static double HeightForWidth(double width) => CadenceTempoTokens.Size.HeightFor(width);

    /// <summary>The margin the drawing reaches past its box on every side, in points.</summary>
    public static double OverflowFor(double width) => width * CadenceTempoTokens.Overflow / CadenceTempoTokens.ViewBoxWidth;

    public TempoSpec Spec
    {
        get => _spec;
        set
        {
            _spec = value;
            Draw();
        }
    }

    /// <summary>The drawing's width. Its height, and the frame it paints, follow from it.</summary>
    public double Size
    {
        get => _size;
        set
        {
            _size = value;
            ApplySize();
            Draw();
        }
    }

    private void ApplySize()
    {
        Width = _size;
        Height = HeightForWidth(_size);
        var margin = OverflowFor(_size);
        _picture.Margin = new Thickness(-margin);
    }

    /// <summary>Rasterises the held pose at the display's scale and shows it.</summary>
    private void Draw()
    {
        if (_size <= 0) return;

        var margin = OverflowFor(_size);
        var frameWidth = _size + (2 * margin);
        var frameHeight = HeightForWidth(_size) + (2 * margin);
        // Two at least: a runner draws at 1x, and a 96-point figure rasterised at 1x is soft beside text that is not.
        var scale = Math.Max(2.0, XamlRoot?.RasterizationScale ?? 1.0);
        var pixelWidth = Math.Max(1, (int)Math.Round(frameWidth * scale));
        var pixelHeight = Math.Max(1, (int)Math.Round(frameHeight * scale));

        // Transparent, because Tempo sits on the window, a world's ground or a tile, and the Mac's canvas is transparent
        // too. The rasteriser composites premultiplied, which is what a WriteableBitmap reads.
        var canvas = new PathCanvas(pixelWidth, pixelHeight, new Rgba(0, 0, 0, 0), _size, margin);
        TempoRenderer.Draw(canvas, _spec);

        var bitmap = new WriteableBitmap(pixelWidth, pixelHeight);
        using (var stream = bitmap.PixelBuffer.AsStream())
        {
            var pixels = canvas.ToBgra();
            stream.Write(pixels, 0, pixels.Length);
        }
        bitmap.Invalidate();

        _picture.Source = bitmap;
        _picture.Width = frameWidth;
        _picture.Height = frameHeight;
    }

    private void Accessibility(string? label)
    {
        if (label is null)
        {
            // Decorative: present in the raw tree and nowhere else, which is the Mac's accessibilityHidden.
            AutomationProperties.SetAccessibilityView(this, AccessibilityView.Raw);
            return;
        }
        AutomationProperties.SetName(this, label);
        AutomationProperties.SetAccessibilityView(this, AccessibilityView.Content);
    }
}

/// <summary>
/// The app's face, for notifications and the capture bar: Tempo's "icon" pose on a soft tile (the Mac's
/// <c>TempoAppIcon</c>). The drawing fits the tile's height, centred, and the tile is the token's gradient at the token's
/// angle with its corners at a share of the side.
/// </summary>
public sealed class TempoAppIcon : Grid
{
    private readonly Border _tile;

    public TempoAppIcon(double size, string? label = null)
    {
        Width = size;
        Height = size;

        var brush = new LinearGradientBrush { StartPoint = GradientPoint(-1), EndPoint = GradientPoint(1) };
        brush.GradientStops.Add(new GradientStop { Color = CadenceTheme.ToColour(CadenceTempoTokens.Tile.Top), Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = CadenceTheme.ToColour(CadenceTempoTokens.Tile.Bottom), Offset = 1 });

        var drawing = size * CadenceTempoTokens.ViewBoxWidth / CadenceTempoTokens.ViewBoxHeight;
        _tile = new Border
        {
            Width = size,
            Height = size,
            Background = brush,
            CornerRadius = new CornerRadius(size * CadenceTempoTokens.Tile.CornerFraction),
            Child = new TempoView(TempoSpec.ForPose(TempoPose.PoseName.Icon), drawing, label),
        };
        Children.Add(_tile);
    }

    /// <summary>
    /// One end of the gradient line, as a point in the tile's own bounds. The line runs through the centre at the token's
    /// angle and is long enough that the corners take the end colours, which is what the Mac's unit points do.
    /// </summary>
    private static Windows.Foundation.Point GradientPoint(double sign)
    {
        var radians = CadenceTempoTokens.Tile.Angle * Math.PI / 180;
        var (dx, dy) = (Math.Sin(radians), -Math.Cos(radians));
        var half = (Math.Abs(dx) + Math.Abs(dy)) / 2;
        return new Windows.Foundation.Point(0.5 + (sign * dx * half), 0.5 + (sign * dy * half));
    }
}
