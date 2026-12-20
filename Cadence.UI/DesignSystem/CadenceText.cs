using Cadence.DesignSystem.Fonts;
using Cadence.DesignSystem.Type;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace Cadence.UI.DesignSystem;

/// <summary>
/// Type, from the tokens. One place turns a <see cref="TypeToken"/> into a TextBlock, so every screen gets the same face,
/// size, weight, tracking and line height, and the face can be changed by a setting in one place.
///
/// The face: the Mac's own when it is installed, otherwise the bundled open rounded face for the rounded roles and the
/// system's text face for the rest (docs/native-windows/FONT-STRATEGY.md). The app never presents the substitute as the
/// real thing; the Settings row says which is in use.
/// </summary>
public sealed class CadenceTypeface
{
    /// <summary>The app's one typeface resolution, so Settings can report what every screen is actually set in.</summary>
    public static CadenceTypeface Current { get; } = new();

    private readonly string _rounded;
    private readonly string _text;
    private readonly string _mono;

    public CadenceTypeface(string? roundedOverride = null, string? textOverride = null)
    {
        var installed = InstalledFamilies();
        _rounded = roundedOverride
            ?? (installed.Contains("SF Pro Rounded") ? "SF Pro Rounded" : FontPlan.DefaultRounded.Family);
        _text = textOverride
            ?? (installed.Contains("SF Pro") ? "SF Pro" : FirstInstalled(installed, FontPlan.TextFallbacks));
        _mono = installed.Contains("Geist Mono") ? "Geist Mono" : "Consolas";
    }

    /// <summary>Which face each role group resolved to, so Settings can say it plainly.</summary>
    public (string Rounded, string Text, string Mono) Resolved => (_rounded, _text, _mono);

    public string FamilyFor(Face face) => face switch
    {
        Face.Rounded => _rounded,
        Face.Mono => _mono,
        _ => _text,
    };

    /// <summary>
    /// The weight a role is set in. Windows weighs text on the same 100-to-900 scale the tokens use, so the number passes
    /// straight through, built directly as a <see cref="FontWeight"/>. It is not taken from a constants class: in WinUI
    /// those constants live in a different namespace from the struct, which is a build round to discover.
    /// </summary>
    public FontWeight WeightFor(int weight)
    {
        var clamped = Math.Clamp(weight, 100, 900);
        var rounded = (ushort)(Math.Round(clamped / 100.0, MidpointRounding.AwayFromZero) * 100);
        return new FontWeight { Weight = rounded };
    }

    /// <summary>A TextBlock set in a role. The line height is held exactly, which is what keeps neighbouring cards on one grid.</summary>
    public TextBlock Block(TypeToken token, string text = "")
    {
        var block = new TextBlock
        {
            Text = text,
            FontFamily = new FontFamily(FamilyFor(token.Face)),
            FontSize = token.Size,
            FontWeight = WeightFor(token.Weight),
            CharacterSpacing = token.TrackingInThousandths,
            LineHeight = token.LineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            TextWrapping = TextWrapping.NoWrap,
            IsTextScaleFactorEnabled = false,
        };
        return block;
    }

    /// <summary>The families DirectWrite knows about. Used once at startup, so a missing Mac face costs one lookup.</summary>
    private static HashSet<string> InstalledFamilies()
    {
        // WinUI does not expose the font list, so the registry's installed-font list is read instead: it is what
        // DirectWrite is built from. Both hives matter: a font installed for one user only lives under HKCU, and that
        // is how a person installs a Mac face they already own without an administrator.
        var families = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var keys = new[]
        {
            (Microsoft.Win32.Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts"),
            (Microsoft.Win32.Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts"),
        };
        foreach (var (hive, key) in keys)
        {
            using var root = hive.OpenSubKey(key);
            if (root is null) continue;
            foreach (var name in root.GetValueNames())
            {
                // "SF Pro Rounded Bold (TrueType)" becomes "SF Pro Rounded".
                var cut = name.IndexOf(" (", StringComparison.Ordinal);
                var family = cut > 0 ? name[..cut] : name;
                foreach (var style in new[] { " Bold", " Italic", " Light", " Medium", " Semibold", " Black", " Thin", " Heavy" })
                {
                    if (family.EndsWith(style, StringComparison.OrdinalIgnoreCase)) family = family[..^style.Length];
                }
                families.Add(family.Trim());
            }
        }
        return families;
    }

    private static string FirstInstalled(HashSet<string> installed, IReadOnlyList<string> wanted) =>
        wanted.FirstOrDefault(installed.Contains) ?? wanted[^1];
}
