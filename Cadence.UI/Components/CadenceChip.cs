using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Cadence.UI.Components;

/// <summary>
/// A small capsule label: a ticket key, a count, a state word. It never holds an action and never takes a click; a thing
/// that looks like a chip and behaves like a button is the mistake this type exists to avoid.
/// </summary>
public sealed class CadenceChip : Grid
{
    private readonly TextBlock _text = new();
    private readonly Border _border = new();

    public CadenceChip()
    {
        Height = CadenceSize.Chip;
        VerticalAlignment = VerticalAlignment.Center;
        IsHitTestVisible = false;
        _border.CornerRadius = new CornerRadius(CadenceRadius.Small);
        _border.Padding = new Thickness(CadenceSpace.S8, 0, CadenceSpace.S8, 0);
        _border.Child = _text;
        Children.Add(_border);
        Apply();
    }

    public string Text
    {
        get => _text.Text;
        set => _text.Text = value;
    }

    /// <summary>A chip on the track colour is quiet; on the card colour it reads as a key.</summary>
    public bool Quiet { get; set; } = true;

    public void Refresh() => Apply();

    private void Apply()
    {
        var theme = CadenceTheme.Current;
        var token = CadenceType.Label;
        _border.Background = theme.Brush(Quiet ? CadenceColor.Track : CadenceColor.Card);
        _text.Foreground = theme.Brush(Quiet ? CadenceColor.Ink3 : CadenceColor.Ink2);
        _text.FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(token.Face));
        _text.FontSize = token.Size;
        _text.FontWeight = CadenceTypeface.Current.WeightFor(token.Weight);
        _text.CharacterSpacing = token.TrackingInThousandths;
        _text.VerticalAlignment = VerticalAlignment.Center;
        _text.LineHeight = token.LineHeight;
        _text.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _text.TextWrapping = TextWrapping.NoWrap;
    }
}
