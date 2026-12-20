namespace Cadence.DesignSystem.Fonts;

/// <summary>One face the app can set text in.</summary>
public sealed record FontChoice(
    string Family,
    string Licence,
    bool HasReal900,
    bool EqualDigitAdvances,
    double DigitAdvancePer1000Em,
    double? CapHeight,
    double WidthOf84At58,
    double WidthOfAnswerAt58,
    bool Bundled);

/// <summary>
/// The faces, and what decides them (docs/native-windows/FONT-STRATEGY.md). The numbers here are measurements of the
/// real font files with fontTools, not estimates: the weight pinned with varLib.instancer, the strings set at 58 px,
/// which is the size of the largest numeral role.
/// </summary>
public static class FontPlan
{
    public static readonly FontChoice Nunito = new("Nunito", "SIL OFL 1.1", true, true, 600, 705, 125.51, 600.59, true);
    public static readonly FontChoice MPlusRounded = new("M PLUS Rounded 1c", "SIL OFL 1.1", true, true, 660, null, 130.85, 653.49, false);
    public static readonly FontChoice Baloo2 = new("Baloo 2", "SIL OFL 1.1", false, false, 606, 602, 113.74, 559.53, false);
    public static readonly FontChoice Quicksand = new("Quicksand", "SIL OFL 1.1", false, false, 614, 700, 113.22, 593.51, false);
    public static readonly FontChoice VarelaRound = new("Varela Round", "SIL OFL 1.1", false, true, 628, 698, 120.06, 583.25, false);

    public static readonly IReadOnlyList<FontChoice> Measured = [Nunito, MPlusRounded, Baloo2, Quicksand, VarelaRound];

    /// <summary>The bundled rounded face: a real 900, and digits that cannot jitter.</summary>
    public static FontChoice DefaultRounded => Nunito;

    /// <summary>The faces that are used instead when they are installed, in the order they are preferred.</summary>
    public static readonly IReadOnlyList<string> MacFaces = ["SF Pro Rounded", "SF Pro"];

    /// <summary>The text face when no Mac face is installed. Windows' own, so the text stays native.</summary>
    public static readonly IReadOnlyList<string> TextFallbacks = ["Segoe UI Variable Text", "Segoe UI"];

    /// <summary>
    /// Per-role tracking corrections in thousandths of an em, applied on top of the token's own tracking so a line still
    /// ends where the Mac's line ends in a face that sets differently. Empty until measured against the references;
    /// the measurement is the first task of the type work, and every entry is recorded with the face it belongs to.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, int> TrackingCorrections = new Dictionary<string, int>();
}
