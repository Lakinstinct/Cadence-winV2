using Cadence.Contracts;
using Cadence.DesignSystem;
using Cadence.DesignSystem.Capture;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;

namespace Cadence.UI.Screens.Capture;

/// <summary>
/// The floating capture bar's content (the Mac's <c>CaptureBarView</c>): one line to type, the chips the core's parser read
/// from it, and the line under the field that says what is missing or what went wrong.
///
/// The rules live in <see cref="CaptureBar"/>, which is tested without a window; this draws them and routes the keys. The
/// chips are never built here: each one is a <see cref="CaptureChipDto"/> from <c>entry.parse</c>, so the bar and the CLI
/// cannot disagree about what a line says.
///
/// What this does not do yet, said rather than implied: the kind chip does not cycle, and no chip opens for an inline edit.
/// The Mac has both; they are the next slice, and until then the chips read the line and nothing more.
/// </summary>
public sealed class CaptureBarView : UserControl
{
    private readonly TextBox _field;
    private readonly CadenceWrapPanel _chips = new() { HorizontalAlignment = HorizontalAlignment.Left };
    private readonly TextBlock _message;
    private readonly StackPanel _column = new() { Spacing = CadenceSpace.S8 };
    private IReadOnlyList<CaptureChipDto> _current = [];
    private int? _focused;

    public CaptureBarView()
    {
        _field = new TextBox
        {
            PlaceholderText = "Log something",
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(Face.Text)),
            FontSize = CadenceType.PanelField.Size,
            VerticalAlignment = VerticalAlignment.Center,
            AcceptsReturn = false,
        };
        _field.TextChanged += async (_, _) => await Parsed();
        _field.KeyDown += OnFieldKeyDown;
        AutomationProperties.SetName(_field, "Log something");

        _message = CadenceTypeface.Current.Block(CadenceType.Comparison, CaptureBar.EmptyMessage);
        _message.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);
        _message.TextWrapping = TextWrapping.Wrap;

        _column.Children.Add(_field);
        _column.Children.Add(_chips);
        _column.Children.Add(_message);

        Content = new CadenceSurface
        {
            Kind = SurfaceKind.Card,
            InnerPadding = new Thickness(CadenceSpace.S16),
            Inner = _column,
        };

        Loaded += (_, _) => FocusField();
    }

    /// <summary>Reads a line through the core's parser. The host owns the bridge call; the view owns the drawing.</summary>
    public Func<string, Task<CaptureParseDto?>>? Parse { get; set; }

    /// <summary>Saves the line. Returns null when it landed, or the words to show under the field when it did not.</summary>
    public Func<string, Task<string?>>? Save { get; set; }

    /// <summary>Raised when the bar should close: Escape, or a save that landed.</summary>
    public event Action? Closed;

    /// <summary>The line as it stands.</summary>
    public string Text => _field.Text;

    /// <summary>Sets the line, as reopening the bar with a kept draft does. The parser runs from the text change, as it does on typing.</summary>
    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _field.Text = text;
        _field.SelectionStart = text.Length;
    }

    /// <summary>Puts the bar in front of the person with the caret in the field.</summary>
    public void FocusField() => _field.Focus(FocusState.Programmatic);

    private async Task Parsed()
    {
        if (Parse is null) return;
        var answer = await Parse(_field.Text);
        _current = CaptureBar.Chips(answer?.Chips);
        DrawChips();
        ShowMessage(CaptureBar.Message(_field.Text, null));
    }

    private void DrawChips()
    {
        _chips.Children.Clear();
        foreach (var chip in _current)
        {
            var drawn = new CadenceChip { Text = ChipText(chip) };
            AutomationProperties.SetName(drawn, chip.Text);
            _chips.Children.Add(drawn);
        }
    }

    /// <summary>The chip's words: its own text, its value, and its quiet note when it has one.</summary>
    private static string ChipText(CaptureChipDto chip) =>
        chip.Detail is { Length: > 0 } detail ? $"{chip.Text} {chip.Value} {detail}" : $"{chip.Text} {chip.Value}";

    private async void OnFieldKeyDown(object sender, KeyRoutedEventArgs args)
    {
        switch (args.Key)
        {
            case VirtualKey.Enter:
                args.Handled = true;
                await SaveNow();
                break;
            case VirtualKey.Escape:
                args.Handled = true;
                Closed?.Invoke();
                break;
            case VirtualKey.Tab:
                // The ring is the model's, so the caret comes back to the field at either end.
                args.Handled = true;
                _focused = CaptureBar.Next(_focused, _current.Count, backward: false);
                _field.Focus(FocusState.Programmatic);
                break;
        }
    }

    private async Task SaveNow()
    {
        if (!CaptureBar.CanSave(_field.Text))
        {
            ShowMessage(CaptureBar.Message(_field.Text, null));
            return;
        }

        if (Save is null) return;
        var failure = await Save(_field.Text);
        if (failure is null)
        {
            Closed?.Invoke();
            return;
        }

        ShowMessage(CaptureBar.Message(_field.Text, failure));
    }

    private void ShowMessage(string? text)
    {
        _message.Text = text ?? string.Empty;
        _message.Visibility = text is null ? Visibility.Collapsed : Visibility.Visible;
        _message.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);
    }
}
