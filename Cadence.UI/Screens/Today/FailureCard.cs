// Port of Sources/CadenceUI/Window/Today/TodayCards.swift's FailureCard at b720f224: what happened, what is safe and what to
// do, with one primary action (docs/SPEC.md 4.6). The words are FailureCopy's, the paddings are TodayGeometry's, and the two
// buttons are the design system's own: nothing here decides anything.

using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Today;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.Today;

/// <summary>
/// The failure card: a label, a title, a body and two buttons, the primary on the right where the Mac puts it. The quiet
/// button is the second action and the capsule is the first, which is the Mac's order, not the eye's.
/// </summary>
public sealed class FailureCard : CadenceSurface
{
    public FailureCard(FailureCopy copy, Action<FailureAction>? perform = null)
    {
        ArgumentNullException.ThrowIfNull(copy);
        var act = perform ?? (_ => { });

        Kind = SurfaceKind.Card;
        InnerPadding = new Thickness(TodayGeometry.FailurePaddingH, TodayGeometry.FailurePaddingV,
            TodayGeometry.FailurePaddingH, TodayGeometry.FailurePaddingV);

        var column = new StackPanel { Spacing = 0 };

        var label = CadenceTypeface.Current.Block(CadenceType.Label, copy.Label);
        label.Foreground = CadenceTheme.Current.Brush(copy.Tone == FailureTone.Stop ? CadenceColor.Warn : CadenceColor.Ink3);
        label.Height = CadenceSize.LabelSlot;
        label.TextWrapping = TextWrapping.NoWrap;
        column.Children.Add(label);

        var title = CadenceTypeface.Current.Block(CadenceType.Claim, copy.Title);
        title.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink);
        title.TextWrapping = TextWrapping.Wrap;
        title.Margin = new Thickness(0, CadenceSpace.S4, 0, CadenceSpace.S4);
        column.Children.Add(title);

        var body = CadenceTypeface.Current.Block(CadenceType.Body, copy.Body);
        body.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink2);
        body.TextWrapping = TextWrapping.Wrap;
        body.Margin = new Thickness(0, 0, 0, CadenceSpace.S12);
        column.Children.Add(body);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = CadenceSpace.S8,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        var second = new CadenceButton { Kind = ButtonKind.Quiet, Label = FailureCopy.ActionTitle(copy.Secondary) };
        second.Click += (_, _) => act(copy.Secondary);
        var first = new CadenceButton { Kind = ButtonKind.Primary, Label = FailureCopy.ActionTitle(copy.Primary) };
        first.Click += (_, _) => act(copy.Primary);
        buttons.Children.Add(second);
        buttons.Children.Add(first);
        column.Children.Add(buttons);

        Inner = column;

        AutomationProperties.SetName(this, $"{copy.Title} {copy.Body}");
    }
}
