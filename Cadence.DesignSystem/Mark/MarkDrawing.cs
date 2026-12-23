using Cadence.DesignSystem.Colour;

namespace Cadence.DesignSystem.Mark;

/// <summary>
/// What a renderer needs to draw one frame of the mark, as numbers rather than as a picture. Both renderers read this:
/// the tray icon rasteriser and the on-screen overlay, so the two can never drift.
///
/// The water is a circle with a level, not a pre-built path: a renderer clips the circle at <see cref="Water.TopY"/>,
/// which is what the Mac does with its own clip. That keeps the arc maths out of the model and in the two places that
/// already know how to draw a circle.
/// </summary>
public sealed record MarkDrawing
{
    /// <summary>A filled circle clipped at a horizontal line.</summary>
    public sealed record Water(double CentreX, double CentreY, double Radius, double TopY, Rgba Colour, double Opacity);

    /// <summary>A stroked arc, in degrees clockwise from twelve o'clock, or a full ring when the range is the whole circle.</summary>
    public sealed record Ring(double CentreX, double CentreY, double Radius, double Width, Rgba Colour, double Opacity,
        double FromDegrees, double ToDegrees, IReadOnlyList<double>? Dash);

    /// <summary>A solid disc, with the cut that tells a late addition from a problem.</summary>
    public sealed record Disc(double CentreX, double CentreY, double Radius, Rgba Colour, MarkForm.SolidCut Cut);

    public Water? WaterPart { get; init; }
    public Ring? RingPart { get; init; }
    public IReadOnlyList<Ring> Accents { get; init; } = [];
    public IReadOnlyList<Disc> Discs { get; init; } = [];
    /// <summary>The centre dot, or the hollow ring, in the colour it is painted.</summary>
    public Ring? CentrePart { get; init; }
    /// <summary>How much of the water's brightness lift to apply, 1 for none.</summary>
    public double Lift { get; init; } = 1;
    /// <summary>How far the attention part has faded, 1 for not at all.</summary>
    public double BreathOpacity { get; init; } = 1;

    /// <summary>Which bar the mark is drawn on: it decides the palette and the ink.</summary>
    public sealed record BarStyle(Bar Bar, Rgba Ink);

    public static readonly BarStyle LightBar = new(Bar.Light, Rgba.FromHex("#121116"));
    public static readonly BarStyle DarkBar = new(Bar.Dark, Rgba.FromHex("#F7F5FB"));

    /// <summary>
    /// The bar the tray draws, from the one fact that chooses it (CORE-UI-028): a high-contrast theme gets the heavier bar,
    /// everything else the ordinary one. The choice lived inside the app's mark drawing, where nothing could check it; here it is
    /// a value, so the mapping is asserted and the only thing left for a desktop is the OS read that feeds it.
    /// </summary>
    public static BarStyle BarFor(bool highContrast) =>
        highContrast ? new BarStyle(Bar.LightMore, LightBar.Ink) : LightBar;

