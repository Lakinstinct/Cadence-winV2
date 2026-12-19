using Cadence.Contracts;
using Cadence.DesignSystem.Colour;

namespace Cadence.DesignSystem.Mark;

/// <summary>What a part of the mark is painted in: the bar's own ink, or a hue of the palette.</summary>
public readonly record struct MarkPaint(BarHue? Hue)
{
    public static readonly MarkPaint Ink = new((BarHue?)null);
    public bool IsInk => Hue is null;
    public static MarkPaint Of(BarHue hue) => new(hue);
}

/// <summary>
/// The menu-bar mark as a pure description (docs/SPEC.md 4.1): one circle read through five channels. Built without a
/// windowing system, so every state can be drawn, compared and tested anywhere.
/// </summary>
public sealed record MarkForm
{
    public sealed record Water(BarHue Hue, double Level, double Softness = 1);

    public enum RingKind { Plain, Thick, Dashed, Dotted, OpenTop, Broken }

    public sealed record Ring(RingKind Kind, bool Faint = false, MarkPaint? Paint = null)
    {
        public MarkPaint Ink => Paint ?? MarkPaint.Ink;
    }

    public enum AccentKind { Notch, Ears, Half, HalfDashed }

    public sealed record Accent(AccentKind Kind, BarHue Hue);

    public enum CentreKind { Dot, Hollow }

    public sealed record Centre(CentreKind Kind, MarkPaint Paint);

    public enum SolidCut { None, Hollow, Bang }

    public sealed record Solid(BarHue Hue, SolidCut Cut = SolidCut.None);

    public Water? WaterLevel { get; init; }
    /// <summary>Null only under a solid disc.</summary>
    public Ring? RingLine { get; init; } = new(RingKind.Plain);
    public Accent? AccentArc { get; init; }
    public Centre? CentreMark { get; init; }
    public Solid? SolidDisc { get; init; }
    /// <summary>The attention part (notch, half or centre) breathes when this state arrives.</summary>
    public bool Attention { get; init; }

    /// <summary>Discreet mode: the ring alone, with no water and no colour.</summary>
    public static readonly MarkForm Discreet = new();

