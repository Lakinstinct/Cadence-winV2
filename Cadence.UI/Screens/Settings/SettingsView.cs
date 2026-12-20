using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.Settings;

/// <summary>
/// Settings (the Mac's <c>Window/SettingsSection.swift</c> and <c>Settings/</c>): the eight panes down the left, their rows
/// on the right.
///
/// Every row is a fact the core answered — a boundary time, a hotkey, a collector's last run, the folder, the backup count.
/// The editing controls arrive with their own commits; what is here reads, and reads only what was answered.
/// </summary>
public sealed class SettingsView : UserControl
{
    private readonly StackPanel _nav = new() { Spacing = CadenceSpace.S2, Width = 168 };
    private readonly StackPanel _rows = new() { Spacing = CadenceSpace.S8 };
    private readonly TextBlock _heading;
    private readonly Dictionary<string, Button> _navButtons = [];
    private readonly Dictionary<string, IReadOnlyList<(string Label, string Value)>> _panes;

    public SettingsView(IReadOnlyList<string> paneNames, Dictionary<string, IReadOnlyList<(string Label, string Value)>> panes)
    {
        ArgumentNullException.ThrowIfNull(paneNames);
        _panes = panes ?? throw new ArgumentNullException(nameof(panes));
        _heading = CadenceTypeface.Current.Block(CadenceType.Section);
        _heading.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink);

        foreach (var name in paneNames)
        {
            var button = new CadenceButton { Kind = ButtonKind.Quiet, Label = name, HorizontalAlignment = HorizontalAlignment.Stretch };
            button.Click += (_, _) => Open(name);
            _navButtons[name] = button;
            _nav.Children.Add(button);
        }

        var body = new StackPanel { Spacing = CadenceSpace.S12, Margin = new Thickness(CadenceSpace.S24, 0, 0, 0) };
        body.Children.Add(_heading);
        body.Children.Add(_rows);

        var root = new Grid { Padding = new Thickness(CadenceSpace.WindowContent) };
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(_nav, 0);
        root.Children.Add(_nav);
        var scroller = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = body,
        };
        Grid.SetColumn(scroller, 1);
        root.Children.Add(scroller);
        Content = root;

        if (paneNames.Count > 0) Open(paneNames[0]);
    }

    /// <summary>Shows one pane. A pane with no rows says so rather than showing an empty card.</summary>
    public void Open(string pane)
    {
        _heading.Text = pane;
        _rows.Children.Clear();
        foreach (var (name, button) in _navButtons) button.IsEnabled = name != pane;

        if (!_panes.TryGetValue(pane, out var rows) || rows.Count == 0)
        {
            _rows.Children.Add(Text(CadenceType.Body, "Nothing to show here yet.", CadenceColor.Ink3));
            return;
        }

        foreach (var (label, value) in rows)
        {
            _rows.Children.Add(Row(label, value));
        }
    }

    private static UIElement Row(string label, string value)
    {
        var grid = new Grid { ColumnSpacing = CadenceSpace.S12, Height = CadenceSize.SettingsRow };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var name = Text(CadenceType.SettingsRow, label, CadenceColor.Ink2);
        name.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(name, 0);
        grid.Children.Add(name);

        var answer = Text(CadenceType.SettingsValue, value, CadenceColor.Ink);
        answer.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(answer, 1);
        grid.Children.Add(answer);
        return grid;
    }

    private static TextBlock Text(TypeToken token, string text, ColorToken colour)
    {
        var block = CadenceTypeface.Current.Block(token, text);
        block.Foreground = CadenceTheme.Current.Brush(colour);
        block.TextWrapping = TextWrapping.Wrap;
        return block;
    }
}
