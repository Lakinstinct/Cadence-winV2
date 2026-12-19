using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Icons;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace Cadence.UI.Components;

/// <summary>What a row is for, which decides its height and how its trailing slot reads.</summary>
public enum RowKind
{
    /// <summary>A plan row: 40 high, a check or a state mark, the task, and a chip.</summary>
    Task,
    /// <summary>A found-today line: 36 high, a tone dot, the words, and where it came from.</summary>
    Found,
    /// <summary>A settings row: 44 high, a label, and the value or control on the right.</summary>
    Settings,
}

/// <summary>
/// One row of a list: a leading slot, a label that can wrap or truncate, and a trailing slot. Hover lifts the row to the
/// track colour, which is the only affordance a row has; a row that acts is a row with an action, not a button in disguise.
/// </summary>
public sealed class CadenceRow : Grid
{
    private readonly Border _hover = new();
    private readonly ContentPresenter _leading = new();
    private readonly TextBlock _label = new();
    private readonly TextBlock _detail = new();
    private readonly ContentPresenter _trailing = new();

    public CadenceRow()
    {
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Padding = new Thickness(CadenceSpace.S4, 0, CadenceSpace.S4, 0);
        Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));

        _hover.CornerRadius = new CornerRadius(CadenceRadius.Small);
        _hover.Background = CadenceTheme.Current.Brush(CadenceColor.Track);
        _hover.Opacity = 0;
        SetColumnSpan(_hover, 3);
        Children.Add(_hover);

        var middle = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        middle.Children.Add(_label);
        middle.Children.Add(_detail);
        SetColumn(middle, 1);
        Children.Add(middle);

        _leading.VerticalAlignment = VerticalAlignment.Center;
        _leading.Margin = new Thickness(0, 0, CadenceSpace.S12, 0);
        SetColumn(_leading, 0);
        Children.Add(_leading);

        _trailing.VerticalAlignment = VerticalAlignment.Center;
        _trailing.Margin = new Thickness(CadenceSpace.S12, 0, 0, 0);
        SetColumn(_trailing, 2);
        Children.Add(_trailing);

        PointerEntered += (_, _) => _hover.Opacity = 1;
        PointerExited += (_, _) => _hover.Opacity = 0;
        Apply();
    }

    public RowKind Kind
    {
        get => _kind;
        set { _kind = value; Apply(); }
    }
    private RowKind _kind = RowKind.Task;

    public string Label
    {
        get => _label.Text;
        set => _label.Text = value;
    }

    /// <summary>A second line, used by the settings rows and by a task that carries a note.</summary>
    public string Detail
    {
        get => _detail.Text;
        set
        {
            _detail.Text = value;
            _detail.Visibility = string.IsNullOrEmpty(value) ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    public IconGlyph? LeadingGlyph
    {
        get => _leading.Content as GlyphView is { } view ? view.Glyph : null;
        set
        {
            if (value is null)
            {
                _leading.Content = null;
                return;
            }
            _leading.Content = new GlyphView { Glyph = value, Size = CadenceIcon.Small, Ink = InkFor(value) };
        }
    }

    public UIElement? Leading
    {
        get => _leading.Content as UIElement;
        set => _leading.Content = value;
    }

    public UIElement? Trailing
    {
        get => _trailing.Content as UIElement;
        set => _trailing.Content = value;
    }

    /// <summary>Marks the row as done: the label dims and takes a strikethrough rule, as the Mac's completed rows do.</summary>
    public bool Done
    {
        get => _done;
        set { _done = value; Apply(); }
    }
    private bool _done;

    private void Apply()
    {
        var theme = CadenceTheme.Current;
        Height = Kind switch
        {
            RowKind.Found => CadenceSize.FoundRow,
            RowKind.Settings => CadenceSize.SettingsRow,
            _ => CadenceSize.TaskRow,
        };

        var token = Kind switch
        {
            RowKind.Found => CadenceType.Comparison,
            RowKind.Settings => CadenceType.SettingsRow,
            _ => CadenceType.Body,
        };
        var ink = Done ? CadenceColor.Ink3 : (Kind == RowKind.Found ? CadenceColor.Ink2 : CadenceColor.Ink);
        _label.FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(token.Face));
        _label.FontSize = token.Size;
        _label.FontWeight = CadenceTypeface.Current.WeightFor(token.Weight);
        _label.CharacterSpacing = token.TrackingInThousandths;
        _label.LineHeight = token.LineHeight;
        _label.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _label.TextWrapping = TextWrapping.NoWrap;
        _label.TextTrimming = TextTrimming.CharacterEllipsis;
        _label.Foreground = theme.Brush(ink);
        _label.TextDecorations = Done ? TextDecorations.Strikethrough : TextDecorations.None;
        _label.VerticalAlignment = VerticalAlignment.Center;

        _detail.FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(CadenceType.Comparison.Face));
        _detail.FontSize = CadenceType.Comparison.Size;
        _detail.LineHeight = CadenceType.Comparison.LineHeight;
        _detail.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _detail.Foreground = theme.Brush(CadenceColor.Ink3);
        _detail.TextWrapping = TextWrapping.NoWrap;
        _detail.TextTrimming = TextTrimming.CharacterEllipsis;
    }

    private static Rgba InkFor(IconGlyph glyph) => CadenceColor.Ink.Value(CadenceTheme.Current.IsDark);
}
