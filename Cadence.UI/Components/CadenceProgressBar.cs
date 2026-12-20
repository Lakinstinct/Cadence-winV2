using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Cadence.UI.Components;

/// <summary>
/// The plan bar: what is finished, what is left, and what is only planned. The design draws three parts rather than one
/// fill, because a bar that cannot show "planned but not done" would be a different claim.
/// </summary>
public sealed class CadenceProgressBar : Grid
{
    private readonly Border _track = new();
    private readonly Border _done = new();
    private readonly Border _planned = new();
    private double _doneShare;
    private double _plannedShare;

    public CadenceProgressBar()
    {
        Height = 4;
        CornerRadius = new CornerRadius(2);
        _track.CornerRadius = new CornerRadius(2);
        _done.CornerRadius = new CornerRadius(2);
        _planned.CornerRadius = new CornerRadius(2);
        Children.Add(_track);
        Children.Add(_done);
        Children.Add(_planned);
        SizeChanged += (_, _) => Layout();
        Apply();
    }

    /// <summary>The share finished, 0 to 1.</summary>
    public double DoneShare
    {
        get => _doneShare;
        set { _doneShare = Math.Clamp(value, 0, 1); Layout(); }
    }

    /// <summary>The share planned but not finished, 0 to 1, drawn as an outline after the fill.</summary>
    public double PlannedShare
    {
        get => _plannedShare;
        set { _plannedShare = Math.Clamp(value, 0, 1); Layout(); }
    }

    private void Apply()
    {
        var theme = CadenceTheme.Current;
        _track.Background = theme.Brush(CadenceColor.Track);
        _done.Background = theme.Brush(CadenceColor.Brand);
        _planned.BorderBrush = theme.Brush(CadenceColor.Line);
        _planned.BorderThickness = new Thickness(CadenceStroke.Hair);
        _planned.Background = null;
        Layout();
    }

    private void Layout()
    {
        var width = ActualWidth;
        if (width <= 0) return;
        _done.Width = width * _doneShare;
        _done.HorizontalAlignment = HorizontalAlignment.Left;
        _planned.Width = width * _plannedShare;
        _planned.HorizontalAlignment = HorizontalAlignment.Left;
        _planned.Margin = new Thickness(width * _doneShare, 0, 0, 0);
    }
}

/// <summary>
/// A card: the surface, its padding, and the pieces a card is made of. The header is a label and an optional table toggle,
/// which is the shape every card on Today and Insights uses.
/// </summary>
public sealed class CadenceCard : CadenceSurface
{
    private readonly StackPanel _body = new() { Spacing = 0 };
    private readonly StackPanel _rows = new() { Spacing = 0 };
    private readonly Grid _header = new();
    private readonly TextBlock _title = new();
    private readonly ContentPresenter _headerTrailing = new();

    public CadenceCard()
    {
        Kind = SurfaceKind.Card;
        InnerPadding = new Thickness(CadenceSpace.S16);
        _header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(_title, 0);
        Grid.SetColumn(_headerTrailing, 1);
        _header.Children.Add(_title);
        _header.Children.Add(_headerTrailing);

        _body.Children.Add(_header);
        _body.Children.Add(_rows);
        Inner = _body;
        Apply();
    }

    public string Title
    {
        get => _title.Text;
        set
        {
            _title.Text = value;
            _header.Visibility = string.IsNullOrEmpty(value) ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    /// <summary>A control in the header's right side, usually the table toggle.</summary>
    public UIElement? HeaderTrailing
    {
        get => _headerTrailing.Content as UIElement;
        set => _headerTrailing.Content = value;
    }

    /// <summary>Rows go under the header, separated by hairlines, which is how every list in the design reads.</summary>
    public IList<UIElement> Rows => _rows.Children;

    public void AddRow(UIElement row)
    {
        if (_rows.Children.Count > 0) _rows.Children.Add(CadenceDivider.Create());
        _rows.Children.Add(row);
    }

    private void Apply()
    {
        var theme = CadenceTheme.Current;
        var token = CadenceType.Label;
        _title.FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(token.Face));
        _title.FontSize = token.Size;
        _title.FontWeight = CadenceTypeface.Current.WeightFor(token.Weight);
        _title.CharacterSpacing = token.TrackingInThousandths;
        _title.LineHeight = token.LineHeight;
        _title.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _title.Foreground = theme.Brush(CadenceColor.Ink3);
        _title.VerticalAlignment = VerticalAlignment.Center;
        _header.Margin = new Thickness(0, 0, 0, CadenceSpace.S8);
    }
}
