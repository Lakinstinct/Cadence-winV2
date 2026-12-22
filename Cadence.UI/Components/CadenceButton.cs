using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Cadence.UI.Components;

/// <summary>How much weight a button carries. The design has exactly three: the one action, a second, and a quiet one.</summary>
public enum ButtonKind { Primary, Secondary, Quiet }

/// <summary>
/// A capsule button. It stays a real <see cref="Button"/> so keyboard, focus, automation and the pressed state come from
/// the platform; what changes is the paint, set through the template's own brush names so hover and press keep the
/// design's colours instead of falling back to Windows' grey.
/// </summary>
public sealed class CadenceButton : Button
{
    private ButtonKind _kind = ButtonKind.Primary;

    public CadenceButton()
    {
        Height = CadenceSize.ControlPrimary;
        Padding = new Thickness(CadenceSpace.S16, 0, CadenceSpace.S16, 0);
        CornerRadius = new CornerRadius(CadenceSize.ControlPrimary / 2);
        BorderThickness = new Thickness(0);
        HorizontalContentAlignment = HorizontalAlignment.Center;
        VerticalContentAlignment = VerticalAlignment.Center;
        UseSystemFocusVisuals = true;
        ApplyType(CadenceType.PanelAction);
        Apply();
    }

    public ButtonKind Kind
    {
        get => _kind;
        set { _kind = value; Apply(); }
    }

    /// <summary>The label, set in the button's own type role.</summary>
    public string Label
    {
        get => Content as string ?? "";
        set
        {
            Content = value;
            ApplyType(CadenceType.PanelAction);

            // Every button in this app names itself. A screen reader that announces "button" with no name is the same as a
            // control with no label, and the label is right there: a button whose visible text is its own name is announced
            // from that text, so setting it here covers every button that will ever be built from this one.
            AutomationProperties.SetName(this, value);
        }
    }

    private void Apply()
    {
        var theme = CadenceTheme.Current;
        var (background, foreground, hover, pressed) = _kind switch
        {
            ButtonKind.Secondary => (CadenceColor.Track, CadenceColor.Ink, CadenceColor.Card, CadenceColor.Line),
            ButtonKind.Quiet => (CadenceColor.Card, CadenceColor.Ink2, CadenceColor.Track, CadenceColor.Track),
            _ => (CadenceColor.Brand, CadenceColor.OnBrand, CadenceColor.Brand, CadenceColor.Brand),
        };

        // The template asks for these by name, so hover and press keep the design's colours.
        Resources["ButtonBackground"] = theme.Brush(background);
        Resources["ButtonBackgroundPointerOver"] = theme.Brush(hover);
        Resources["ButtonBackgroundPressed"] = theme.Brush(pressed);
        Resources["ButtonBackgroundDisabled"] = theme.Brush(CadenceColor.Track);
        Resources["ButtonForeground"] = theme.Brush(foreground);
        Resources["ButtonForegroundPointerOver"] = theme.Brush(foreground);
        Resources["ButtonForegroundPressed"] = theme.Brush(foreground);
        Resources["ButtonForegroundDisabled"] = theme.Brush(CadenceColor.Ink3);
        Resources["ButtonBorderBrush"] = theme.Brush(CadenceColor.Line);
        Resources["ButtonBorderBrushPointerOver"] = theme.Brush(CadenceColor.Line);
        Resources["ButtonBorderBrushPressed"] = theme.Brush(CadenceColor.Line);
        Background = theme.Brush(background);
        Foreground = theme.Brush(foreground);
        Opacity = _kind == ButtonKind.Quiet ? 1 : 1;
    }

    private void ApplyType(TypeToken token)
    {
        FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(token.Face));
        FontSize = token.Size;
        FontWeight = CadenceTypeface.Current.WeightFor(token.Weight);
        CharacterSpacing = token.TrackingInThousandths;
    }
}