    /// <summary>
    /// The drawing for one form on one bar, at one moment. <paramref name="motion"/> supplies the level mid-rise, the seal
    /// progress and the breath phase, exactly as the Mac's MarkMotion does.
    /// </summary>
    public static MarkDrawing Of(MarkForm form, BarStyle bar, MarkMotionState? motion = null)
    {
        motion ??= MarkMotionState.Still;
        var increaseContrast = bar.Bar is Bar.LightMore or Bar.DarkMore;
        var breath = form.Attention ? motion.BreathOpacity : 1;
        var drawing = new MarkDrawing { BreathOpacity = breath };

        if (form.SolidDisc is { } solid)
        {
            var colour = solid.Hue.On(bar.Bar, increaseContrast);
            var scale = CadenceMarkTokens.SealScale + (1 - CadenceMarkTokens.SealScale) * motion.Seal;
            var opacity = CadenceMarkTokens.SealOpacity + (1 - CadenceMarkTokens.SealOpacity) * motion.Seal;
            return drawing with
            {
                Discs = [new Disc(CadenceMarkTokens.CentreX, CadenceMarkTokens.CentreY, CadenceMarkTokens.DiscRadius * scale, colour, solid.Cut)],
                BreathOpacity = opacity,
            };
        }

        if (form.WaterLevel is { } water)
        {
            var level = motion.RiseFrom is { } from ? from + (water.Level - from) * motion.Rise : water.Level;
            var topY = WaterTop(level);
            drawing = drawing with
            {
                WaterPart = new Water(
                    CadenceMarkTokens.CentreX, CadenceMarkTokens.CentreY, CadenceMarkTokens.WaterRadius, topY,
                    water.Hue.On(bar.Bar, increaseContrast), water.Softness * motion.RiseOpacity),
                Lift = motion.Lift,
            };
        }

        if (form.RingLine is { } ring)
        {
            var thick = ring.Kind == MarkForm.RingKind.Thick;
            var width = increaseContrast
                ? (thick ? CadenceMarkTokens.StrokeThickHighContrast : CadenceMarkTokens.StrokeHighContrast)
                : (thick ? CadenceMarkTokens.StrokeThick : CadenceMarkTokens.Stroke);
            var opacity = ring.Faint ? CadenceMarkTokens.Faint : 1;
            if (ring.Ink.IsInk)
            {
                opacity *= increaseContrast ? 1 : (motion.Hover ? CadenceMarkTokens.NeutralRingHover : CadenceMarkTokens.NeutralRing);
            }
            var colour = ring.Ink.IsInk ? bar.Ink : ring.Ink.Hue!.On(bar.Bar, increaseContrast);
            var (from, to) = ring.Kind switch
            {
                MarkForm.RingKind.OpenTop => CadenceMarkTokens.OpenTop,
                MarkForm.RingKind.Broken => CadenceMarkTokens.Broken,
                _ => (0.0, 360.0),
            };
            drawing = drawing with
            {
                RingPart = new Ring(
                    CadenceMarkTokens.CentreX, CadenceMarkTokens.CentreY, CadenceMarkTokens.RingRadius, width, colour, opacity, from, to,
                    ring.Kind switch
                    {
                        MarkForm.RingKind.Dashed => CadenceMarkTokens.Dash,
                        MarkForm.RingKind.Dotted => CadenceMarkTokens.Dots,
                        _ => null,
                    }),
            };
        }

        if (form.AccentArc is { } accent)
        {
            var colour = accent.Hue.On(bar.Bar, increaseContrast);
            var ranges = accent.Kind switch
            {
                MarkForm.AccentKind.Notch => [CadenceMarkTokens.Notch],
                MarkForm.AccentKind.Ears => [CadenceMarkTokens.EarLeft, CadenceMarkTokens.EarRight],
                MarkForm.AccentKind.Half or MarkForm.AccentKind.HalfDashed => [CadenceMarkTokens.Half],
                _ => Array.Empty<(double, double)>(),
            };
            var dash = accent.Kind == MarkForm.AccentKind.HalfDashed ? CadenceMarkTokens.Dash : null;
            drawing = drawing with
            {
                Accents = ranges.Select(r => new Ring(
                    CadenceMarkTokens.CentreX, CadenceMarkTokens.CentreY, CadenceMarkTokens.RingRadius,
                    CadenceMarkTokens.AccentStroke, colour, breath, r.Item1, r.Item2, dash)).ToList(),
            };
        }

        if (form.CentreMark is { } centre)
        {
            var colour = centre.Paint.IsInk ? bar.Ink : centre.Paint.Hue!.On(bar.Bar, increaseContrast);
            var dot = centre.Kind == MarkForm.CentreKind.Dot;
            drawing = drawing with
            {
                CentrePart = new Ring(
                    CadenceMarkTokens.CentreX, CadenceMarkTokens.CentreY,
                    dot ? CadenceMarkTokens.CentreDotRadius : CadenceMarkTokens.HollowCentreRadius,
                    dot ? CadenceMarkTokens.CentreDotRadius : CadenceMarkTokens.HollowCentreStroke,
                    colour, breath, 0, 360, null),
            };
        }

        return drawing;
    }

    /// <summary>Where the water's surface sits for a level, 0 at the bottom and 1 at the top.</summary>
    public static double WaterTop(double level)
    {
        var radius = CadenceMarkTokens.WaterRadius;
        var clamped = Math.Clamp(level, 0, 1);
        // With nothing resolved the water is a meniscus, so a water state never looks like a ring-only state.
        var height = clamped <= 0 ? CadenceMarkTokens.Meniscus : 2 * radius * clamped;
        return CadenceMarkTokens.CentreY + radius - height;
    }
}

/// <summary>One frame of the mark's motion, in the same terms the Mac's MarkMotion uses.</summary>
public sealed record MarkMotionState
{
    /// <summary>The level a tick rises from, or null when the water is still.</summary>
    public double? RiseFrom { get; init; }
    /// <summary>How far through the rise, 0 to 1.</summary>
    public double Rise { get; init; } = 1;
    /// <summary>How far the disc has closed, 0 to 1.</summary>
    public double Seal { get; init; } = 1;
    /// <summary>How far through one breath, or null when it holds still.</summary>
    public double? Breath { get; init; }
    public bool Hover { get; init; }

    public static readonly MarkMotionState Still = new();

    /// <summary>The water's opacity during a rise: it fades in as it climbs.</summary>
    public double RiseOpacity => RiseFrom is null ? 1 : 0.55 + 0.45 * Rise;

    /// <summary>The water's brightness lift during a rise: 1.35 at the start, 1.15 by 70% of it, then settling.</summary>
    public double Lift
    {
        get
        {
            if (RiseFrom is null) return 1;
            var hold = CadenceMarkTokens.LiftHoldAt;
            return Rise <= hold
                ? CadenceMarkTokens.LiftStart + (CadenceMarkTokens.LiftHold - CadenceMarkTokens.LiftStart) * (Rise / hold)
                : CadenceMarkTokens.LiftHold + (1 - CadenceMarkTokens.LiftHold) * ((Rise - hold) / (1 - hold));
        }
    }

    /// <summary>The attention part's opacity at this phase of a breath, down to the floor and back.</summary>
    public double BreathOpacity
    {
        get
        {
            if (Breath is not { } phase) return 1;
            var t = Math.Clamp(phase, 0, 1);
            // The Mac's own curve: floor + (1 - floor) * (1 + cos(2 pi phase)) / 2, so a breath eases down and back rather
            // than moving in straight lines. The mark breathes three times and then holds.
            var eased = (1 + Math.Cos(2 * Math.PI * t)) / 2;
            return CadenceMarkTokens.BreathFloor + (1 - CadenceMarkTokens.BreathFloor) * eased;
        }
    }
}
