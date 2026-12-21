using Cadence.Contracts;

namespace Cadence.DesignSystem.Tempo;

/// <summary>
/// Tempo's poses as data (the Mac's <c>Tempo/TempoPose.swift</c>, docs/SPEC.md section 5.3): each pose is the prototype's,
/// field for field - the arms as a shoulder angle and an elbow bend, held props, a head prop and a front prop, legs, eyes,
/// mouth, a badge, a tilt, one gesture with its period, a water level for days without a plan, a water surface and a note.
///
/// Nothing here draws. The renderer reads a pose and paints it; the spec chooses which pose a day gets.
/// </summary>
public sealed record TempoPose
{
    /// <summary>The pose's own name. The wire spells it in lower case, and <see cref="FromWire"/> reads it back.</summary>
    public enum PoseName
    {
        // Day states
        Hello, Sync, Learn, Stretch, Ponder, Clipboard, Walk, Brisk, Mug, Lantern, Tada, Bell, Sleep, Peek,
        Lookback, Headset, Lounge, Sick, Party, Read, Meditate, Lookout, Shrug, Scratch, Worried,
        // First run
        Welcome, Lock, Plug, Laptop, Carry, Raise,
        // Recaps
        Reviewer, Tick, Parcel, Friend, Chat, Scroll, Stack, Calendar, Metronome, Stamp, TwoMugs, Cards,
        // Other moments
        Blanket, Broom, Chart, Wrench, Icon, Conduct,
    }

    /// <summary>Where a pose is used.</summary>
    public enum Moment { DayState, FirstRun, Recap, Other }

    /// <summary>
    /// An arm: the shoulder angle in degrees from straight down, outward positive, then the elbow's bend from there. A
    /// front arm is drawn over the glass.
    /// </summary>
    public sealed record Arm(double Shoulder, double Elbow, bool Front = false);

    /// <summary>Everything Tempo can hold, wear or stand behind.</summary>
    public enum Prop
    {
        // In a hand
        Bell, Clipboard, Mug, Mug2, Magnifier, Hourglass, Page, Note, Drink, Lantern, Plug, Paper, Pencil, Scroll,
        Stamp, Cards, Wrench, Chart, Baton,
        // On the glass
        Headset, Thermometer, Hat, Glasses,
        // In front of the glass
        Book, Scarf, Lock, Laptop, Box, Parcel, Stack, Calendar, Metronome, Seal, Blanket, Broom,
    }

    public enum LegsKind { Stand, Stride, Tiptoe, Hop, Sit, Cross, Lie }
    public enum EyesKind { Open, Wide, Aside, Down, Happy, Calm, Closed, Droopy, One, Worried, Shades }
    public enum MouthKind { Smile, Grin, Yawn, Rest, O, Worry }
    public enum BadgeKind { Sun, Question, Z, Confetti, Pause, Heart, Bubble, Bang }

    /// <summary>The water's surface: a wave on the beat, choppy when brisk, calm when quiet, still at rest, dotted while filling.</summary>
    public enum WaterSurface { Wave, Choppy, Calm, Still, Dotted }

    public enum BodyMove { Breathe, Rock, Hop }

    /// <summary>The one gesture: arm swings in degrees, feet that step, and a body move.</summary>
    public sealed record Gesture(double Left = 0, double Right = 0, bool Feet = false, BodyMove? Body = null);

    public PoseName Name { get; init; }
    public Moment Where { get; init; }
    /// <summary>
    /// The arms. Both always exist: the Mac's pose initialiser takes a left and a right arm with no default, so no pose is
    /// written without them, and a zero arm is only the value a pose would have if one were ever left out. A default is the
    /// honest answer here rather than a nullable arm, which would push a "no arm" state into the renderer that the
    /// prototype's data never has.
    /// </summary>
    public Arm Left { get; init; } = new(0, 0);
    public Arm Right { get; init; } = new(0, 0);
    public Prop? HeldLeft { get; init; }
    public Prop? HeldRight { get; init; }
    public Prop? Head { get; init; }
    public Prop? Front { get; init; }
    public LegsKind Legs { get; init; }
    public EyesKind Eyes { get; init; }
    public MouthKind Mouth { get; init; }
    public BadgeKind? Badge { get; init; }
    /// <summary>Degrees, turned around the feet.</summary>
    public double Tilt { get; init; }
    public Gesture? Go { get; init; }
    /// <summary>Milliseconds per beat. Null when the pose has no period of its own.</summary>
    public int? Period { get; init; }
    /// <summary>The water when the day has no plan of its own, 0 to 1.</summary>
    public double Level { get; init; }
    public WaterSurface? Surface { get; init; }
    public string Note { get; init; } = "";

