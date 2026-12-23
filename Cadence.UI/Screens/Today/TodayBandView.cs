using Cadence.Contracts;
using Cadence.DesignSystem;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Today;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Cadence.UI.Screens.Today;

/// <summary>
/// The rhythm band (the Mac's <c>TodayBandView</c>): one dot per counted workday, the usual range as a bracket, ticks where the
/// numbers are, today's own mark, and the legend underneath.
///
/// Every value comes from the core's <see cref="TodayBandDto"/>; the vertical scale is <see cref="BandScale"/>, which is tested
/// on its own. This draws into a canvas and re-draws when the hero changes width, because a band that only fits one width is not
/// a band.
/// </summary>
public sealed class TodayBandView : Canvas
{
    private readonly TodayBandDto _band;
    private readonly BandScale _scale;
    private readonly ColorWorld _world;

    public TodayBandView(TodayBandDto band, ColorWorld? world = null)
    {
        ArgumentNullException.ThrowIfNull(band);
        _band = band;
        _world = world ?? ColorWorld.Forest;
        _scale = new BandScale(band);
        Height = BandScale.Height;
        SizeChanged += (_, _) => Draw();
        AutomationProperties.SetName(this, band.Voice);
    }

    private void Draw()
    {
        Children.Clear();
        var width = ActualWidth;
        if (width <= 0) return;

        // The band clips itself. A Canvas does not clip its children, which is how a point below the floor ended up drawn in the
        // empty space under the band: the floor clamp keeps it in, and this makes "outside the band" impossible rather than
        // unlikely.
        Clip = new RectangleGeometry { Rect = new Windows.Foundation.Rect(0, 0, width, BandScale.Height) };

        var ink = CadenceTheme.Current.Brush(CadenceColor.Ink3);
        var strong = CadenceTheme.Current.Brush(CadenceColor.Ink);

        // The floor line is gone with the gridlines, and for the same reason: the Mac draws neither. The pending ring still rests on
        // the floor's own height, which is arithmetic rather than a drawn line.
        var floor = _scale.Y(_scale.Range.Bottom);

        // The usual range as it stood on each date: high to median in one tone, median to low in the other, and the whole shape
        // stroked when contrast is increased - the Mac's ribbon (TodayBandView.swift:114-137), which the port did not draw at all.
        if (BandRibbon.Bands(_band) is { } bands)
        {
            // The Mac's edgeX (TodayBandView.swift:106-107): the first date and today run to the band's own edges, and every date
            // between them sits at its slot's centre. The count is every point, today included, not the ribbon's run.
            var ribbonSlots = _band.History.Count + 1;
            double EdgeX(int index) => index == 0 ? 0 : index == ribbonSlots - 1 ? width : (index + 0.5) / ribbonSlots * width;

            AddRibbon(bands.High, EdgeX, _scale, _world.A);
            AddRibbon(bands.Low, EdgeX, _scale, _world.B);

            if (CadenceTheme.Current.IncreaseContrast)
            {
                // Section 6.7: under Increase Contrast the band gains an edge, on the outer shape rather than on each half.
                var outer = new Polygon
                {
                    Stroke = CadenceTheme.Current.Brush(CadenceColor.Ink),
                    StrokeThickness = ChartEdge,
                    Opacity = ChartEdgeOpacity,
                    Fill = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                };
                foreach (var step in bands.High) outer.Points.Add(new Windows.Foundation.Point(EdgeX(step.Index), _scale.Y(step.Upper)));
                for (var index = bands.Low.Count - 1; index >= 0; index--)
                {
                    var step = bands.Low[index];
                    outer.Points.Add(new Windows.Foundation.Point(EdgeX(step.Index), _scale.Y(step.Lower)));
                }
                Children.Add(outer);
            }
        }

        // The band's layers, in the one order this view draws them, stated here rather than corrected three times:
        // the ribbon first, because it is the ground the marks sit on; the ticks second, because a number that a solid
        // fill can cover has to be painted after that fill; the dots last, because they are the marks the ribbon exists to
        // be read against. Each of the three was invisible on a picture that passed at some point today, and each time the
        // cause was this order rather than the drawing.
        // The ticks' numbers, only where the band's own range can show them, and no line with them: the Mac draws none
        // (TodayBandView.swift:65-83), and the full-width line this view used to add was the port's own invention - it was also
        // the first thing a solid ribbon made disappear.
        foreach (var tick in BandScale.Ticks)
        {
            if (!_scale.ShowsTick(tick)) continue;
            var y = _scale.Y(tick);
            var label = new TextBlock { Text = tick.ToString(System.Globalization.CultureInfo.InvariantCulture) };
            label.FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(Face.Mono));
            label.FontSize = CadenceType.Comparison.Size;
            label.Foreground = ink;
            SetLeft(label, 0);
            SetTop(label, Math.Max(0, y - label.FontSize - 2));
            Children.Add(label);
        }

