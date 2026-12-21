using Cadence.DesignSystem.Geometry;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace Cadence.UI.Components;

/// <summary>
/// A row of things that wraps onto a second line when it runs out of width, with the design's own gap between them.
///
/// WinUI has no wrapping panel in the box: <c>StackPanel</c> is one line, and <c>VariableSizedWrapGrid</c> forces every
/// child into a cell of one size, which is wrong for chips whose labels differ in length. So this is the smallest panel
/// that does the job, measured from the children's own desired sizes and arranged by the same arithmetic.
///
/// The Log's chip rows are the first user: six families and five origins do not fit in a detail column, and a chip that
/// is silently absent is worse than a second line.
/// </summary>
public sealed class CadenceWrapPanel : Panel
{
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing), typeof(double), typeof(CadenceWrapPanel),
        new PropertyMetadata(CadenceSpace.S8, (d, _) => ((CadenceWrapPanel)d).InvalidateMeasure()));

    /// <summary>The gap between items on a line, and between lines.</summary>
    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public static readonly DependencyProperty LineSpacingProperty = DependencyProperty.Register(
        nameof(LineSpacing), typeof(double), typeof(CadenceWrapPanel),
        new PropertyMetadata(CadenceSpace.S8, (d, _) => ((CadenceWrapPanel)d).InvalidateMeasure()));

    /// <summary>The gap between lines, when it should differ from the gap between items.</summary>
    public double LineSpacing
    {
        get => (double)GetValue(LineSpacingProperty);
        set => SetValue(LineSpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = availableSize.Width;
        var cursor = 0.0;
        var height = 0.0;
        var rowHeight = 0.0;
        var widest = 0.0;

        foreach (var child in Children)
        {
            child.Measure(new Size(width, double.PositiveInfinity));
            var size = child.DesiredSize;

            // A child wider than the line it is on still gets its own line rather than being clipped or moved forever.
            if (cursor > 0 && cursor + size.Width > width)
            {
                widest = Math.Max(widest, cursor - Spacing);
                height += rowHeight + LineSpacing;
                cursor = 0;
                rowHeight = 0;
            }

            cursor += size.Width + Spacing;
            rowHeight = Math.Max(rowHeight, size.Height);
        }

        if (cursor > 0) widest = Math.Max(widest, cursor - Spacing);
        var total = height + rowHeight;
        return new Size(double.IsInfinity(width) ? widest : Math.Min(widest, width), total);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var cursor = 0.0;
        var top = 0.0;
        var rowHeight = 0.0;

        foreach (var child in Children)
        {
            var size = child.DesiredSize;
            if (cursor > 0 && cursor + size.Width > finalSize.Width)
            {
                top += rowHeight + LineSpacing;
                cursor = 0;
                rowHeight = 0;
            }

            child.Arrange(new Rect(cursor, top, size.Width, size.Height));
            cursor += size.Width + Spacing;
            rowHeight = Math.Max(rowHeight, size.Height);
        }

        return finalSize;
    }
}
