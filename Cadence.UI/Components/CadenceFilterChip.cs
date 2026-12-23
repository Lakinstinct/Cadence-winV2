using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Cadence.UI.Components;

/// <summary>
/// A filter chip: a capsule you press to narrow a list, on or off. It is a real <see cref="Button"/>, so keyboard, focus,
/// automation and the pressed state come from the platform, and it is the counterpart of the display-only
/// <see cref="CadenceChip"/> rather than a second version of it: that one never takes a click, this one exists to.
///
/// The Mac's own chip (CadenceUI/Log/LogParts.swift, FilterChip): 28 high, card at rest with ink-2 text, ink filled with
/// canvas text when on, the focus ring in the focus colour, and ink text on hover.
/// </summary>
public sealed class CadenceFilterChip : Button
{
    /// <summary>The Mac's list chip role: 13/20 semibold.</summary>
    private static readonly TypeToken ChipType = new("list chip", Face.Text, 13, 20, 600, 0, "Delivery");

    private readonly TextBlock _label = new();
    private readonly Border _capsule = new();
    private bool _isOn;
    private bool _hover;

    public CadenceFilterChip()
    {
        Height = CadenceSize.ControlToolbar;
        Padding = new Thickness(0);
        BorderThickness = new Thickness(0);
        CornerRadius = new CornerRadius(CadenceSize.ControlToolbar / 2);
        UseSystemFocusVisuals = false;
        // A stretched capsule over a real background brush, which is how CadenceButton is built. This is not a guess about
        // a cause: the component's first shape - a null Background and a shrink-wrapped capsule - has never been on a
        // sheet, because the capture harness failed on its own missing using before any sheet rendered. This shape has:
        // components-filter-chip drew at 622x152 with it. It stays until something shows it is wrong.
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Center;

        _label.FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(ChipType.Face));
        _label.FontSize = ChipType.Size;
        _label.FontWeight = CadenceTypeface.Current.WeightFor(ChipType.Weight);
        _label.CharacterSpacing = ChipType.TrackingInThousandths;
        _label.LineHeight = ChipType.LineHeight;
        _label.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _label.TextWrapping = TextWrapping.NoWrap;
        _label.VerticalAlignment = VerticalAlignment.Center;

        _capsule.CornerRadius = new CornerRadius(CadenceSize.ControlToolbar / 2);
        _capsule.Padding = new Thickness(CadenceSpace.S12, 0, CadenceSpace.S12, 0);
        _capsule.Child = _label;
        Content = _capsule;

        PointerEntered += (_, _) => { _hover = true; Paint(); };
        PointerExited += (_, _) => { _hover = false; Paint(); };
        GotFocus += (_, _) => Paint();
        LostFocus += (_, _) => Paint();
        Click += (_, _) => IsOn = !IsOn;
        Paint();
    }

    /// <summary>The chip's word: "Delivery", "Observed", "All".</summary>
    public string Label
    {
        get => _label.Text;
        set
        {
            _label.Text = value;
            // A capsule, not a word: the platform derives a button's name from a string's content and from nothing else, so a
            // chip whose content is a Border announces "button" unless it names itself.
            AutomationProperties.SetName(this, value);
        }
    }

    /// <summary>Whether this chip is the one narrowing the list. Pressing it flips it.</summary>
    public bool IsOn
    {
        get => _isOn;
        set
        {
            if (_isOn == value) return;
            _isOn = value;
            Paint();
            Toggled?.Invoke(this, IsOn);
        }
    }

    /// <summary>Raised after <see cref="IsOn"/> changes, with the new value.</summary>
    public event EventHandler<bool>? Toggled;

    /// <summary>Repaints after a theme change.</summary>
    public void Refresh() => Paint();

    private void Paint()
    {
        var theme = CadenceTheme.Current;
        // The template asks for these by name, so the platform's grey never shows through on hover or press and the
        // capsule is the only thing that paints.
        var fill = _isOn ? CadenceColor.Ink : CadenceColor.Card;
        Resources["ButtonBackground"] = theme.Brush(fill);
        Resources["ButtonBackgroundPointerOver"] = theme.Brush(fill);
        Resources["ButtonBackgroundPressed"] = theme.Brush(fill);
        Resources["ButtonBackgroundDisabled"] = theme.Brush(CadenceColor.Track);
        Resources["ButtonBorderBrush"] = theme.Brush(CadenceColor.Line);
        Resources["ButtonBorderBrushPointerOver"] = theme.Brush(CadenceColor.Line);
        Resources["ButtonBorderBrushPressed"] = theme.Brush(CadenceColor.Line);
        Background = theme.Brush(fill);
        _capsule.Background = theme.Brush(fill);
        _label.Foreground = theme.Brush(_isOn ? CadenceColor.Canvas : _hover ? CadenceColor.Ink : CadenceColor.Ink2);
        // The focus ring is the design's own colour rather than the platform's, because the capsule has no edge to draw
        // it on; a disabled chip keeps its shape and loses its text weight instead of disappearing.
        _capsule.BorderThickness = new Thickness(FocusState == FocusState.Unfocused ? 0 : 2);
        _capsule.BorderBrush = theme.Brush(CadenceColor.Focus);
        // The disabled opacity is the design's own number, in one place: a literal here would be the second place 0.45 lives
        // and the first to drift (UI-SET-14).
        Opacity = IsEnabled ? 1 : Cadence.DesignSystem.Panel.PanelMetrics.Disabled;
    }
}