    /// <summary>The form of a day state, exactly as the Mac maps it.</summary>
    public static MarkForm ForState(DayState state, double level, bool allResolved, bool discreet)
    {
        if (discreet) return Discreet;

        level = Rule(state, Math.Clamp(level, 0, 1));
        MarkForm form;
        switch (state)
        {
            case DayState.FirstRun:
                form = new MarkForm { RingLine = new Ring(RingKind.Plain, Faint: true), CentreMark = new Centre(CentreKind.Dot, MarkPaint.Of(BarHue.Lilac)) };
                break;
            case DayState.FirstSync:
                form = new MarkForm { WaterLevel = new Water(BarHue.Lilac, level), RingLine = new Ring(RingKind.Dotted, Paint: MarkPaint.Of(BarHue.Lilac)) };
                break;
            case DayState.Learning:
                form = new MarkForm { WaterLevel = new Water(BarHue.Lilac, level), RingLine = new Ring(RingKind.Plain, Faint: true) };
                break;
            case DayState.Morning:
                form = new MarkForm { CentreMark = new Centre(CentreKind.Dot, MarkPaint.Of(BarHue.Amber)), Attention = true };
                break;
            case DayState.Planned:
                form = new MarkForm { RingLine = new Ring(RingKind.Thick, Paint: MarkPaint.Of(BarHue.Blue)) };
                break;
            case DayState.InRhythm:
                form = new MarkForm { WaterLevel = new Water(BarHue.Coral, level) };
                break;
            case DayState.MoreThanUsual:
                form = new MarkForm { WaterLevel = new Water(BarHue.Coral, level), RingLine = new Ring(RingKind.Thick, Paint: MarkPaint.Of(BarHue.Coral)) };
                break;
            case DayState.FewerThanUsual:
                form = new MarkForm { WaterLevel = new Water(BarHue.Sage, level, CadenceMarkTokens.SoftQuieter) };
                break;
            case DayState.PlanSettled:
                form = new MarkForm { WaterLevel = new Water(BarHue.Green, level) };
                break;
            case DayState.WrapUpDue:
                form = new MarkForm
                {
                    WaterLevel = new Water(BarHue.Coral, level),
                    AccentArc = new Accent(AccentKind.Notch, BarHue.Amber),
                    Attention = true,
                };
                break;
            case DayState.Sealed:
                form = new MarkForm { RingLine = null, SolidDisc = new Solid(BarHue.Green) };
                break;
            case DayState.EditedAfterWrapUp:
                form = new MarkForm { RingLine = null, SolidDisc = new Solid(BarHue.Green, SolidCut.Hollow) };
                break;
            case DayState.YesterdayOpen:
                form = new MarkForm { AccentArc = new Accent(AccentKind.Half, BarHue.Amber), Attention = true };
                break;
            case DayState.ClosedUnsealed:
                form = new MarkForm { AccentArc = new Accent(AccentKind.HalfDashed, BarHue.Amber) };
                break;
            case DayState.OnCall:
                form = new MarkForm
                {
                    WaterLevel = new Water(BarHue.Teal, level),
                    RingLine = new Ring(RingKind.Plain, Paint: MarkPaint.Of(BarHue.Teal)),
                    AccentArc = new Accent(AccentKind.Ears, BarHue.Teal),
                };
                break;
            case DayState.Leave:
                form = new MarkForm { RingLine = new Ring(RingKind.Dashed) };
                break;
            case DayState.Sick:
                form = new MarkForm { RingLine = new Ring(RingKind.Dashed), CentreMark = new Centre(CentreKind.Hollow, MarkPaint.Ink) };
                break;
            case DayState.Holiday:
                form = new MarkForm { RingLine = new Ring(RingKind.Dashed), CentreMark = new Centre(CentreKind.Dot, MarkPaint.Of(BarHue.Rose)) };
                break;
            case DayState.Weekend:
                form = new MarkForm { RingLine = new Ring(RingKind.Dashed, Faint: true) };
                break;
            case DayState.Paused:
                form = new MarkForm
                {
                    WaterLevel = new Water(BarHue.Coral, level, CadenceMarkTokens.SoftPaused),
                    RingLine = new Ring(RingKind.OpenTop),
                };
                break;
            case DayState.SourceBehind:
                form = new MarkForm
                {
                    WaterLevel = new Water(BarHue.Coral, level),
                    RingLine = new Ring(RingKind.Broken, Paint: MarkPaint.Of(BarHue.Amber)),
                };
                break;
            case DayState.NothingLogged:
                form = new MarkForm { CentreMark = new Centre(CentreKind.Hollow, MarkPaint.Of(BarHue.Amber)), Attention = true };
                break;
            case DayState.StoreProblem:
                form = new MarkForm { RingLine = null, SolidDisc = new Solid(BarHue.Red, SolidCut.Bang) };
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(state), state, "No mark for this state.");
        }

        // Once every planned task is resolved the water turns blue-green, except when paused or sealed.
        if (allResolved && state != DayState.Paused && !IsSealed(state) && form.WaterLevel is not null)
        {
            form = form with { WaterLevel = form.WaterLevel with { Hue = BarHue.Green } };
        }
        return form;
    }

    /// <summary>Resolved over planned, full when sealed, the history imported while the first sync runs, empty on days off.</summary>
    public static double Level(DayState state, int planned, int resolved, (int Done, int Total)? importing = null)
    {
        if (state == DayState.FirstSync)
        {
            if (importing is not { Total: > 0 } import) return 0;
            return Rule(state, (double)import.Done / import.Total);
        }
        return Rule(state, planned > 0 ? (double)resolved / planned : 0);
    }

    public static bool IsSealed(DayState state) => state is DayState.Sealed or DayState.EditedAfterWrapUp;

    private static double Rule(DayState state, double level) => state switch
    {
        DayState.Leave or DayState.Sick or DayState.Holiday or DayState.Weekend => 0,
        DayState.Sealed or DayState.EditedAfterWrapUp => 1,
        _ => Math.Clamp(level, 0, 1),
    };
}
