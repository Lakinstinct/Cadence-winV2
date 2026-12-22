// Port of Sources/CadenceUI/Log/LogParts.swift at b720f224 (ListEmptyState, lines 345-371).
//
// The Mac's empty state is not a centred sentence: an art slot, a title in the empty-title role, a line in body that says
// what would appear here, and an action slot, on an 8-point stack with 40 vertical and 12 horizontal padding. The title
// carries the header trait so a screen reader announces the list as empty rather than reading a stray line.

using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Cadence.UI.Screens.Log;

/// <summary>What a list says when it has nothing to show: an optional mark, what happened, what would appear, and a way on.</summary>
public sealed class ListEmptyState : StackPanel
{
    public ListEmptyState(string title, string line, UIElement? art = null, UIElement? action = null, TypeToken? titleToken = null)
    {
        Orientation = Orientation.Vertical;
        Spacing = CadenceSpace.S8;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Padding = new Thickness(CadenceSpace.S12, CadenceSpace.S40, CadenceSpace.S12, CadenceSpace.S40);

        if (art is not null) Children.Add(art);

        var titleBlock = Block(title, titleToken ?? CadenceType.Claim, CadenceColor.Ink);
        titleBlock.HorizontalAlignment = HorizontalAlignment.Center;
        // The header trait: an empty list announces itself instead of reading as a stray sentence.
        AutomationProperties.SetHeadingLevel(titleBlock, AutomationHeadingLevel.Level2);
        Children.Add(titleBlock);

        var lineBlock = Block(line, CadenceType.Body, CadenceColor.Ink2);
        lineBlock.TextAlignment = TextAlignment.Center;
        lineBlock.HorizontalAlignment = HorizontalAlignment.Center;
        lineBlock.TextWrapping = TextWrapping.Wrap;
        Children.Add(lineBlock);

        if (action is not null)
        {
            if (action is FrameworkElement element) element.HorizontalAlignment = HorizontalAlignment.Center;
            Children.Add(action);
        }
    }

    private static TextBlock Block(string value, TypeToken token, ColorToken colour)
    {
        return new TextBlock
        {
            Text = value,
            FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(token.Face)),
            FontSize = token.Size,
            FontWeight = CadenceTypeface.Current.WeightFor(token.Weight),
            CharacterSpacing = token.TrackingInThousandths,
            LineHeight = token.LineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            Foreground = CadenceTheme.Current.Brush(colour),
        };
    }
}
