namespace Cadence.DesignSystem.Colour;

/// <summary>
/// A colour world: the hero's ground for one group of day states, with the two band tones inside it
/// (docs/SPEC.md section 6.2). A night world keeps its colours in dark mode; a light world is mixed toward black.
/// </summary>
public sealed record ColorWorld
{
    /// <summary>Light worlds are mixed this far toward black in dark mode, so they never glare at night.</summary>
    public const double DarkMix = 0.16;

    private ColorWorld(string name, string use, string bg, string a, string b, string ink)
    {
        Name = name;
        Use = use;
        var night = ink == "#FFFFFF";
        ColorToken Token(string part, string hex) =>
            new($"{name}-{part}", use, hex, night ? hex : Rgba.FromHex(hex).TowardBlack(DarkMix).ToHex());
        Bg = Token("bg", bg);
        A = Token("a", a);
        B = Token("b", b);
        Ink = new ColorToken($"{name}-ink", use, ink, ink);
    }

    public string Name { get; }
    public string Use { get; }
    public ColorToken Bg { get; }
    public ColorToken A { get; }
    public ColorToken B { get; }
    public ColorToken Ink { get; }

    /// <summary>A night world keeps its colours in dark mode.</summary>
    public bool IsNight => Ink.Light == Rgba.FromHex("#FFFFFF");

    public static readonly ColorWorld Lilac = new("lilac", "First run, first sync, still learning", "#D9CCFF", "#C3B0FB", "#AE97F2", "#1A1033");
    public static readonly ColorWorld Butter = new("butter", "Morning, planned", "#FFD95A", "#F7BD1F", "#EBA80B", "#1E1600");
    public static readonly ColorWorld Coral = new("coral", "In rhythm, more than usual", "#FF9A6B", "#FF8250", "#F56C38", "#25100A");
    public static readonly ColorWorld Sage = new("sage", "Fewer than usual, weekend", "#BFE3CF", "#A0D2B7", "#86C2A1", "#0B2418");
    public static readonly ColorWorld Mint = new("mint", "Plan settled", "#7FDDB1", "#5FCD99", "#45BC84", "#04241A");
    public static readonly ColorWorld Rose = new("rose", "Wrap-up due", "#FFB3A8", "#FF978A", "#F5806F", "#2A0D08");
    public static readonly ColorWorld Forest = new("forest", "Sealed", "#0F3F3A", "#1C6459", "#26796C", "#FFFFFF");
    public static readonly ColorWorld Plum = new("plum", "Yesterday open, closed unsealed", "#4B2A66", "#62397F", "#75478F", "#FFFFFF");
    public static readonly ColorWorld Teal = new("teal", "On call", "#0F5F6B", "#177585", "#1F8797", "#FFFFFF");
    public static readonly ColorWorld Sky = new("sky", "Leave, sick, holiday", "#A9D3F5", "#90C3EE", "#7AB4E6", "#06202F");
    public static readonly ColorWorld Stone = new("stone", "Paused, a source behind, nothing logged", "#D6D7DE", "#C3C5CE", "#B1B3BE", "#16171C");
    public static readonly ColorWorld InkWorld = new("ink", "Store problem", "#26262E", "#35353F", "#43434E", "#FFFFFF");

    public static readonly IReadOnlyList<ColorWorld> All =
    [
        Lilac, Butter, Coral, Sage, Mint, Rose, Forest, Plum, Teal, Sky, Stone, InkWorld,
    ];

    /// <summary>
    /// The world a day's state lives in, exactly the Mac's table (<c>TodayWorld.world(for:)</c>): every state has one, so the
    /// hero always has a ground and the page changes colour as the day changes rather than looking the same all day.
    /// </summary>
    public static ColorWorld For(Cadence.Contracts.DayState state) => state switch
    {
        Cadence.Contracts.DayState.FirstRun or Cadence.Contracts.DayState.FirstSync or Cadence.Contracts.DayState.Learning => Lilac,
        Cadence.Contracts.DayState.Morning or Cadence.Contracts.DayState.Planned => Butter,
        Cadence.Contracts.DayState.InRhythm or Cadence.Contracts.DayState.MoreThanUsual => Coral,
        Cadence.Contracts.DayState.FewerThanUsual or Cadence.Contracts.DayState.Weekend => Sage,
        Cadence.Contracts.DayState.PlanSettled => Mint,
        Cadence.Contracts.DayState.WrapUpDue => Rose,
        Cadence.Contracts.DayState.Sealed or Cadence.Contracts.DayState.EditedAfterWrapUp => Forest,
        Cadence.Contracts.DayState.YesterdayOpen or Cadence.Contracts.DayState.ClosedUnsealed => Plum,
        Cadence.Contracts.DayState.OnCall => Teal,
        Cadence.Contracts.DayState.Leave or Cadence.Contracts.DayState.Sick or Cadence.Contracts.DayState.Holiday => Sky,
        Cadence.Contracts.DayState.Paused or Cadence.Contracts.DayState.SourceBehind or Cadence.Contracts.DayState.NothingLogged => Stone,
        Cadence.Contracts.DayState.StoreProblem => InkWorld,
        _ => Stone,
    };

    public static ColorWorld ByName(string name) =>
        All.FirstOrDefault(w => w.Name == name) ?? throw new ArgumentOutOfRangeException(nameof(name), name, "No such colour world.");
}
