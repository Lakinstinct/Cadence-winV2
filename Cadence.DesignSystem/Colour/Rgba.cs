namespace Cadence.DesignSystem.Colour;

/// <summary>An sRGB colour with straight alpha, in the same shape the Swift token layer uses.</summary>
public readonly record struct Rgba(byte R, byte G, byte B, byte A = 255)
{
    /// <summary>Parses <c>#rrggbb</c> or <c>#rrggbbaa</c>, as every token in docs/SPEC.md is written.</summary>
    public static Rgba FromHex(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);
        var digits = hex.StartsWith('#') ? hex[1..] : hex;
        if (digits.Length is not (6 or 8))
        {
            throw new FormatException($"'{hex}' is not #rrggbb or #rrggbbaa.");
        }
        var value = Convert.ToUInt32(digits, 16);
        var rgba = digits.Length == 8 ? value : (value << 8) | 0xffu;
        return new Rgba(
            (byte)((rgba >> 24) & 0xff),
            (byte)((rgba >> 16) & 0xff),
            (byte)((rgba >> 8) & 0xff),
            (byte)(rgba & 0xff));
    }

    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}{A:X2}";

    /// <summary>
    /// The colour as #rrggbb. This is the form a capture can be held to: a pixel read back out of a PNG is composited and
    /// carries no alpha, so an eight-digit literal can never equal one, however right the colour is.
    /// </summary>
    public string ToHexRgb() => $"#{R:X2}{G:X2}{B:X2}";

    /// <summary>The colour mixed toward black by <paramref name="amount"/> of its own value, as the design's dark rule does.</summary>
    public Rgba TowardBlack(double amount)
    {
        byte Channel(byte c) => (byte)Math.Round(c * (1 - amount), MidpointRounding.AwayFromZero);
        return new Rgba(Channel(R), Channel(G), Channel(B), A);
    }

    /// <summary>The colour brightened by multiplying its channels, as the mark's rise lifts the water. Alpha is kept.</summary>
    public Rgba Lifted(double factor)
    {
        byte Channel(byte c) => (byte)Math.Clamp(Math.Round(c * factor, MidpointRounding.AwayFromZero), 0, 255);
        return new Rgba(Channel(R), Channel(G), Channel(B), A);
    }

    public Rgba WithAlpha(double alpha) => new(R, G, B, (byte)Math.Round(Math.Clamp(alpha, 0, 1) * 255));

    /// <summary>WCAG 2.1 relative luminance.</summary>
    public double RelativeLuminance
    {
        get
        {
            static double Linear(byte c)
            {
                var v = c / 255.0;
                return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Linear(R) + 0.7152 * Linear(G) + 0.0722 * Linear(B);
        }
    }

    /// <summary>WCAG contrast ratio against <paramref name="other"/>, 1 to 21.</summary>
    public double ContrastWith(Rgba other)
    {
        var a = RelativeLuminance;
        var b = other.RelativeLuminance;
        var (light, dark) = a >= b ? (a, b) : (b, a);
        return (light + 0.05) / (dark + 0.05);
    }
}
