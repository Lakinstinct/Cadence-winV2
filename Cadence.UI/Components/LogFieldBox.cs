using Cadence.Contracts;
using Cadence.DesignSystem.Capture;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Cadence.UI.Components;

/// <summary>
/// One log field: the line, the parser's answer for it, and the two chips that answer draws (the Mac's field in the panel and on
/// Today, PanelView.swift:335-370 and TodayControls.swift:330-390).
///
/// The control owns the text, which is the point of it. <see cref="Text"/> is the only way to set a line, and it always parses: a
/// typed line, a pasted one, one restored from a draft and one a sheet sets all take the same path. Three surfaces had this fault in
/// one afternoon - the capture bar, then the panel, then Today - and each was fixed where it showed, by adding a parse call to the
/// caller. A caller that has to remember is the fault; here there is nothing to remember.
/// </summary>
public sealed class LogFieldBox : Grid
{
    private readonly TextBox _field;
    private readonly StackPanel _chips = new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = CadenceSpace.S6,
        VerticalAlignment = VerticalAlignment.Center,
    };

    private readonly StackPanel _trailing = new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = CadenceSpace.S6,
        VerticalAlignment = VerticalAlignment.Center,
    };

    private readonly LogFieldState _line;
    private FrameworkElement? _after;
    // True while Text is setting the field, so the change event it may raise does not ask the parser a second time.
    private bool _setting;

    public LogFieldBox(double fontSize, string accessKey, string placeholder)
    {
        ColumnSpacing = CadenceSpace.S6;
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _field = new TextBox
        {
            AccessKey = accessKey,
            PlaceholderText = placeholder,
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(Face.Text)),
            FontSize = fontSize,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _trailing.Children.Add(_chips);
        Children.Add(_field);
        SetColumn(_trailing, 1);
        Children.Add(_trailing);

        _line = new LogFieldState();
        // Typing and setting both go through the same call: the change event is a notification, not the rule.
        _field.TextChanged += (_, _) =>
        {
            if (_setting) return;
            _ = ReparseAsync();
        };
        _field.KeyDown += (_, args) =>
        {
            if (args.Key != Windows.System.VirtualKey.Enter) return;
            args.Handled = true;
            Submit();
        };
    }

    /// <summary>The parser this field asks. Setting it re-reads the current line, so a field wired after it was given one still draws.</summary>
    public Func<string, Task<CaptureParseDto?>>? Parse
    {
        get => _parse;
        set
        {
            _parse = value;
            _ = ReparseAsync();
        }
    }

    private Func<string, Task<CaptureParseDto?>>? _parse;

    /// <summary>Whether discreet mode is on, where a link is "Link" and never its name.</summary>
    public Func<bool> Discreet { get; set; } = () => false;

    /// <summary>The line. Setting it parses, whoever set it.</summary>
    public string Text
    {
        get => _field.Text;
        set
        {
            if (_field.Text == value) return;
            _setting = true;
            try
            {
                _field.Text = value;
            }
            finally
            {
                _setting = false;
            }

            // The set parses here, and not through the change event: a set that raises nothing - which is what a box not yet in the
            // tree does - would otherwise leave the chips empty, which is the fault this control exists to end.
            _ = ReparseAsync();
        }
    }

    /// <summary>The field's own placeholder, which the panel changes once a line has landed.</summary>
    public string Placeholder
    {
        get => _field.PlaceholderText;
        set => _field.PlaceholderText = value;
    }

    /// <summary>
    /// The element drawn after the chips: the panel's key hint, which the chips replace, or Today's Log button, which sits beside
    /// them. It is the host's, because what belongs at the end of the row is the host's business.
    /// </summary>
    public FrameworkElement? After
    {
        get => _after;
        set
        {
            if (_after is not null) _trailing.Children.Remove(_after);
            _after = value;
            if (_after is not null) _trailing.Children.Add(_after);
            Draw();
        }
    }

    /// <summary>Raised after the line changes, whoever changed it. A host that has a button beside the field listens to this.</summary>
    public event Action<string>? LineChanged;

    /// <summary>Raised when the line is submitted, with the kind picked on the chip if there is one.</summary>
    public event Action<string, EntryKind?>? Submitted;

    /// <summary>Submits the current line. A blank line submits nothing.</summary>
    public void Submit()
    {
        var text = _field.Text;
        if (string.IsNullOrWhiteSpace(text)) return;
        Submitted?.Invoke(text, _line.Picked);
    }

    /// <summary>Clears the line and the pick, which is what the Mac does once a line lands.</summary>
    public void Clear() => Text = string.Empty;

    /// <summary>Takes focus, which is what the panel does when it opens.</summary>
    public new bool Focus(FocusState state = FocusState.Programmatic) => _field.Focus(state);

    /// <summary>The kind picked on the chip, for a host that has to send it with the save.</summary>
    public EntryKind? Picked => _line.Picked;

    private async Task ReparseAsync()
    {
        _line.ParseWith(_parse);
        await _line.SetAsync(_field.Text);
        Draw();
        LineChanged?.Invoke(_field.Text);
    }

    /// <summary>Draws the chips the parser's answer makes, and the host's trailing element in the place they do not take.</summary>
    private void Draw()
    {
        _chips.Children.Clear();
        var chips = LogFieldChips.Build(_line.Answer, _line.Picked, Discreet(), picked =>
        {
            _line.Pick(picked);
            Draw();
        });

        foreach (var chip in chips) _chips.Children.Add(chip);

        // The hint is what the field gives up for the chips, so it is drawn only when they are not: the Mac's rule.
        if (_after is not null) _after.Visibility = chips.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }
}
