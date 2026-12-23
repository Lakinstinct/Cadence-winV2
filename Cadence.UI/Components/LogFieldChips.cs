using Cadence.Contracts;
using Cadence.DesignSystem.Capture;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Layout;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Cadence.UI.Screens.Log;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Cadence.UI.Components;

/// <summary>
/// The two chips a log field draws inside itself once it has words: the kind the line will save as, which opens a menu, and the
/// link the line carries, which is information only. One control for both fields - the panel's and Today's - because the Mac has
/// one pair (<c>LogFieldParts.swift:46-108</c>, used at <c>PanelView.swift:355-360</c> and <c>TodayControls.swift:352-353</c>), and
/// two copies of a chip that must agree about a kind is how they stop agreeing.
/// </summary>
public static class LogFieldChips
{
    /// <summary>
    /// The chips for a parsed line, in the Mac's order: the kind first, then the link. Empty when nothing has been read yet, which
    /// is an empty field and is drawn as it was. The kind's words are the core's own answer - the same adapter the capture bar and
    /// the CLI read - so the field cannot name a kind the entry will not save as; a picked kind replaces them, and its dot comes
    /// from the same family map the parser's chip carries.
    /// </summary>
    public static IReadOnlyList<FrameworkElement> Build(
        CaptureParseDto? parse, EntryKind? picked, bool discreet, Action<EntryKind?> pick)
    {
        if (parse is null) return [];

        var kind = parse.Chips.FirstOrDefault(chip => chip.Type == CaptureChipType.Kind);
        var links = parse.Chips
            .Where(chip => chip.Type == CaptureChipType.Link)
            .Select(chip => chip.Value)
            .ToArray();

        var name = picked is { } chosen ? EntryWords.KindName(chosen) : kind?.Value ?? EntryWords.KindName(EntryKind.Note);
        var family = picked is { } chosenKind ? LogField.FamilyOf(chosenKind) : kind?.Family ?? Family.Presence;

        var chips = new List<FrameworkElement>
        {
            new LogKindChip(name, family, picked, pick),
        };

        if (LogField.LinkChip(links, discreet) is { } words) chips.Add(new LogLinkChip(words, discreet));
        return chips;
    }
}

/// <summary>
/// The kind a typed line will save as, in its work colour with its name, opening the kinds a person logs under their work kind
/// (the Mac's <c>LogKindChip</c>). A pick stays until the field is cleared; "Automatic" takes it back, and is offered only when
/// there is something to take back.
/// </summary>
public sealed class LogKindChip : Button
{
    private readonly Ellipse _dot = new();
    private readonly TextBlock _label = new();
    private readonly Border _capsule = new();
    private readonly Family _family;
    private readonly EntryKind? _picked;
    private bool _hover;

    public LogKindChip(string name, Family family, EntryKind? picked, Action<EntryKind?> pick)
    {
        _family = family;
        _picked = picked;

        Height = CadenceSize.Chip;
        Padding = new Thickness(0);
        BorderThickness = new Thickness(0);
        CornerRadius = new CornerRadius(CadenceSize.Chip / 2);
        UseSystemFocusVisuals = false;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Center;

        var token = CadenceType.Label;
        _label.Text = name;
        _label.FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(token.Face));
        _label.FontSize = token.Size;
        _label.FontWeight = CadenceTypeface.Current.WeightFor(token.Weight);
        _label.CharacterSpacing = token.TrackingInThousandths;
        _label.LineHeight = token.LineHeight;
        _label.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _label.TextWrapping = TextWrapping.NoWrap;
        _label.VerticalAlignment = VerticalAlignment.Center;

        _dot.Width = TodayGeometry.FamilyDot;
        _dot.Height = TodayGeometry.FamilyDot;
        _dot.VerticalAlignment = VerticalAlignment.Center;
        AutomationProperties.SetAccessibilityView(_dot, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = CadenceSpace.S6,
            VerticalAlignment = VerticalAlignment.Center,
        };
        row.Children.Add(_dot);
        row.Children.Add(_label);

        _capsule.CornerRadius = new CornerRadius(CadenceSize.Chip / 2);
        _capsule.Padding = new Thickness(CadenceSpace.S8, 0, CadenceSpace.S8, 0);
        _capsule.Child = row;
        Content = _capsule;

        // The name is the whole visible chip, not the word alone: "Review" beside a dot tells a screen reader nothing about what
        // pressing it does, and the Mac's own voice is the sentence this carries.
        AutomationProperties.SetName(this, LogField.KindVoice(name));

        var menu = new MenuFlyout();
        if (picked is not null)
        {
            var automatic = new MenuFlyoutItem { Text = LogField.Automatic };
            automatic.Click += (_, _) => pick(null);
            menu.Items.Add(automatic);
            menu.Items.Add(new MenuFlyoutSeparator());
        }

        var first = true;
        foreach (var group in LogField.KindsByFamily)
        {
            // The Mac draws each family under its own heading. A WinUI menu has no heading to draw, so a rule stands between the
            // families and every item carries its family's dot: the grouping is still visible, and the words are unchanged.
            if (!first) menu.Items.Add(new MenuFlyoutSeparator());
            first = false;

            foreach (var kind in group.Kinds)
            {
                var item = new ToggleMenuFlyoutItem
                {
                    Text = EntryWords.KindName(kind),
                    IsChecked = picked == kind,
                };
                item.Click += (_, _) => pick(kind);
                AutomationProperties.SetName(item, $"{EntryWords.KindName(kind)}, {EntryWords.FamilyName(group.Family)}");
                menu.Items.Add(item);
            }
        }

