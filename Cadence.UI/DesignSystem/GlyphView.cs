using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Icons;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Cadence.UI.DesignSystem;

/// <summary>
/// Draws one glyph from <see cref="IconSet"/> at the size it is given. The paths are stroked at the width the set was
/// drawn at, and the second tone is the same ink at the set's hierarchical opacity, which is how the Mac's own symbols
/// read at these sizes.
/// </summary>
public sealed class GlyphView : Grid
{
    private readonly Canvas _canvas = new();
    private IconGlyph? _glyph;
    private double _size = 16;
    private Rgba _ink = Rgba.FromHex("#121116");

    public GlyphView()
    {
        _canvas.IsHitTestVisible = false;
        Children.Add(_canvas);
        Width = _size;
        Height = _size;
    }

    public IconGlyph? Glyph
    {
        get => _glyph;
        set { _glyph = value; Redraw(); }
    }

    public double Size
    {
        get => _size;
        set { _size = value; Width = value; Height = value; Redraw(); }
    }

    public Rgba Ink
    {
        get => _ink;
        set { _ink = value; Redraw(); }
    }

    private void Redraw()
    {
        _canvas.Children.Clear();
        if (_glyph is null) return;

        var grid = _glyph.ViewBox;
        _canvas.Width = grid;
        _canvas.Height = grid;
        var scale = _size / grid;
        _canvas.RenderTransform = new ScaleTransform { ScaleX = scale, ScaleY = scale };

        var brush = new SolidColorBrush(CadenceTheme.ToColour(_ink));
        foreach (var data in _glyph.Primary)
        {
            _canvas.Children.Add(Stroke(GlyphGeometry.ToGeometry([data]), brush, grid));
        }
        foreach (var data in _glyph.Secondary)
        {
            var path = Stroke(GlyphGeometry.ToGeometry([data]), brush, grid);
            path.Opacity = IconGlyph.SecondaryOpacity;
            _canvas.Children.Add(path);
        }
        foreach (var data in _glyph.Filled)
        {
            // A filled path is a solid mark inside an otherwise stroked glyph, such as the dot of the challenged icon.
            _canvas.Children.Add(new Path
            {
                Data = GlyphGeometry.ToGeometry([data]),
                Fill = brush,
                Stroke = null,
                Width = grid,
                Height = grid,
                Stretch = Stretch.None,
            });
        }
    }

    private static Path Stroke(Geometry geometry, Brush brush, double grid) => new()
    {
        Data = geometry,
        Stroke = brush,
        StrokeThickness = IconGlyph.StrokeWidth,
        StrokeLineJoin = PenLineJoin.Round,
        StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round,
        Fill = null,
        Width = grid,
        Height = grid,
        Stretch = Stretch.None,
    };
}
