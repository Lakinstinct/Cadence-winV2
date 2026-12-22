using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Settings;
using Cadence.DesignSystem.Sheets;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.Settings;

/// <summary>
/// The source sheet (the Mac's <c>SourceSheet</c>): approving shows exactly what will run, every argument and every setting,
/// and details shows the same text with Run now. Nothing here decides whether the command is right; it shows the command
/// the core would run and raises the one action the row offered.
/// </summary>
public sealed class SourceSheetView : UserControl
{
    private readonly SettingsSourceRowData _row;
    private readonly Button _primary;

    public SourceSheetView(SettingsSourceRowData row)
    {
        ArgumentNullException.ThrowIfNull(row);
        _row = row;

        var frame = new StackPanel { Spacing = 0 };

        var title = Block(CadenceType.Section, row.Action == SourceAction.Approve ? $"Approve {row.Title}?" : row.Title);
        title.Margin = new Thickness(0, 0, 0, CadenceSpace.S8);
        AutomationProperties.SetHeadingLevel(title, AutomationHeadingLevel.Level2);
        frame.Children.Add(title);

        var sentence = Block(CadenceType.Body, Sentence(row));
        sentence.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink2);
        sentence.Margin = new Thickness(0, 0, 0, CadenceSpace.S12);
        frame.Children.Add(sentence);

        if (row.Level == CollectorState.Invalid)
        {
            frame.Children.Add(Strip($"This source cannot run: {row.State}"));
        }
        else if (row.Command.Length > 0)
        {
            frame.Children.Add(Code(row.Command));
        }

        var environment = Cadence.DesignSystem.Settings.SourcePane.EnvironmentLine(row.EnvKeys);
        if (environment.Length > 0)
        {
            var keys = Code(environment);
            keys.Margin = new Thickness(0, CadenceSpace.S8, 0, 0);
            frame.Children.Add(keys);
        }

        if (row.Reads.Length > 0)
        {
            var reads = Block(CadenceType.SettingsState, row.Reads);
            reads.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);
            reads.Margin = new Thickness(0, CadenceSpace.S12, 0, 0);
            frame.Children.Add(reads);
        }

        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = CadenceSpace.S8,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, CadenceSpace.S16, 0, 0),
        };

        var cancel = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Cancel", Height = CadenceSize.ControlSecondary };
        cancel.Click += (_, _) => Cancelled?.Invoke();
        footer.Children.Add(cancel);

        _primary = new CadenceButton
        {
            Kind = ButtonKind.Primary,
            Label = row.Action == SourceAction.Approve ? "Approve this command" : "Run now",
            Height = CadenceSize.ControlSecondary,
        };
        _primary.Click += (_, _) => Raise();
        // Details on a source that is off or invalid offers nothing to do but close.
        _primary.Visibility = row.Action == SourceAction.Details ? Visibility.Collapsed : Visibility.Visible;
        footer.Children.Add(_primary);
        frame.Children.Add(footer);

        Content = new Border
        {
            Width = SheetLayout.Width,
            CornerRadius = new CornerRadius(SheetLayout.Radius),
            Background = CadenceTheme.Current.ReduceTransparency
                ? CadenceTheme.Current.Brush(CadenceColor.Panel)
                : CadenceTheme.Current.Brush(CadenceColor.Card),
            Padding = new Thickness(SheetLayout.Padding),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Child = frame,
        };
    }

    /// <summary>The command was approved.</summary>
    public event Action? Approved;

    /// <summary>Run now was pressed.</summary>
    public event Action? RunNow;

    /// <summary>The sheet was dismissed and nothing was asked for.</summary>
    public event Action? Cancelled;

    /// <summary>What Ctrl+Enter does: the sheet's own action, or nothing when it offers none.</summary>
    public void Primary()
    {
        if (_primary.Visibility == Visibility.Visible) Raise();
    }

    private void Raise()
    {
        if (_row.Action == SourceAction.Approve) Approved?.Invoke();
        else RunNow?.Invoke();
    }

    private static string Sentence(SettingsSourceRowData row) => row.Level switch
    {
        CollectorState.NeedsApproval =>
            "This is exactly what will run, every argument and every setting. It runs only after you approve, and asks again if it changes.",
        CollectorState.Off => "This source is off in config.json, so it does not run.",
        CollectorState.Invalid => "Fix this source in config.json, and it will ask for approval here.",
        _ => $"{row.State}. This is exactly what runs, as you approved it.",
    };

    private static Border Code(string command)
    {
        var text = Block(CadenceType.SettingsCode, command);
        text.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink2);
        text.TextWrapping = TextWrapping.Wrap;
        text.IsTextSelectionEnabled = true;

        return new Border
        {
            CornerRadius = new CornerRadius(CadenceRadius.Small),
            Background = CadenceTheme.Current.Brush(CadenceColor.Track),
            Padding = new Thickness(CadenceSpace.S12),
            Child = new ScrollViewer { Content = text, MaxHeight = CadenceSpace.S48 * 5, VerticalScrollBarVisibility = ScrollBarVisibility.Auto },
        };
    }

    private static UIElement Strip(string text) => new Border
    {
        CornerRadius = new CornerRadius(CadenceRadius.Small),
        Background = CadenceTheme.Current.Brush(CadenceColor.Warn),
        Padding = new Thickness(CadenceSpace.S12, CadenceSpace.S8, CadenceSpace.S12, CadenceSpace.S8),
        Child = Block(CadenceType.SettingsState, text, CadenceColor.Canvas),
    };

    private static TextBlock Block(TypeToken token, string text, ColorToken? colour = null)
    {
        var block = CadenceTypeface.Current.Block(token, text);
        block.Foreground = CadenceTheme.Current.Brush(colour ?? CadenceColor.Ink);
        block.TextWrapping = TextWrapping.Wrap;
        return block;
    }
}
