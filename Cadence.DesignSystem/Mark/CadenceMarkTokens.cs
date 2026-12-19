namespace Cadence.DesignSystem.Mark;

/// <summary>
/// The menu-bar mark's geometry (docs/SPEC.md 4.1), in points inside the 18 pt status item, y down, from the approved
/// prototype's barMark. Arcs are degrees clockwise from twelve o'clock.
/// </summary>
public static class CadenceMarkTokens
{
    public const double Side = 18;
    public const double CentreX = 9, CentreY = 9;

    public const double RingRadius = 6.9;
    public const double WaterRadius = 5.3;
    public const double Stroke = 1.2;
    public const double StrokeThick = 1.7;
    public const double StrokeHighContrast = 1.5;
    public const double StrokeThickHighContrast = 2.0;
    public const double AccentStroke = 2;

    public static readonly double[] Dash = [2.3, 1.95];
    /// <summary>A near-zero dash with round caps draws a dot as wide as the stroke.</summary>
    public static readonly double[] Dots = [0.01, 2.4];

    public const double DiscRadius = 7.5;
    public const double HollowCutRadius = 2.2;
    public const double HollowCutStroke = 1.3;

    /// <summary>The "!" cut: a rounded bar and a dot.</summary>
    public static readonly (double X, double Y, double Width, double Height) BangBar = (8.25, 4.6, 1.5, 5.4);
    public const double BangBarCorner = 0.75;
    public static readonly (double X, double Y) BangDot = (9, 12.6);
    public const double BangDotRadius = 0.9;

    public const double CentreDotRadius = 2.2;
    public const double HollowCentreRadius = 2;
    public const double HollowCentreStroke = 1.3;

    public static readonly (double From, double To) Notch = (-12, 48);
    public static readonly (double From, double To) EarLeft = (-78, -38);
    public static readonly (double From, double To) EarRight = (38, 78);
    public static readonly (double From, double To) Half = (180, 359.9);
    /// <summary>The ring open at the top (paused), and broken at the upper right (a source behind).</summary>
    public static readonly (double From, double To) OpenTop = (28, 332);
    public static readonly (double From, double To) Broken = (72, 390);

    public const double NeutralRing = 0.55;
    public const double NeutralRingHover = 0.9;
    public const double Faint = 0.45;
    /// <summary>Water with nothing resolved: a thin band at the bottom of the water.</summary>
    public const double Meniscus = 1.6;
    public const double SoftQuieter = 0.65;
    public const double SoftPaused = 0.40;

    public const double BreathFloor = 0.28;
    public const double SealScale = 0.7;
    public const double SealOpacity = 0.4;

    public const double LiftStart = 1.35;
    public const double LiftHold = 1.15;
    public const double LiftHoldAt = 0.7;
}
