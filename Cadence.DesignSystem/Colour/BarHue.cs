namespace Cadence.DesignSystem.Colour;

/// <summary>Which bar the mark sits on: light, dark, or either under Increase Contrast.</summary>
public enum Bar { Light, Dark, LightMore, DarkMore }

/// <summary>
/// One accent of the menu-bar palette (docs/SPEC.md 4.1). The Mac defines these in OKLCH so every hue sits at one
/// lightness per bar; Windows has no OKLCH, so the conversion is here, once, and its output is what the tray draws.
/// </summary>
public sealed record BarHue(string Name, double Hue, double Chroma, string Use)
{
    /// <summary>Lightness on this bar, and the bar colour the design checks contrast against.</summary>
    public static double Lightness(Bar bar) => bar switch
    {
        Bar.Light => 0.56,
        Bar.Dark => 0.80,
        Bar.LightMore => 0.49,
        _ => 0.87,
    };

    public static Rgba Reference(Bar bar) => Rgba.FromHex(bar is Bar.Light or Bar.LightMore ? "#E4E4EA" : "#27272D");

    /// <summary>The colour on one bar. Chroma steps down by 0.005 until the colour fits sRGB, as the Mac does.</summary>
    public (Rgba Colour, double ChromaUsed) On(Bar bar)
    {
        var lightness = Lightness(bar);
        var chroma = Chroma;
        while (chroma >= 0)
        {
            var (r, g, b) = ToLinearRgb(lightness, chroma, Hue);
            if (r >= -1e-4 && r <= 1.0001 && g >= -1e-4 && g <= 1.0001 && b >= -1e-4 && b <= 1.0001)
            {
                return (new Rgba(Encode(r), Encode(g), Encode(b)), chroma);
            }
            chroma -= 0.005;
        }
        var grey = Encode(lightness);
        return (new Rgba(grey, grey, grey), 0);
    }

    public Rgba On(Bar bar, bool increaseContrast) => On(increaseContrast
        ? (bar == Bar.Dark ? Bar.DarkMore : Bar.LightMore)
        : (bar == Bar.Dark ? Bar.Dark : Bar.Light)).Colour;

    public double ContrastOn(Bar bar) => On(bar).Colour.ContrastWith(Reference(bar));

    /// <summary>OKLCH to linear sRGB, with the Mac's own matrix coefficients.</summary>
    private static (double R, double G, double B) ToLinearRgb(double lightness, double chroma, double hueDegrees)
    {
        var angle = hueDegrees * Math.PI / 180;
        var a = chroma * Math.Cos(angle);
        var b = chroma * Math.Sin(angle);
        var l0 = Math.Pow(lightness + 0.3963377774 * a + 0.2158037573 * b, 3);
        var l1 = Math.Pow(lightness - 0.1055613458 * a - 0.0638541728 * b, 3);
        var l2 = Math.Pow(lightness - 0.0894841775 * a - 1.2914855480 * b, 3);
        return (
            4.0767416621 * l0 - 3.3077115913 * l1 + 0.2309699292 * l2,
            -1.2684380046 * l0 + 2.6097574011 * l1 - 0.3413193965 * l2,
            -0.0041960863 * l0 - 0.7034186147 * l1 + 1.7076147010 * l2);
    }

    /// <summary>Linear to sRGB, 0 to 255.</summary>
    private static byte Encode(double value)
    {
        var clamped = Math.Clamp(value, 0, 1);
        var encoded = clamped <= 0.0031308 ? 12.92 * clamped : 1.055 * Math.Pow(clamped, 1 / 2.4) - 0.055;
        return (byte)Math.Round(Math.Clamp(encoded, 0, 1) * 255, MidpointRounding.AwayFromZero);
    }

    public static readonly BarHue Coral = new("coral", 40, 0.13, "In rhythm, more than usual, paused");
    public static readonly BarHue Sage = new("sage", 150, 0.045, "Fewer than usual");
    public static readonly BarHue Blue = new("blue", 255, 0.11, "Planned, not started");
    public static readonly BarHue Green = new("green", 170, 0.10, "Plan settled, sealed");
    public static readonly BarHue Amber = new("amber", 75, 0.13, "Wrap-up, morning plan, yesterday, nothing logged, a source behind");
    public static readonly BarHue Teal = new("teal", 210, 0.09, "On call");
    public static readonly BarHue Lilac = new("lilac", 300, 0.11, "First run, first sync, still learning");
    public static readonly BarHue Rose = new("rose", 5, 0.10, "Holiday");
    public static readonly BarHue Red = new("red", 27, 0.17, "Store problem");

    public static readonly IReadOnlyList<BarHue> All = [Coral, Sage, Blue, Green, Amber, Teal, Lilac, Rose, Red];

    public static BarHue ByName(string name) =>
        All.FirstOrDefault(h => h.Name == name) ?? throw new ArgumentOutOfRangeException(nameof(name), name, "No such bar hue.");
}
