namespace Cadence.DesignSystem.Colour;

/// <summary>
/// One colour token with its light and dark values, and optionally the Increase Contrast values
/// (docs/SPEC.md section 6.7: hairlines strengthen, accents move away from the bar).
/// </summary>
public sealed record ColorToken
{
    public ColorToken(string name, string role, string light, string dark, (string Light, string Dark)? more = null)
    {
        Name = name;
        Role = role;
        Light = Rgba.FromHex(light);
        Dark = Rgba.FromHex(dark);
        More = more is null ? null : (Rgba.FromHex(more.Value.Light), Rgba.FromHex(more.Value.Dark));
    }

    public string Name { get; }
    public string Role { get; }
    public Rgba Light { get; }
    public Rgba Dark { get; }
    public (Rgba Light, Rgba Dark)? More { get; }

    /// <summary>The value for one theme.</summary>
    public Rgba Value(bool dark, bool increaseContrast = false) => (dark, increaseContrast, More) switch
    {
        (false, true, not null) => More!.Value.Light,
        (true, true, not null) => More!.Value.Dark,
        (true, _, _) => Dark,
        _ => Light,
    };

    public override string ToString() => Name;
}
