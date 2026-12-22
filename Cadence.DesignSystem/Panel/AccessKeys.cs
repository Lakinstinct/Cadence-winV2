namespace Cadence.DesignSystem.Panel;

/// <summary>
/// The access keys the two typing surfaces offer: the letter that, with Alt, moves the keyboard to that control. They are a model
/// rather than three string literals in three views so that the rule that matters - two controls on one surface never share a
/// letter - can be tested instead of trusted.
/// </summary>
public static class AccessKeys
{
    /// <summary>The panel's log field.</summary>
    public const string PanelLog = "L";

    /// <summary>The panel's one action.</summary>
    public const string PanelAction = "A";

    /// <summary>Today's log field.</summary>
    public const string TodayLog = "L";

    /// <summary>Today's one action.</summary>
    public const string TodayAction = "A";

    /// <summary>The window's Settings control.</summary>
    public const string Settings = "S";

    /// <summary>Every key a surface offers, in the order the controls appear on it.</summary>
    public static IReadOnlyList<string> For(string surface) => surface switch
    {
        "Panel" => [PanelLog, PanelAction],
        "Today" => [TodayLog, TodayAction],
        "Window" => [Settings],
        _ => [],
    };

    /// <summary>The surfaces that declare keys. A surface not in this list has none, which is a fact rather than an oversight.</summary>
    public static IReadOnlyList<string> Surfaces { get; } = ["Panel", "Today", "Window"];
}
