// Port of Sources/CadenceUI/Window/IssueBanner.swift at b720f224. Two views, both ported: IssueBanner and
// NotificationsOffBanner. Nothing here is designed: the text, the two type roles, the spacing, the radius and the buttons
// are the Swift file's, and the only changes are the ones SwiftUI made implicit and WinUI makes explicit.
//
// The one shape difference: SwiftUI aligns the row on first text baseline. WinUI has no baseline alignment between a text
// stack and a button, so the text column is top-aligned and the buttons are centred in the row. Recorded as a known
// deviation rather than hidden.

using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace Cadence.UI.Screens;

/// <summary>A write that did not land, said once at the top of the window. The next write that succeeds clears it.</summary>
public sealed class IssueBanner : Grid
{
    private readonly TextBlock _summary = new();
    private readonly TextBlock _detail = new();
    private readonly StackPanel _buttons = new() { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S12 };
    private readonly Border _ground = new();

    public IssueBanner(CadenceError issue, bool canCopy, Action copy, Action dismiss)
    {
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var text = new StackPanel { Orientation = Orientation.Vertical, Spacing = CadenceSpace.S2, VerticalAlignment = VerticalAlignment.Top };
        text.Children.Add(_summary);
        text.Children.Add(_detail);

        // "Not saved. Your text is kept." when the text can be copied back, otherwise the failure's own detail.
        _summary.Text = issue.Message.EndsWith('.') ? issue.Message : issue.Message + ".";
        _detail.Text = canCopy ? "Not saved. Your text is kept." : $"Not saved. {issue.Detail ?? ""}";
        _detail.MaxLines = 2;
        _detail.TextTrimming = TextTrimming.CharacterEllipsis;
        _detail.TextWrapping = TextWrapping.Wrap;

        if (canCopy)
        {
            var copyButton = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Copy my text" };
            copyButton.Click += (_, _) => copy();
            _buttons.Children.Add(copyButton);
        }
        var dismissButton = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Dismiss" };
        dismissButton.Click += (_, _) => dismiss();
        _buttons.Children.Add(dismissButton);
        _buttons.VerticalAlignment = VerticalAlignment.Center;

        SetColumn(text, 0);
        SetColumn(_buttons, 1);
        Children.Add(_ground);
        Children.Add(text);
        Children.Add(_buttons);

        _ground.Background = CadenceTheme.Current.Brush(CadenceColor.Card);
        _ground.CornerRadius = new CornerRadius(CadenceRadius.Tile);
        _ground.Padding = new Thickness(CadenceSpace.S12);
        SetColumnSpan(_ground, 2);
        Padding = new Thickness(CadenceSpace.S12, 0, CadenceSpace.S12, 0);

        ApplyType(_summary, CadenceType.Sentence, CadenceColor.Ink);
        ApplyType(_detail, CadenceType.Comparison, CadenceColor.Ink2);

        AutomationProperties.SetName(this, $"Not saved. {issue.Message}");
    }

    private static void ApplyType(TextBlock block, TypeToken token, ColorToken colour)
    {
        block.FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(token.Face));
        block.FontSize = token.Size;
        block.FontWeight = CadenceTypeface.Current.WeightFor(token.Weight);
        block.CharacterSpacing = token.TrackingInThousandths;
        block.LineHeight = token.LineHeight;
        block.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        block.Foreground = CadenceTheme.Current.Brush(colour);
        block.TextWrapping = TextWrapping.Wrap;
    }
}

/// <summary>
/// "Notifications are off": reminders cannot reach you, and the tray icon still shows a wrap-up. The words come from
/// <see cref="Cadence.DesignSystem.Notifications.NotificationsOffBanner"/>, so what it says is tested where it can be, and the second
/// line names this build's tray icon rather than the Mac's menu-bar mark.
/// </summary>
public sealed class NotificationsOffBanner : Grid
{
    private readonly TextBlock _summary = new();
    private readonly TextBlock _detail = new();
    private readonly StackPanel _buttons = new() { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S12 };
    private readonly Border _ground = new();

    public NotificationsOffBanner(Cadence.DesignSystem.Notifications.NotificationCapability capability, Action openSettings, Action dismiss)
    {
        ArgumentNullException.ThrowIfNull(capability);
        ArgumentNullException.ThrowIfNull(openSettings);
        ArgumentNullException.ThrowIfNull(dismiss);

        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var text = new StackPanel { Orientation = Orientation.Vertical, Spacing = CadenceSpace.S2, VerticalAlignment = VerticalAlignment.Top };
        _summary.Text = Cadence.DesignSystem.Notifications.NotificationsOffBanner.Summary;
        _detail.Text = Cadence.DesignSystem.Notifications.NotificationsOffBanner.Explain(capability);
        _detail.MaxLines = 2;
        _detail.TextTrimming = TextTrimming.CharacterEllipsis;
        text.Children.Add(_summary);
        text.Children.Add(_detail);

        var settings = new CadenceButton { Kind = ButtonKind.Quiet, Label = Cadence.DesignSystem.Notifications.NotificationsOffBanner.OpenSettings };
        settings.Click += (_, _) => openSettings();
        var notNow = new CadenceButton { Kind = ButtonKind.Quiet, Label = Cadence.DesignSystem.Notifications.NotificationsOffBanner.NotNow };
        notNow.Click += (_, _) => dismiss();
        _buttons.Children.Add(settings);
        _buttons.Children.Add(notNow);
        _buttons.VerticalAlignment = VerticalAlignment.Center;

        SetColumn(text, 0);
        SetColumn(_buttons, 1);
        Children.Add(_ground);
        Children.Add(text);
        Children.Add(_buttons);

        _ground.Background = CadenceTheme.Current.Brush(CadenceColor.Card);
        _ground.CornerRadius = new CornerRadius(CadenceRadius.Tile);
        _ground.Padding = new Thickness(CadenceSpace.S12);
        SetColumnSpan(_ground, 2);
        Padding = new Thickness(CadenceSpace.S12, 0, CadenceSpace.S12, 0);

        Apply(_summary, CadenceType.Sentence, CadenceColor.Ink);
        Apply(_detail, CadenceType.Comparison, CadenceColor.Ink2);
        AutomationProperties.SetName(this, Cadence.DesignSystem.Notifications.NotificationsOffBanner.Summary);
    }

    private static void Apply(TextBlock block, TypeToken token, ColorToken colour)
    {
        block.FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(token.Face));
        block.FontSize = token.Size;
        block.FontWeight = CadenceTypeface.Current.WeightFor(token.Weight);
        block.CharacterSpacing = token.TrackingInThousandths;
        block.LineHeight = token.LineHeight;
        block.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        block.Foreground = CadenceTheme.Current.Brush(colour);
        block.TextWrapping = TextWrapping.Wrap;
    }
}
