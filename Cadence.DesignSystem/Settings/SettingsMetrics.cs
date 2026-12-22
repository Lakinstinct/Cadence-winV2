using Cadence.DesignSystem.Geometry;

namespace Cadence.DesignSystem.Settings;

/// <summary>
/// The two widths Settings keeps, taken from the Mac's <c>SettingsMetrics</c> rather than chosen here: the side list is the
/// prototype's four forty-point steps, and the body never grows past fifteen forty-eight-point steps. Both are computed from
/// the space tokens, so a token change moves them together instead of leaving one behind.
/// </summary>
public static class SettingsMetrics
{
    /// <summary>The side list, as the prototype's <c>.setwrap</c> column: four forty-point steps, 160.</summary>
    public const double NavWidth = CadenceSpace.S40 * 4;

    /// <summary>The body's widest line: the prototype's <c>.setwrap</c> width less the list, fifteen forty-eight-point steps, 720.</summary>
    public const double BodyMaxWidth = CadenceSpace.S48 * 15;
}
