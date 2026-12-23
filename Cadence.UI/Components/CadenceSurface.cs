using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Cadence.UI.Components;

/// <summary>Which ground a surface sits on, which decides its fill and whether it carries a hairline.</summary>
public enum SurfaceKind
{
    /// <summary>A card: the card colour, the card radius, a hairline.</summary>
    Card,
    /// <summary>A floating panel or sheet: glass, which becomes the opaque panel colour under Reduce Transparency.</summary>
    Floating,
    /// <summary>A quiet well inside a card: the track colour, no hairline.</summary>
    Well,
}

/// <summary>
/// The rounded ground every visible part sits on. It owns the three things that must never be improvised: the fill from a
/// token, the radius from <see cref="CadenceRadius"/>, and the hairline. Nothing in this interface paints its own corner.
/// </summary>
public class CadenceSurface : ContentControl
{
    private readonly Border _border = new();
    private readonly Border _hairline = new();
    private readonly Grid _root = new();

    public CadenceSurface()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        // Stretch, not Top: the content of this control is the ground itself, so a Top-aligned ground paints only as tall
        // as the text inside it. A card in a Grid row then looked shorter than its neighbour even though the card was
        // stretched. Inside the padding, a card's own content still sits at the top.
        VerticalContentAlignment = VerticalAlignment.Stretch;
        _root.Children.Add(_border);
        _root.Children.Add(_hairline);
        Content = _root;
        Apply();
    }

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(SurfaceKind), typeof(CadenceSurface),
        new PropertyMetadata(SurfaceKind.Card, (d, _) => ((CadenceSurface)d).Apply()));

    public SurfaceKind Kind
    {
        get => (SurfaceKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(
        nameof(Radius), typeof(double), typeof(CadenceSurface),
        new PropertyMetadata(CadenceRadius.Card, (d, _) => ((CadenceSurface)d).Apply()));

    /// <summary>The outer radius. An inner control's radius is this minus its padding, so corners stay concentric.</summary>
    public double Radius
    {
        get => (double)GetValue(RadiusProperty);
        set => SetValue(RadiusProperty, value);
    }

    public static readonly DependencyProperty InnerPaddingProperty = DependencyProperty.Register(
        nameof(InnerPadding), typeof(Thickness), typeof(CadenceSurface),
        new PropertyMetadata(new Thickness(CadenceSpace.S16), (d, _) => ((CadenceSurface)d).Apply()));

    /// <summary>The space between the surface's edge and its content. Named for the inside so it never shadows the
    /// control's own padding, which is not what this is.</summary>
    public Thickness InnerPadding
    {
        get => (Thickness)GetValue(InnerPaddingProperty);
        set => SetValue(InnerPaddingProperty, value);
    }

    public static readonly DependencyProperty Content_Property = DependencyProperty.Register(
        nameof(Inner), typeof(UIElement), typeof(CadenceSurface), new PropertyMetadata(null, (d, _) => ((CadenceSurface)d).Apply()));

    /// <summary>The content, inside the padding. Kept separate from <see cref="ContentControl.Content"/>, which is the ground.</summary>
    public UIElement? Inner
    {
        get => (UIElement?)GetValue(Content_Property);
        set => SetValue(Content_Property, value);
    }

    private void Apply()
    {
        var theme = CadenceTheme.Current;
        var radius = new CornerRadius(Radius);
        _border.CornerRadius = radius;
        _hairline.CornerRadius = radius;
        _border.Padding = InnerPadding;

        switch (Kind)
        {
            case SurfaceKind.Floating:
                // Glass under Reduce Transparency is the opaque panel colour; the design says so, and Windows reports the
                // setting, so the app follows it rather than pretending the blur is always there.
                _border.Background = theme.ReduceTransparency ? theme.ReducedGlass : theme.Brush(CadenceColor.Panel);
                _hairline.BorderBrush = theme.Brush(CadenceColor.Line);
                _hairline.BorderThickness = new Thickness(CadenceStroke.Hair);
                break;
            case SurfaceKind.Well:
                _border.Background = theme.Brush(CadenceColor.Track);
                _hairline.BorderThickness = new Thickness(0);
                break;
            default:
                _border.Background = theme.Brush(CadenceColor.Card);
                _hairline.BorderBrush = theme.Brush(CadenceColor.Line);
                _hairline.BorderThickness = new Thickness(CadenceStroke.Hair);
                break;
        }

        _border.Child = Inner;
    }
}

/// <summary>A one-pixel rule in the line colour, which is what separates rows and sections.</summary>
public static class CadenceDivider
{
    /// <summary>A rule that fills its container's width. Rectangle is sealed, so this is a factory rather than a type.</summary>
    public static Rectangle Create() => new()
    {
        Height = CadenceStroke.Hair,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        Fill = CadenceTheme.Current.Brush(CadenceColor.Line),
    };
}