        Flyout = menu;

        PointerEntered += (_, _) => { _hover = true; Paint(); };
        PointerExited += (_, _) => { _hover = false; Paint(); };
        GotFocus += (_, _) => Paint();
        LostFocus += (_, _) => Paint();
        Paint();
    }

    /// <summary>The chip's visible word: "Review", "PR opened", "Note".</summary>
    public string Label => _label.Text;

    /// <summary>The dot's family, which is the chip's colour.</summary>
    public Family Family => _family;

    /// <summary>Whether a kind was picked, which is the one case the menu offers Automatic.</summary>
    public bool Picked => _picked is not null;

    /// <summary>Repaints after a theme change.</summary>
    public void Refresh() => Paint();

    private void Paint()
    {
        var theme = CadenceTheme.Current;
        // The Mac's FieldChipLook: a capsule on the ink colour at the field's own tint, label type, ink-2 words that go to ink
        // under the pointer, and the focus ring only while focused.
        var fill = CadenceColor.Ink;
        Resources["ButtonBackground"] = theme.Tint(fill, TodayGeometry.FieldButtonTint);
        Resources["ButtonBackgroundPointerOver"] = theme.Tint(fill, TodayGeometry.FieldButtonTint);
        Resources["ButtonBackgroundPressed"] = theme.Tint(fill, TodayGeometry.FieldButtonTint);
        Resources["ButtonBorderBrush"] = theme.Brush(CadenceColor.Canvas);
        Resources["ButtonBorderBrushPointerOver"] = theme.Brush(CadenceColor.Canvas);
        Resources["ButtonBorderBrushPressed"] = theme.Brush(CadenceColor.Canvas);
        Background = theme.Tint(fill, TodayGeometry.FieldButtonTint);
        _capsule.Background = theme.Tint(fill, TodayGeometry.FieldButtonTint);
        _label.Foreground = theme.Brush(_hover ? CadenceColor.Ink : CadenceColor.Ink2);
        _dot.Fill = theme.Brush(CadenceColor.Family((WorkFamily)Enum.Parse(typeof(WorkFamily), _family.ToString())));
        _capsule.BorderThickness = new Thickness(FocusState == FocusState.Unfocused ? 0 : 2);
        _capsule.BorderBrush = theme.Brush(CadenceColor.Focus);
    }
}

/// <summary>
/// The link a typed line carries, named: "PR #88", "PR #88 +1", or just "Link" in discreet mode. Information only - the Mac's
/// <c>LogLinkChip</c> - so it is a capsule and not a button, and it never takes a click.
/// </summary>
public sealed class LogLinkChip : Grid
{
    private readonly TextBlock _label = new();
    private readonly FontIcon _glyph = new();
    private readonly StackPanel _row = new();
    private readonly Border _capsule = new();

    public LogLinkChip(string words, bool discreet)
    {
        Height = CadenceSize.Chip;
        VerticalAlignment = VerticalAlignment.Center;
        IsHitTestVisible = false;

        var token = CadenceType.Label;
        _label.Text = words;
        _label.FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(token.Face));
        _label.FontSize = token.Size;
        _label.FontWeight = CadenceTypeface.Current.WeightFor(token.Weight);
        _label.CharacterSpacing = token.TrackingInThousandths;
        _label.LineHeight = token.LineHeight;
        _label.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _label.TextWrapping = TextWrapping.NoWrap;
        _label.VerticalAlignment = VerticalAlignment.Center;

        _glyph.Glyph = "\uE71B";
        _glyph.FontSize = CadenceIcon.Small - CadenceSpace.S2;
        _glyph.VerticalAlignment = VerticalAlignment.Center;
        AutomationProperties.SetAccessibilityView(_glyph, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);

        _row.Orientation = Orientation.Horizontal;
        _row.Spacing = CadenceSpace.S4;
        _row.VerticalAlignment = VerticalAlignment.Center;
        _row.Children.Add(_glyph);
        _row.Children.Add(_label);

        _capsule.CornerRadius = new CornerRadius(CadenceSize.Chip / 2);
        _capsule.Padding = new Thickness(CadenceSpace.S8, 0, CadenceSpace.S8, 0);
        _capsule.BorderThickness = new Thickness(0);
        _capsule.Child = _row;
        Children.Add(_capsule);

        // One name for the pair, not the glyph and then the words: the Mac makes the chip a single element for VoiceOver.
        AutomationProperties.SetName(this, LogField.LinkVoice(words, discreet));
        Paint();
    }

    /// <summary>The chip's visible words: "PR #88", "PR #88 +1", "Link".</summary>
    public string Label => _label.Text;

    /// <summary>Repaints after a theme change.</summary>
    public void Refresh() => Paint();

    private void Paint()
    {
        var theme = CadenceTheme.Current;
        _capsule.Background = theme.Tint(CadenceColor.Ink, TodayGeometry.FieldButtonTint);
        _label.Foreground = theme.Brush(CadenceColor.Ink2);
        _glyph.Foreground = theme.Brush(CadenceColor.Ink2);
    }
}