        // The history's dots, drawn after the ribbon because the Mac draws them after it (TodayBandView.swift:152-164 follows the
        // ribbon at :131-132). They were drawn first here, so making the ribbon solid painted over every one of them - 179 dark pixels
        // in the strip became 890 of ribbon and the marks were gone. Order is the drawing.
        var slots = BandScale.Slots(_band);
        for (var i = 0; i < _band.History.Count; i++)
        {
            var point = _band.History[i];
            AddDot(BandScale.X(i, slots, width), _scale.Y(point.Items), filled: point.Inside, strong, ink);
        }

        // Today: filled when it has a count, a hollow ring when nothing is logged yet, so a day in progress never reads as zero.
        // The pending ring rests on that floor line, its own bottom edge on it, so it sits in the band instead of hanging below
        // whatever was drawn last.
        var last = BandScale.X(slots - 1, slots, width);
        if (_band.Today is { } today) AddDot(last, _scale.Y(today), filled: true, strong, ink);
        else AddDot(last, floor - (DotSize / 2), filled: false, strong, ink);

        // The usual range as a bracket at the trailing edge, from the low to the high of the usual day.
        var top = _scale.Y(_band.UsualHigh);
        var bottom = _scale.Y(_band.UsualLow);
        var bracket = new Rectangle
        {
            Width = 2,
            Height = Math.Max(2, bottom - top),
            Fill = ink,
            Opacity = 0.5,
        };
        SetLeft(bracket, width - 2);
        SetTop(bracket, top);
        Children.Add(bracket);
    }

    /// <summary>The edge's width and strength under Increase Contrast, from the Mac's chart metrics (ChartSupport.swift:122-123).</summary>
    private const double ChartEdge = 1;
    private const double ChartEdgeOpacity = 0.6;

    /// <summary>One band of the ribbon: its upper edge left to right, then its lower edge back again.</summary>
    private void AddRibbon(IReadOnlyList<BandRibbon.Step> steps, Func<int, double> edgeX, BandScale scale, ColorToken tone)
    {
        var polygon = new Polygon
        {
            // Solid, as the Mac fills it (TodayBandView.swift:131-132): the world's two tones are already a step off the hero's ground,
            // so a tint here made the ribbon invisible on the sheet that was meant to prove it.
            Fill = CadenceTheme.Current.Brush(tone),
            Stroke = null,
        };
        foreach (var step in steps) polygon.Points.Add(new Windows.Foundation.Point(edgeX(step.Index), scale.Y(step.Upper)));
        for (var index = steps.Count - 1; index >= 0; index--)
        {
            polygon.Points.Add(new Windows.Foundation.Point(edgeX(steps[index].Index), scale.Y(steps[index].Lower)));
        }
        Children.Add(polygon);
    }

    /// <summary>A dot's diameter: what the band keeps clear at each end, and what the pending ring rests on the floor by.</summary>
    private const double DotSize = 7;

    private void AddDot(double x, double y, bool filled, Brush strong, Brush ink)
    {
        const double size = DotSize;
        var dot = new Ellipse
        {
            Width = size,
            Height = size,
            Fill = filled ? strong : null,
            Stroke = ink,
            StrokeThickness = filled ? 0 : 1.5,
        };
        SetLeft(dot, x - (size / 2));
        SetTop(dot, y - (size / 2));
        Children.Add(dot);
    }
}
