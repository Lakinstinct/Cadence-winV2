// Port of Sources/CadenceUI/Insights/InsightsView.swift at b720f224: the private Skeleton struct at line 415 and the
// InsightsMetrics constants it reads (chapterMinHeight = s48*4 + s24, padding = s24).
//
// Three chapter-shaped cards of grey lines where the chapters will be, for a read past 100 ms. They hold still: the Mac
// does not animate them, so neither does this. The card is announced as "Loading Insights" as one element, so a screen
// reader says that once instead of reading three unlabelled groups.

using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Cadence.UI.Screens.Insights;

/// <summary>Lines where the chapters will be, for a read that has taken longer than 100 ms.</summary>
public sealed class InsightsSkeleton : StackPanel
{
    /// <summary>The Mac's InsightsMetrics.chapterMinHeight: four 48-point steps and a 24.</summary>
    public const double ChapterMinHeight = (CadenceSpace.S48 * 4) + CadenceSpace.S24;

    /// <summary>The Mac's InsightsMetrics.padding.</summary>
    public const double ChapterPadding = CadenceSpace.S24;

    public InsightsSkeleton()
    {
        Orientation = Orientation.Vertical;
        Spacing = CadenceSpace.S12;
        AutomationProperties.SetName(this, "Loading Insights");

        for (var chapter = 0; chapter < 3; chapter++)
        {
            var lines = new StackPanel { Orientation = Orientation.Vertical, Spacing = CadenceSpace.S12 };
            lines.Children.Add(Line(CadenceSpace.S48 + CadenceSpace.S32, CadenceSize.LabelSlot));
            lines.Children.Add(Line(CadenceSpace.S48 * 3, CadenceSize.NumberSlot));
            lines.Children.Add(Line(CadenceSpace.S48 * 6, CadenceSize.SentenceSlot));

            var card = new CadenceSurface
            {
                Kind = SurfaceKind.Card,
                InnerPadding = new Thickness(ChapterPadding),
                Inner = lines,
                MinHeight = ChapterMinHeight,
                VerticalAlignment = VerticalAlignment.Top,
            };
            Children.Add(card);
        }
    }

    private static Rectangle Line(double width, double height) => new()
    {
        Width = width,
        Height = height,
        RadiusX = CadenceRadius.Small,
        RadiusY = CadenceRadius.Small,
        Fill = CadenceTheme.Current.Brush(CadenceColor.Track),
        HorizontalAlignment = HorizontalAlignment.Left,
    };
}

/// <summary>
/// Port of Sources/CadenceUI/Window/WindowRoot.swift at b720f224 (SectionPlaceholder, line 313): the title in the section
/// role and the Mac's sentence about not finding the work log, said in a section that has no model to draw.
/// </summary>
public sealed class SectionPlaceholder : StackPanel
{
    public SectionPlaceholder(string title)
    {
        Orientation = Orientation.Vertical;
        Spacing = CadenceSpace.S4;
        HorizontalAlignment = HorizontalAlignment.Stretch;

        var head = CadenceTypeface.Current.Block(Cadence.DesignSystem.Type.CadenceType.Section, title);
        head.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink);
        var line = CadenceTypeface.Current.Block(
            Cadence.DesignSystem.Type.CadenceType.Sentence,
            "Cadence could not find where it keeps your work log. Quit Cadence and open it again to try once more.");
        line.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink2);
        line.TextWrapping = TextWrapping.Wrap;
        Children.Add(head);
        Children.Add(line);
        AutomationProperties.SetName(this, title);
    }
}
