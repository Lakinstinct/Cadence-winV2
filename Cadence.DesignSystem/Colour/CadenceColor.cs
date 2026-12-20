namespace Cadence.DesignSystem.Colour;

/// <summary>
/// The neutral and role palette (docs/SPEC.md section 6.2, "Neutrals and roles"). Values come from the approved
/// design, light then dark, exactly as CadenceUI/Tokens/CadenceColor.swift holds them.
/// </summary>
public static class CadenceColor
{
    public static readonly ColorToken Canvas = new("canvas", "Window", "#F2F1F7", "#100E17");
    public static readonly ColorToken Card = new("card", "Cards", "#FFFFFF", "#1C1926");
    public static readonly ColorToken Track = new("track", "Tracks, empty states, quiet controls", "#EEEDF3", "#2B2738");
    public static readonly ColorToken Ink = new("ink", "Text", "#121116", "#F7F5FB");
    public static readonly ColorToken Ink2 = new("ink-2", "Secondary text", "#5B5965", "#B6B3C3");
    public static readonly ColorToken Ink3 = new("ink-3", "Labels", "#666470", "#9794A5");
    public static readonly ColorToken Line = new("line", "Rules", "#0000000F", "#FFFFFF12", more: ("#00000038", "#FFFFFF40"));
    public static readonly ColorToken Brand = new("brand", "Charts about you", "#C4421B", "#FF7A4D");
    public static readonly ColorToken OnBrand = new("on-brand", "Text on brand", "#FFFFFF", "#2A0E04");
    public static readonly ColorToken Focus = new("focus", "Focus ring", "#2E6BFF", "#8CB2FF");
    public static readonly ColorToken Good = new("good", "Success text", "#0A6F47", "#3EDD9F");
    public static readonly ColorToken Warn = new("warn", "A stop in a failure card", "#A93206", "#FF8C5A");
    public static readonly ColorToken Panel = new("panel", "Glass under Reduce Transparency", "#F4F4F6DE", "#232327E0");

    public static readonly ColorToken Delivery = new("f-delivery", "Delivery", "#22C98A", "#2CC98E");
    public static readonly ColorToken Review = new("f-review", "Review", "#5B93FF", "#6E9EF7");
    public static readonly ColorToken Initiative = new("f-initiative", "Initiative", "#FF8438", "#F58A47");
    public static readonly ColorToken Ownership = new("f-ownership", "Ownership", "#FFBE16", "#EDB62B");
    public static readonly ColorToken Leadership = new("f-leadership", "Leadership", "#FF5FA2", "#F26CA5");
    public static readonly ColorToken Ai = new("f-ai", "AI", "#8A66FF", "#9377F2");

    public static readonly IReadOnlyList<ColorToken> All =
    [
        Canvas, Card, Track, Ink, Ink2, Ink3,
        Line, Brand, OnBrand, Focus, Good, Warn,
        Panel, Delivery, Review, Initiative, Ownership, Leadership, Ai,
    ];

    /// <summary>The work colour for a family; presence and notes use ink.</summary>
    public static ColorToken Family(WorkFamily family) => family switch
    {
        WorkFamily.Delivery => Delivery,
        WorkFamily.Review => Review,
        WorkFamily.Initiative => Initiative,
        WorkFamily.Ownership => Ownership,
        WorkFamily.Leadership => Leadership,
        WorkFamily.Ai => Ai,
        _ => Ink,
    };

    public static ColorToken ByName(string name) =>
        All.FirstOrDefault(t => t.Name == name) ?? throw new ArgumentOutOfRangeException(nameof(name), name, "No such colour token.");
}
