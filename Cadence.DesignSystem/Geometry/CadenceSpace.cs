namespace Cadence.DesignSystem.Geometry;

/// <summary>The 4-point rhythm and the fixed sizes of docs/SPEC.md 6.4.</summary>
public static class CadenceSpace
{
    public const double S2 = 2, S4 = 4, S6 = 6, S8 = 8, S12 = 12, S16 = 16, S20 = 20, S24 = 24, S32 = 32, S40 = 40, S48 = 48;

    public static readonly IReadOnlyList<double> Scale = [S2, S4, S6, S8, S12, S16, S20, S24, S32, S40, S48];

    public const double PanelPadding = 16;
    public const double SheetPadding = 24;
    public const double WindowContent = 16;
}

/// <summary>Corner radii. Inner radius is outer minus padding, so corners stay concentric.</summary>
public static class CadenceRadius
{
    public const double Card = 24;
    public const double Tile = 16;
    public const double Control = 12;
    public const double Small = 8;

    public static double Concentric(double outer, double padding) => Math.Max(0, outer - padding);
}

/// <summary>Fixed heights, so neighbouring parts share lines.</summary>
public static class CadenceSize
{
    public const double ControlPrimary = 40;
    public const double ControlSecondary = 32;
    public const double ControlToolbar = 28;
    public const double Chip = 24;
    public const double Ticket = 20;

    public const double TaskRow = 40;
    public const double SettingsRow = 44;
    public const double FoundRow = 36;

    public const double LabelSlot = 16;
    public const double SentenceSlot = 20;
    public const double NumberSlot = 48;
    public const double ComparisonSlot = 16;

    public const double PanelWidth = 340;
    public const double SheetWidth = 540;
    public const double PanelTempo = 44;
    public const double CompactWidth = 480;
}

public static class CadenceStroke
{
    public const double Hair = 1;
}

/// <summary>Icon sizes and the Increase Contrast rule: a stroke thickens by 1.5, a symbol gains one weight step.</summary>
public static class CadenceIcon
{
    public const double Small = 13;
    public const double Large = 15;
    public const int RegularWeight = 400;
    public const int PanelWeight = 500;

    private static readonly int[] Steps = [100, 200, 300, 350, 400, 500, 600, 700, 800, 900];

    public static double Stroke(double baseStroke, bool increaseContrast) => increaseContrast ? baseStroke * 1.5 : baseStroke;

    public static int Weight(int baseWeight, bool increaseContrast)
    {
        if (!increaseContrast) return baseWeight;
        var index = Array.IndexOf(Steps, baseWeight);
        return index < 0 ? baseWeight : Steps[Math.Min(index + 1, Steps.Length - 1)];
    }
}

/// <summary>The floating shadow. Content never has one; depth comes from colour.</summary>
public readonly record struct ShadowLayer(double Opacity, double Radius, double OffsetY)
{
    public static readonly ShadowLayer Floating = new(0.3, 28, 18);
}