    /// <summary>The pose with this name.</summary>
    public static TempoPose Named(PoseName name) => ByName[name];

    /// <summary>
    /// The pose the wire named. The core sends the Mac's raw value, which is lower case and runs two words together for
    /// one pose ("twomugs"), so the comparison ignores case and the separator.
    /// </summary>
    public static TempoPose? FromWire(string wire)
    {
        ArgumentNullException.ThrowIfNull(wire);
        var wanted = wire.Replace("_", "").Replace("-", "");
        return All.FirstOrDefault(p => string.Equals(p.Name.ToString(), wanted, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Every pose, in the prototype's order.</summary>
    public static readonly IReadOnlyList<TempoPose> All =
    [
        // Day states
        Pose(PoseName.Hello, Moment.DayState, new(62, -112), new(150, 18), legs: LegsKind.Stand, eyes: EyesKind.Happy, mouth: MouthKind.Grin, go: new(Right: 16), period: 520, level: 0, note: "First run: waves hello"),
        Pose(PoseName.Sync, Moment.DayState, new(-36, -58, Front: true), new(-36, -58, Front: true), front: Prop.Hourglass, legs: LegsKind.Sit, eyes: EyesKind.Open, mouth: MouthKind.O, go: new(Body: BodyMove.Breathe), period: 1100, level: 0.3, surface: WaterSurface.Dotted, note: "First sync: waits with an hourglass"),
        Pose(PoseName.Learn, Moment.DayState, new(24, 8), new(-96, -26, Front: true), hr: Prop.Magnifier, legs: LegsKind.Stand, eyes: EyesKind.Wide, mouth: MouthKind.O, badge: BadgeKind.Question, tilt: -5, go: new(Body: BodyMove.Rock), period: 1200, level: 0.3, note: "Still learning: peers closer"),
        Pose(PoseName.Stretch, Moment.DayState, new(166, 6), new(166, 6), legs: LegsKind.Tiptoe, eyes: EyesKind.Closed, mouth: MouthKind.Yawn, badge: BadgeKind.Sun, go: new(Left: 6, Right: 6, Body: BodyMove.Breathe), period: 1000, level: 0, note: "Morning: stretches and yawns"),
        Pose(PoseName.Ponder, Moment.DayState, new(24, 8), new(-60, -88, Front: true), legs: LegsKind.Stand, eyes: EyesKind.Aside, mouth: MouthKind.Smile, badge: BadgeKind.Sun, tilt: 4, go: new(Body: BodyMove.Rock), period: 1300, level: 0, note: "Late morning: wonders what is first"),
        Pose(PoseName.Clipboard, Moment.DayState, new(-30, -62, Front: true), new(-64, -10, Front: true), hl: Prop.Clipboard, legs: LegsKind.Stand, eyes: EyesKind.Open, mouth: MouthKind.Smile, tilt: 3, go: new(Right: 6), period: 700, level: 0, surface: WaterSurface.Calm, note: "Planned: points at the list"),
        Pose(PoseName.Walk, Moment.DayState, new(22, 10), new(22, 10), legs: LegsKind.Stride, eyes: EyesKind.Open, mouth: MouthKind.Smile, go: new(Left: 18, Right: -18, Feet: true), period: 650, level: 0.55, note: "In rhythm: walks on the beat"),
        Pose(PoseName.Brisk, Moment.DayState, new(46, 62), new(46, 62), legs: LegsKind.Stride, eyes: EyesKind.Happy, mouth: MouthKind.Smile, go: new(Left: 24, Right: -24, Feet: true), period: 420, level: 0.7, surface: WaterSurface.Choppy, note: "More than usual: a brisk walk"),
        Pose(PoseName.Mug, Moment.DayState, new(22, 8), new(20, -120, Front: true), hr: Prop.Mug, legs: LegsKind.Stride, eyes: EyesKind.Calm, mouth: MouthKind.Smile, go: new(Left: 10, Feet: true), period: 1300, level: 0.4, surface: WaterSurface.Calm, note: "Fewer than usual: strolls with a mug"),
        Pose(PoseName.Lantern, Moment.DayState, new(70, -30), new(22, 8), hl: Prop.Lantern, legs: LegsKind.Stride, eyes: EyesKind.Calm, mouth: MouthKind.Smile, go: new(Left: 6, Feet: true), period: 1400, level: 0.4, surface: WaterSurface.Calm, note: "Quiet evening: a lantern"),
        Pose(PoseName.Tada, Moment.DayState, new(138, -12), new(138, -12), legs: LegsKind.Hop, eyes: EyesKind.Happy, mouth: MouthKind.Grin, go: new(Body: BodyMove.Hop), period: 560, level: 1, note: "Plan settled: ta-da"),
        Pose(PoseName.Bell, Moment.DayState, new(24, 8), new(124, 34), hr: Prop.Bell, legs: LegsKind.Stand, eyes: EyesKind.Open, mouth: MouthKind.O, go: new(Right: 14), period: 300, level: 0.6, note: "Wrap-up due: rings a bell"),
        Pose(PoseName.Sleep, Moment.DayState, new(6, 0), new(6, 0), legs: LegsKind.Lie, eyes: EyesKind.Closed, mouth: MouthKind.Rest, badge: BadgeKind.Z, go: new(Body: BodyMove.Breathe), period: 1600, level: 1, surface: WaterSurface.Still, note: "Sealed: lies down and sleeps"),
        Pose(PoseName.Peek, Moment.DayState, new(6, 0), new(150, 8), hr: Prop.Note, legs: LegsKind.Lie, eyes: EyesKind.One, mouth: MouthKind.Smile, go: new(Right: 8), period: 900, level: 1, surface: WaterSurface.Still, note: "Late addition: one eye, one note"),
        Pose(PoseName.Lookback, Moment.DayState, new(58, 30), new(22, 8), hl: Prop.Page, legs: LegsKind.Stand, eyes: EyesKind.Aside, mouth: MouthKind.O, tilt: -9, go: new(Left: 6), period: 1100, level: 0, note: "Yesterday open: looks back at it"),
        Pose(PoseName.Headset, Moment.DayState, new(30, 10), new(146, -96), head: Prop.Headset, legs: LegsKind.Tiptoe, eyes: EyesKind.Open, mouth: MouthKind.O, go: new(Left: 10, Body: BodyMove.Rock), period: 600, level: 0.5, note: "On call: hand to the earpiece"),
        Pose(PoseName.Lounge, Moment.DayState, new(150, -128), new(10, -120, Front: true), hr: Prop.Drink, legs: LegsKind.Sit, eyes: EyesKind.Shades, mouth: MouthKind.Grin, tilt: -6, go: new(Body: BodyMove.Rock), period: 1500, level: 0, note: "On leave: feet up"),
        Pose(PoseName.Sick, Moment.DayState, new(-34, -50, Front: true), new(-34, -50, Front: true), head: Prop.Thermometer, front: Prop.Scarf, legs: LegsKind.Sit, eyes: EyesKind.Droopy, mouth: MouthKind.Rest, go: new(Body: BodyMove.Breathe), period: 1700, level: 0, note: "Off sick: wrapped up warm"),
        Pose(PoseName.Party, Moment.DayState, new(156, 0), new(156, 0), head: Prop.Hat, legs: LegsKind.Hop, eyes: EyesKind.Happy, mouth: MouthKind.Grin, badge: BadgeKind.Confetti, go: new(Body: BodyMove.Hop), period: 480, level: 0, note: "Holiday: party hat"),
        Pose(PoseName.Read, Moment.DayState, new(-40, -46, Front: true), new(-40, -46, Front: true), front: Prop.Book, legs: LegsKind.Sit, eyes: EyesKind.Down, mouth: MouthKind.Smile, go: new(Body: BodyMove.Breathe), period: 1500, level: 0, note: "Weekend: reads a book"),
        Pose(PoseName.Meditate, Moment.DayState, new(58, -70), new(58, -70), legs: LegsKind.Cross, eyes: EyesKind.Closed, mouth: MouthKind.Rest, badge: BadgeKind.Pause, go: new(Body: BodyMove.Breathe), period: 1800, level: 0.5, surface: WaterSurface.Still, note: "Paused: sits still and breathes"),
        Pose(PoseName.Lookout, Moment.DayState, new(24, 8), new(168, 62, Front: true), legs: LegsKind.Tiptoe, eyes: EyesKind.Aside, mouth: MouthKind.O, tilt: 6, go: new(Body: BodyMove.Rock), period: 1000, level: 0.5, note: "Source behind: looks into the distance"),
        Pose(PoseName.Shrug, Moment.DayState, new(104, -96), new(104, -96), legs: LegsKind.Stand, eyes: EyesKind.Down, mouth: MouthKind.Rest, go: new(Left: 6, Right: 6), period: 1200, level: 0, note: "Nothing logged: a gentle shrug"),
        Pose(PoseName.Scratch, Moment.DayState, new(24, 8), new(175, 40), legs: LegsKind.Stand, eyes: EyesKind.Calm, mouth: MouthKind.O, tilt: 7, go: new(Right: 6), period: 500, level: 0, note: "Closed unsealed: scratches its head"),
        Pose(PoseName.Worried, Moment.DayState, new(-120, 40, Front: true), new(-120, 40, Front: true), legs: LegsKind.Tiptoe, eyes: EyesKind.Worried, mouth: MouthKind.Worry, badge: BadgeKind.Bang, level: 0, surface: WaterSurface.Still, note: "A problem: honest about it"),
        // First run
        Pose(PoseName.Welcome, Moment.FirstRun, new(112, 6), new(112, 6), legs: LegsKind.Stand, eyes: EyesKind.Happy, mouth: MouthKind.Grin, go: new(Left: 8, Right: 8), period: 800, level: 0.2, note: "Welcome: arms open"),
        Pose(PoseName.Lock, Moment.FirstRun, new(-40, -50, Front: true), new(-40, -50, Front: true), front: Prop.Lock, legs: LegsKind.Stand, eyes: EyesKind.Open, mouth: MouthKind.Smile, level: 0.2, note: "Your data: keeps it locked here"),
        Pose(PoseName.Plug, Moment.FirstRun, new(24, 8), new(96, 20), hr: Prop.Plug, legs: LegsKind.Stride, eyes: EyesKind.Open, mouth: MouthKind.Smile, go: new(Right: 6), period: 900, level: 0.2, note: "GitHub: plugs in"),
        Pose(PoseName.Laptop, Moment.FirstRun, new(-44, -42, Front: true), new(-44, -42, Front: true), front: Prop.Laptop, legs: LegsKind.Sit, eyes: EyesKind.Down, mouth: MouthKind.Smile, level: 0.2, note: "Claude Code: at the keyboard"),
        Pose(PoseName.Carry, Moment.FirstRun, new(-26, -66, Front: true), new(-26, -66, Front: true), front: Prop.Box, legs: LegsKind.Stride, eyes: EyesKind.Open, mouth: MouthKind.O, go: new(Feet: true), period: 900, level: 0.2, note: "History: carries October in"),
        Pose(PoseName.Raise, Moment.FirstRun, new(-50, -60, Front: true), new(172, 0), legs: LegsKind.Stand, eyes: EyesKind.Open, mouth: MouthKind.Smile, level: 0.2, note: "Permissions: asks politely"),
        // Recaps
        Pose(PoseName.Reviewer, Moment.Recap, new(-56, -40, Front: true), new(24, 8), hl: Prop.Paper, head: Prop.Glasses, legs: LegsKind.Stand, eyes: EyesKind.Open, mouth: MouthKind.Smile, level: 0.5, note: "Reviews: reads closely"),
        Pose(PoseName.Tick, Moment.Recap, new(-30, -62, Front: true), new(-70, -24, Front: true), hl: Prop.Clipboard, hr: Prop.Pencil, legs: LegsKind.Stand, eyes: EyesKind.Down, mouth: MouthKind.Smile, level: 0.78, note: "Plan: ticks the list"),
        Pose(PoseName.Parcel, Moment.Recap, new(-34, -56, Front: true), new(-34, -56, Front: true), front: Prop.Parcel, legs: LegsKind.Stride, eyes: EyesKind.Happy, mouth: MouthKind.Smile, level: 0.6, note: "Delivered: carries the parcel"),
        Pose(PoseName.Friend, Moment.Recap, new(150, 14), new(150, 14), legs: LegsKind.Stand, eyes: EyesKind.Happy, mouth: MouthKind.Grin, badge: BadgeKind.Heart, go: new(Left: 14, Right: -14), period: 600, level: 0.6, note: "People: waves to a friend"),
        Pose(PoseName.Chat, Moment.Recap, new(24, 8), new(76, -60), legs: LegsKind.Stand, eyes: EyesKind.Open, mouth: MouthKind.O, badge: BadgeKind.Bubble, go: new(Right: 8), period: 700, level: 0.6, note: "With AI: talks it through"),
        Pose(PoseName.Scroll, Moment.Recap, new(-30, -64, Front: true), new(24, 8), hl: Prop.Scroll, legs: LegsKind.Stand, eyes: EyesKind.Wide, mouth: MouthKind.O, level: 0.84, note: "Month of plans: a long list"),
        Pose(PoseName.Stack, Moment.Recap, new(-20, -74, Front: true), new(-20, -74, Front: true), front: Prop.Stack, legs: LegsKind.Tiptoe, eyes: EyesKind.Open, mouth: MouthKind.O, level: 0.7, note: "Merged: a stack of parcels"),
        Pose(PoseName.Calendar, Moment.Recap, new(24, 8), new(96, 4), front: Prop.Calendar, legs: LegsKind.Stand, eyes: EyesKind.Happy, mouth: MouthKind.Smile, level: 0.9, note: "Consistency: points at the calendar"),
        Pose(PoseName.Metronome, Moment.Recap, new(24, 8), new(24, 8), front: Prop.Metronome, legs: LegsKind.Stand, eyes: EyesKind.Calm, mouth: MouthKind.Smile, go: new(Body: BodyMove.Rock), period: 700, level: 0.84, note: "Steady: keeps time"),
        Pose(PoseName.Stamp, Moment.Recap, new(24, 8), new(-20, -40, Front: true), hr: Prop.Stamp, front: Prop.Seal, legs: LegsKind.Stand, eyes: EyesKind.Open, mouth: MouthKind.Smile, level: 0.7, note: "Proof: stamps it"),
        Pose(PoseName.TwoMugs, Moment.Recap, new(20, -120, Front: true), new(20, -120, Front: true), hl: Prop.Mug, hr: Prop.Mug2, legs: LegsKind.Stand, eyes: EyesKind.Happy, mouth: MouthKind.Smile, level: 0.5, note: "Since your 1:1: two cups"),
        Pose(PoseName.Cards, Moment.Recap, new(24, 8), new(-60, -50, Front: true), hr: Prop.Cards, legs: LegsKind.Stand, eyes: EyesKind.Open, mouth: MouthKind.Smile, tilt: -4, level: 0.5, note: "Reprioritised: reorders the cards"),
        // Other moments
        Pose(PoseName.Blanket, Moment.Other, new(-44, -60, Front: true), new(-44, -60, Front: true), front: Prop.Blanket, legs: LegsKind.Sit, eyes: EyesKind.Closed, mouth: MouthKind.Smile, go: new(Body: BodyMove.Breathe), period: 1600, level: 1, surface: WaterSurface.Still, note: "Sealing: tucks in"),
        Pose(PoseName.Broom, Moment.Other, new(-46, -26, Front: true), new(-22, -30, Front: true), front: Prop.Broom, legs: LegsKind.Stride, eyes: EyesKind.Happy, mouth: MouthKind.Smile, go: new(Left: 8, Right: 8), period: 600, level: 0.3, note: "Inbox empty: sweeps up"),
        Pose(PoseName.Chart, Moment.Other, new(-30, -62, Front: true), new(24, 8), hl: Prop.Chart, legs: LegsKind.Stand, eyes: EyesKind.Wide, mouth: MouthKind.Smile, level: 0.25, note: "Too little data: plots the first dots"),
        Pose(PoseName.Wrench, Moment.Other, new(24, 8), new(96, -40), hr: Prop.Wrench, legs: LegsKind.Stand, eyes: EyesKind.Open, mouth: MouthKind.Smile, go: new(Right: 10), period: 500, level: 0.5, note: "Settings: tinkers"),
        Pose(PoseName.Icon, Moment.Other, new(24, 8), new(24, 8), legs: LegsKind.Stand, eyes: EyesKind.Open, mouth: MouthKind.Smile, level: 0.55, note: "App icon: Tempo at rest"),
        Pose(PoseName.Conduct, Moment.Other, new(60, -30), new(130, 26), hr: Prop.Baton, legs: LegsKind.Tiptoe, eyes: EyesKind.Happy, mouth: MouthKind.Smile, go: new(Left: -6, Right: 18), period: 650, level: 0.55, note: "Cadence: keeps the beat"),
    ];

    /// <summary>The first-run steps, in order.</summary>
    public static readonly IReadOnlyList<PoseName> Onboarding =
        [PoseName.Welcome, PoseName.Lock, PoseName.Plug, PoseName.Laptop, PoseName.Carry, PoseName.Raise];

    /// <summary>The pose a day state picks before the day adapts it (the Mac's <c>name(for:)</c>).</summary>
    public static PoseName ForDayState(DayState state) => state switch
    {
        DayState.FirstRun => PoseName.Hello,
        DayState.FirstSync => PoseName.Sync,
        DayState.Learning => PoseName.Learn,
        DayState.Morning => PoseName.Stretch,
        DayState.Planned => PoseName.Clipboard,
        DayState.InRhythm => PoseName.Walk,
        DayState.MoreThanUsual => PoseName.Brisk,
        DayState.FewerThanUsual => PoseName.Mug,
        DayState.PlanSettled => PoseName.Tada,
        DayState.WrapUpDue => PoseName.Bell,
        DayState.Sealed => PoseName.Sleep,
        DayState.EditedAfterWrapUp => PoseName.Peek,
        DayState.YesterdayOpen => PoseName.Lookback,
        DayState.OnCall => PoseName.Headset,
        DayState.Leave => PoseName.Lounge,
        DayState.Sick => PoseName.Sick,
        DayState.Holiday => PoseName.Party,
        DayState.Weekend => PoseName.Read,
        DayState.Paused => PoseName.Meditate,
        DayState.SourceBehind => PoseName.Lookout,
        DayState.NothingLogged => PoseName.Shrug,
        DayState.ClosedUnsealed => PoseName.Scratch,
        DayState.StoreProblem => PoseName.Worried,
        _ => PoseName.Shrug,
    };

    private static readonly Dictionary<PoseName, TempoPose> ByName = All.ToDictionary(p => p.Name);

    private static TempoPose Pose(
        PoseName name, Moment moment, Arm l, Arm r, Prop? hl = null, Prop? hr = null, Prop? head = null,
        Prop? front = null, LegsKind legs = LegsKind.Stand, EyesKind eyes = EyesKind.Open, MouthKind mouth = MouthKind.Smile,
        BadgeKind? badge = null, double tilt = 0, Gesture? go = null, int? period = null, double level = 0,
        WaterSurface? surface = null, string note = "")
    {
        return new TempoPose
        {
            Name = name, Where = moment, Left = l, Right = r, HeldLeft = hl, HeldRight = hr, Head = head, Front = front,
            Legs = legs, Eyes = eyes, Mouth = mouth, Badge = badge, Tilt = tilt, Go = go, Period = period, Level = level,
            Surface = surface, Note = note,
        };
    }
}
