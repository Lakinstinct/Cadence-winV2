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
/// The quiet pill that switches a chart and its table twin (TodayControls.swift:71-90). A chart is a picture; the table is
/// the same figures for anyone who cannot read the picture, and this is how they ask for it.
///
/// The label is what pressing it will do - "Table" while the chart shows, "Chart" while the table does - because a control
/// named for its current state makes a person work out which way it goes.
/// </summary>
public sealed class TwinToggle : Button
{
    private readonly ColorToken _ink;
    private readonly ColorToken _ground;
    private bool _table;

    public TwinToggle(ColorToken ink, ColorToken ground)
    {
        _ink = ink;
        _ground = ground;
        Height = CadenceSize.Chip;
        Padding = new Thickness(CadenceSpace.S8, 0, CadenceSpace.S8, 0);
        CornerRadius = new CornerRadius(CadenceSize.Chip / 2);
        BorderThickness = new Thickness(0);
        Background = CadenceTheme.Current.Brush(_ground);
        Foreground = CadenceTheme.Current.Brush(_ink);
        FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(CadenceType.Label.Face));
        FontSize = CadenceType.Label.Size;
        FontWeight = CadenceTypeface.Current.WeightFor(CadenceType.Label.Weight);
        VerticalAlignment = VerticalAlignment.Center;
        Click += (_, _) => IsTable = !IsTable;
        Paint();
    }

    /// <summary>Raised when the person asks for the other one.</summary>
    public event Action<bool>? Toggled;

    /// <summary>Whether the table is showing. Setting it repaints the label and says what it does.</summary>
    public bool IsTable
    {
        get => _table;
        set
        {
            if (_table == value) return;
            _table = value;
            Paint();
            Toggled?.Invoke(_table);
        }
    }

    private void Paint()
    {
        Content = _table ? "Chart" : "Table";
        AutomationProperties.SetName(this, _table ? "Show the chart" : "Show the table");
        Background = CadenceTheme.Current.Brush(_ground);
        Foreground = CadenceTheme.Current.Brush(_ink);
    }
}
