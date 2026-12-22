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
/// What this does not do yet, said rather than implied: the kind chip does not cycle, no chip opens for an inline edit, and
/// the duplicate offer is not shown because the core does not send one (its contract always answers with none). The Mac has
/// all three; until then the chips read the line and nothing more.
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

    /// <summary>
    /// The last line logged today, for the up arrow. The host answers it, because the last entry is the store's business and
    /// the bar only knows what it was given.
    /// </summary>
    public Func<Task<string?>>? LastLine { get; set; }

    /// <summary>Takes back the entry the up arrow brought into the bar, once its new version is saved.</summary>
    public Func<Task>? DismissRecalled { get; set; }

    /// <summary>
    /// The kind the bar is opened for: a quick note starts as a note, a capture starts with none, so the parser reads the kind
    /// from the words. It is sent with the parse and with the save, so both agree about what the line is.
    /// </summary>
    public EntryKind? KindHint { get; set; }

    /// <summary>
    /// Whether discreet mode is on, which the up arrow respects: a title is never put back on screen. The host answers it,
    /// because discreet mode is a setting and not a property of this view.
    /// </summary>
    public Func<bool> Discreet { get; set; } = () => false;

    /// <summary>Whether the line in the field came back from the up arrow and still has to take the old one's place.</summary>
    private bool _recalled;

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
                // Ctrl+Enter saves and keeps the bar open for the next line, which is the Mac's rule for a run of captures.
                await SaveNow(CaptureBar.KeepsOpen(ControlDown()));
                break;
            case VirtualKey.Up:
                // Up on an empty field brings back the last line logged today, to change rather than retype.
                if (await Recall()) args.Handled = true;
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

    private async Task SaveNow(bool keepOpen)
    {
        if (!CaptureBar.CanSave(_field.Text))
        {
            ShowMessage(CaptureBar.Message(_field.Text, null));
            return;
        }

        if (Save is null) return;
        var line = _field.Text;
        var failure = await Save(line);
        if (failure is not null)
        {
            ShowMessage(CaptureBar.Message(_field.Text, failure));
            return;
        }

        // The line that came back from the up arrow has been replaced by its new version, so the old one goes.
        if (_recalled)
        {
            _recalled = false;
            if (DismissRecalled is not null) await DismissRecalled();
        }

        if (!keepOpen)
        {
            Closed?.Invoke();
            return;
        }

        // Kept open for the next line: the field empties, the chips go with it, and a quick-note session stays a note session.
        _field.Text = string.Empty;
        _current = [];
        DrawChips();
        ShowMessage(CaptureBar.Message(string.Empty, null));
        FocusField();
    }

    /// <summary>
    /// The up arrow: brings back the last line logged today, or does nothing when the field has words of its own, in discreet
    /// mode, or when there is nothing to bring back. Returns whether it acted, so the key is not swallowed for nothing.
    /// </summary>
    private async Task<bool> Recall()
    {
        if (LastLine is null) return false;
        var last = await LastLine();
        var line = CaptureBar.Recall(_field.Text, last, Discreet());
        if (line is null) return false;

        _recalled = true;
        SetText(line);
        return true;
    }

    /// <summary>Whether Ctrl is down, read from the keyboard state rather than guessed from the key.</summary>
    private static bool ControlDown() =>
        Microsoft.UI.Input.InputKeyboardSource
            .GetKeyStateForCurrentThread(VirtualKey.Control)
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

    private void ShowMessage(string? text)
    {
        _message.Text = text ?? string.Empty;
        _message.Visibility = text is null ? Visibility.Collapsed : Visibility.Visible;
        _message.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);
    }
}
