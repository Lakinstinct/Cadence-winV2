namespace Cadence.DesignSystem.Type;

/// <summary>Which face a role is set in.</summary>
public enum Face { Text, Rounded, Mono }

/// <summary>
/// One type role: face, size, line height, weight and tracking in em (docs/SPEC.md 6.3). Sizes come only from the
/// allowed scale, each with one fixed line height on a 4-point grid.
/// </summary>
public sealed record TypeToken(string Name, Face Face, double Size, double LineHeight, int Weight, double Tracking, string Sample)
{
    /// <summary>Letter spacing as WinUI wants it: thousandths of an em.</summary>
    public int TrackingInThousandths => (int)Math.Round(Tracking * 1000, MidpointRounding.AwayFromZero);

    /// <summary>The extra leading the face needs beyond its own line box, in DIPs.</summary>
    public double Leading(double naturalLineHeight) => Math.Max(0, LineHeight - naturalLineHeight);

    public override string ToString() => $"{Name} {Size}/{LineHeight} {Weight}";
}
