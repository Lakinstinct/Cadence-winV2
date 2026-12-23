using System.Globalization;
using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Sheets;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Cadence.UI.Screens.Sheets;

/// <summary>
/// The morning plan sheet (docs/SPEC.md section 4.4): "What matters today?" Carried tasks come ticked, suggestions wait to
/// be picked, and typed tasks join ticked. It writes nothing until Start the day, which raises <see cref="Started"/> for the
/// host to commit.
/// <para>
/// The Mac's sheet is drawn by <c>Sheets/PlanSheet.swift</c> over <c>SheetParts.swift</c>; this follows the same parts - the
/// frame at one width, the kicker, the title, the three groups, the add field, the count note, the quiet note, the day-off
/// line and the footer with the primary rightmost.
/// </para>
/// </summary>
public sealed class PlanSheetView : UserControl
{
    private readonly PlanSheetModel _model;
    private readonly StackPanel _root = new() { Spacing = 0 };
    private readonly TextBlock _countNote;
    private readonly TextBlock _quietNote;
    private readonly TextBox _addField;
    private readonly Button _addButton;
    private readonly Button _start;
    private readonly StackPanel _rows = new() { Spacing = 0 };

    private static CadenceTheme Theme => CadenceTheme.Current;

    public PlanSheetView(PlanSheetModel model)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));

        var frame = new StackPanel { Spacing = 0 };

        var kicker = Block(CadenceType.Label, SheetDate.Kicker(_model.Day, CultureInfo.CurrentCulture));
        kicker.Foreground = Theme.Brush(CadenceColor.Ink3);
        frame.Children.Add(kicker);

        var title = Block(CadenceType.Section, "What matters today?");
        title.Foreground = Theme.Brush(CadenceColor.Ink);
        title.Margin = new Thickness(0, CadenceSpace.S4, 0, CadenceSpace.S8);
        title.TextWrapping = TextWrapping.Wrap;
        AutomationProperties.SetHeadingLevel(title, AutomationHeadingLevel.Level2);
        frame.Children.Add(title);

        frame.Children.Add(_rows);

        _addField = new TextBox
        {
            PlaceholderText = "Add a task",
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(Face.Text)),
            FontSize = CadenceType.Body.Size,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _addField.TextChanged += (_, _) => Refresh();
        _addField.KeyDown += (_, args) =>
        {
            if (args.Key != Windows.System.VirtualKey.Enter) return;
            args.Handled = true;
            _model.Draft = _addField.Text;
            if (_model.AddDraft()) _addField.Text = string.Empty;
            Refresh();
        };

        _addButton = Small("Add");
        _addButton.Click += (_, _) =>
        {
            _model.Draft = _addField.Text;
            if (_model.AddDraft()) _addField.Text = string.Empty;
            Refresh();
        };

        var addRow = new Grid { ColumnSpacing = CadenceSpace.S8 };
        addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(_addField, 0);
        addRow.Children.Add(_addField);
        Grid.SetColumn(_addButton, 1);
        addRow.Children.Add(_addButton);

        var addSurface = new Border
        {
            Height = CadenceSize.ControlPrimary,
            CornerRadius = new CornerRadius(CadenceRadius.Control),
            Background = Theme.Brush(CadenceColor.Track),
            Padding = new Thickness(CadenceSpace.S12, CadenceSpace.S4, CadenceSpace.S4, CadenceSpace.S4),
            Margin = new Thickness(0, CadenceSpace.S12, 0, 0),
            Child = addRow,
        };
        frame.Children.Add(addSurface);

        _countNote = Block(CadenceType.Comparison, _model.CountNote);
        _countNote.Foreground = Theme.Brush(CadenceColor.Ink3);
        _countNote.TextWrapping = TextWrapping.Wrap;
        _countNote.Margin = new Thickness(0, CadenceSpace.S8, 0, 0);
        frame.Children.Add(_countNote);

        _quietNote = Block(CadenceType.Comparison, PlanSheetModel.QuietNote);
        _quietNote.Foreground = Theme.Brush(CadenceColor.Ink2);
        _quietNote.TextWrapping = TextWrapping.Wrap;
        _quietNote.Margin = new Thickness(0, CadenceSpace.S4, 0, 0);
        frame.Children.Add(_quietNote);

        var dayOff = DayOffLine();
        frame.Children.Add(dayOff);

        var later = Small("Later");
        later.Click += (_, _) => Later?.Invoke();

        _start = new Button
        {
            Height = CadenceSize.ControlPrimary,
            CornerRadius = new CornerRadius(CadenceSize.ControlPrimary / 2),
            Background = Theme.Brush(CadenceColor.Ink),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(CadenceSpace.S16, 0, CadenceSpace.S8, 0),
            Content = PrimaryContent("Start the day", "Ctrl+Enter"),
        };
        // The content is words in a row rather than a string, so the button has to carry its own name.
        AutomationProperties.SetName(_start, "Start the day");
        _start.Click += (_, _) => Started?.Invoke();

        var footer = new Grid { ColumnSpacing = CadenceSpace.S8, Margin = new Thickness(0, CadenceSpace.S24, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(later, 0);
        footer.Children.Add(later);
        Grid.SetColumn(_start, 1);
        footer.Children.Add(_start);
        frame.Children.Add(footer);

        Content = new Border
        {
            Width = SheetLayout.Width,
            CornerRadius = new CornerRadius(SheetLayout.Radius),
            Background = Theme.ReduceTransparency ? Theme.ReducedGlass : Theme.Brush(CadenceColor.Card),
            Padding = new Thickness(SheetLayout.Padding),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = frame,
        };

        Refresh();
    }

    /// <summary>Start the day: the host commits the plan and closes the sheet.</summary>
    public event Action? Started;

    /// <summary>Later: the host closes the sheet and writes nothing.</summary>
    public event Action? Later;

    /// <summary>A day off was declared from the sheet's own line.</summary>
    public event Action<DayState>? DayOffChosen;

    /// <summary>
    /// How a title is shown, so discreet mode can say "Task 1" instead of the title. The host supplies it; the sheet never
    /// decides what may be read aloud.
    /// </summary>
    public Func<string, int, string> Title { get; set; } = (title, _) => title;

    /// <summary>Redraws the rows, the note and the two buttons from the model.</summary>
    public void Refresh()
    {
        _rows.Children.Clear();
        Group(PlanRowGroup.Carried, "Carried over");
        Group(PlanRowGroup.Suggested, "Suggested from your sources");
        Group(PlanRowGroup.Added, "Added by you");

        _countNote.Text = _model.CountNote;
        _quietNote.Visibility = _model.ShowsQuietNote ? Visibility.Visible : Visibility.Collapsed;
        _start.IsEnabled = _model.CanStart;
        _addButton.IsEnabled = _model.Draft.Trim().Length > 0 || _addField.Text.Trim().Length > 0;
    }

    private void Group(PlanRowGroup group, string label)
    {
        var rows = _model.RowsIn(group);
        if (rows.Count == 0) return;

        var head = Block(CadenceType.Label, label);
        head.Foreground = Theme.Brush(CadenceColor.Ink3);
        head.Margin = new Thickness(0, CadenceSpace.S12, 0, CadenceSpace.S4);
        AutomationProperties.SetHeadingLevel(head, AutomationHeadingLevel.Level3);
        _rows.Children.Add(head);

        // The index is the row's place in the whole sheet, which is what a title's number is derived from.
        foreach (var row in rows)
        {
            _rows.Children.Add(PickRow(row, IndexOf(row)));
        }
    }

    private int IndexOf(PlanRow row)
    {
        for (var index = 0; index < _model.Rows.Count; index++)
        {
            if (ReferenceEquals(_model.Rows[index], row)) return index;
        }

        return 0;
    }

    private FrameworkElement PickRow(PlanRow row, int index)
    {
        var picked = _model.IsPicked(row);

        var grid = new Grid { ColumnSpacing = CadenceSpace.S8, Height = SheetLayout.PickRow };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tick = new Canvas { Width = SheetLayout.Tick, Height = SheetLayout.Tick, VerticalAlignment = VerticalAlignment.Center };
        var ring = new Ellipse
        {
            Width = SheetLayout.Tick - SheetLayout.TickStroke,
            Height = SheetLayout.Tick - SheetLayout.TickStroke,
            Stroke = Theme.Brush(picked ? CadenceColor.Ink : CadenceColor.Ink3),
            StrokeThickness = SheetLayout.TickStroke,
            Fill = picked ? Theme.Brush(CadenceColor.Ink) : new SolidColorBrush(Microsoft.UI.Colors.Transparent),
        };
        Canvas.SetLeft(ring, SheetLayout.TickStroke / 2);
        Canvas.SetTop(ring, SheetLayout.TickStroke / 2);
        tick.Children.Add(ring);
        Grid.SetColumn(tick, 0);
        grid.Children.Add(tick);

        var words = Block(SheetType.Row, Title(row.Title, index));
        words.Foreground = Theme.Brush(CadenceColor.Ink);
        words.MaxLines = 1;
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        words.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(words, 1);
        grid.Children.Add(words);

        if (row.Note is { } note)
        {
            var reason = Block(CadenceType.Comparison, note);
            reason.Foreground = Theme.Brush(CadenceColor.Ink3);
            reason.MaxLines = 1;
            reason.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(reason, 2);
            grid.Children.Add(reason);
        }

        var surface = new Border
        {
            CornerRadius = new CornerRadius(CadenceRadius.Small),
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            Child = grid,
        };

        // An added row is the plan already, so it is not a control and does not pretend to be one.
        if (row.Group != PlanRowGroup.Added)
        {
            surface.PointerEntered += (_, _) => surface.Background = Theme.Brush(CadenceColor.Line);
            surface.PointerExited += (_, _) => surface.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            surface.Tapped += (_, _) =>
            {
                _model.Toggle(row.Id);
                Refresh();
            };
            AutomationProperties.SetName(surface, row.Note is { } reason ? $"{row.Title}, {reason}" : row.Title);
            AutomationProperties.SetHelpText(surface, picked ? "Picked" : "Not picked");
        }

        return surface;
    }

    private FrameworkElement DayOffLine()
    {
        var line = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = CadenceSpace.S4,
            Margin = new Thickness(0, CadenceSpace.S12, 0, 0),
        };

        var lead = Block(CadenceType.Comparison, "Not working today:");
        lead.Foreground = Theme.Brush(CadenceColor.Ink3);
        lead.VerticalAlignment = VerticalAlignment.Center;
        line.Children.Add(lead);

        foreach (var (state, title) in new[]
                 {
                     // Three, because the Mac offers three (PlanSheet.swift:293-295). Weekend is a state the day reads off
                     // its own kind, never a thing a person chooses, and a fourth button here made the Windows sheet look
                     // like parity while offering a declaration the Mac has no way to make.
                     (DayState.Leave, "Leave"),
                     (DayState.Sick, "Sick"),
                     (DayState.Holiday, "Holiday"),
                 })
        {
            var button = Small(title);
            var chosen = state;
            button.Click += (_, _) => DayOffChosen?.Invoke(chosen);
            line.Children.Add(button);
        }

        return line;
    }

    private FrameworkElement PrimaryContent(string label, string keys)
    {
        var grid = new Grid { ColumnSpacing = CadenceSpace.S4 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var text = Block(SheetType.Button, label);
        text.Foreground = Theme.Brush(CadenceColor.Canvas);
        text.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(text, 0);
        grid.Children.Add(text);

        var cap = Block(SheetType.Key, keys);
        cap.Foreground = Theme.Brush(CadenceColor.Canvas);
        cap.VerticalAlignment = VerticalAlignment.Center;
        var capSurface = new Border
        {
            Height = CadenceSize.Ticket,
            CornerRadius = new CornerRadius(CadenceRadius.Small),
            Padding = new Thickness(CadenceSpace.S6, 0, CadenceSpace.S6, 0),
            Background = Theme.Tint(CadenceColor.Canvas, 0.22),
            Child = cap,
        };
        Grid.SetColumn(capSurface, 1);
        grid.Children.Add(capSurface);

        return grid;
    }

    private Button Small(string label)
    {
        var text = Block(SheetType.Small, label);
        text.Foreground = Theme.Brush(CadenceColor.Ink2);
        text.VerticalAlignment = VerticalAlignment.Center;

        var button = new Button
        {
            Height = CadenceSize.Chip,
            Padding = new Thickness(CadenceSpace.S8, 0, CadenceSpace.S8, 0),
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(CadenceRadius.Small),
            Content = text,
        };
        // A TextBlock is not a string: the platform will not name the button from it.
        AutomationProperties.SetName(button, label);
        return button;
    }

    private static TextBlock Block(TypeToken token, string text) => CadenceTypeface.Current.Block(token, text);
}
