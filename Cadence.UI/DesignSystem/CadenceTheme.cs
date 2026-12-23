using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace Cadence.UI.DesignSystem;

/// <summary>
/// The tokens as brushes, one source for the whole interface. Every surface asks the theme rather than holding a colour,
/// so a theme change is one notification and no view has a hard-coded value.
///
/// Two rules from the design govern it. Increase Contrast keeps the palette and thickens strokes, rather than letting a
/// Windows contrast theme replace the colours (docs/native-windows/UI-RISKS.md, entry 8), so the app never uses the
/// system's own brushes for its surfaces. And a colour world's dark value is the light one mixed toward black, which the
/// tokens already carry.
/// </summary>
public sealed class CadenceTheme
{
    /// <summary>
    /// The app's one theme. A single window means a single theme, and every component asks this rather than holding a
    /// colour, so a system change reaches all of them through <see cref="Changed"/>.
    /// </summary>
    public static CadenceTheme Current { get; } = new();

    private readonly UISettings _settings = new();
    // High contrast is not on UISettings in the Windows App SDK; it is its own class, with its own change event.
    private readonly AccessibilitySettings _accessibility = new();
    private readonly Dictionary<string, SolidColorBrush> _brushes = new(StringComparer.Ordinal);

    public CadenceTheme()
    {
        // A subscription is best effort. AccessibilitySettings.HighContrastChanged throws COMException 0x80070490 ("Element
        // not found") in a process that has no accessibility service — the capture harness is one — and the same call
        // would throw in the app on a machine where that service is not running. A theme that cannot be told about a
        // contrast change is still a theme; one that throws in its constructor takes the window with it.
        TrySubscribe(() => _settings.ColorValuesChanged += (_, _) => OnChanged(), "colour values");
        TrySubscribe(() => _settings.AdvancedEffectsEnabledChanged += (_, _) => OnChanged(), "effects");
        TrySubscribe(() => _accessibility.HighContrastChanged += (_, _) => OnChanged(), "high contrast");
    }

    private readonly List<string> _unavailable = [];

    /// <summary>What could not be subscribed to, for the diagnostics report. Empty on a machine with every service.</summary>
    public IReadOnlyList<string> Unavailable => _unavailable;

    private void TrySubscribe(Action subscribe, string what)
    {
        try
        {
            subscribe();
        }
        catch (Exception failure) when (failure is System.Runtime.InteropServices.COMException or InvalidOperationException)
        {
            _unavailable.Add($"{what}: {failure.GetType().Name} 0x{failure.HResult:X}");
        }
    }

    /// <summary>Raised when the system's theme, contrast or transparency setting changes.</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Forces the palette for a capture, or leaves it null to follow the system, which is what the app does. The harness cannot
    /// change the machine's theme, so without this a dark sheet could not exist at all and dark was built and never looked at.
    /// </summary>
    public bool? ForcedDark { get; set; }

    public bool IsDark { get; private set; }

    /// <summary>True under a Windows contrast theme. The palette stays; strokes thicken and hairlines strengthen.</summary>
    public bool IncreaseContrast { get; private set; }

    /// <summary>
    /// Forces the reduce-transparency answer for a capture, or leaves it null to follow the system, which is what the app does.
    /// The harness cannot change the machine's effects setting, so without this a sheet of the reduced panel could not exist and
    /// the setting would be built and never looked at - the same gap <see cref="ForcedDark"/> closes for the palette.
    /// </summary>
    public bool? ForcedReduceTransparency { get; set; }

    /// <summary>
    /// Forces Increase Contrast for a capture, or leaves it null to follow the system. The harness cannot turn the machine's contrast
    /// theme on, so without this the third clause of the accessibility row - that band fills gain an edge - could be built and never
    /// looked at, which is the gap <see cref="ForcedDark"/> closes for the palette.
    /// </summary>
    public bool? ForcedContrast { get; set; }

    /// <summary>True when the system asks for less transparency, which makes glass the opaque panel colour.</summary>
    public bool ReduceTransparency
    {
        get
        {
            if (ForcedReduceTransparency is { } forced) return forced;
            try
            {
                return !_settings.AdvancedEffectsEnabled;
            }
            catch (Exception failure) when (failure is System.Runtime.InteropServices.COMException or InvalidOperationException)
            {
                // Without the effects service the honest answer is "do not reduce": glass is the default, and a missing
                // service is not the user asking for less of it.
                return false;
            }
        }
    }

    /// <summary>Reads the system settings again and tells everyone.</summary>
    public void Refresh()
    {
        var foreground = _settings.GetColorValue(UIColorType.Foreground);
        // A dark theme's foreground is light. This is the one place the system's own colour decides anything, and only
        // which way round the palette goes.
        IsDark = ForcedDark ?? foreground.R + foreground.G + foreground.B > 3 * 128;
        if (ForcedContrast is { } forcedContrast)
        {
            IncreaseContrast = forcedContrast;
            _brushes.Clear();
            Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

        try
        {
            IncreaseContrast = _accessibility.HighContrast;
        }
        catch (Exception failure) when (failure is System.Runtime.InteropServices.COMException or InvalidOperationException)
        {
            IncreaseContrast = false;
        }
        _brushes.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // The system's own event: read the settings again, which is also what tells the views.
    private void OnChanged() => Refresh();

    /// <summary>The brush for a token, cached per theme so a screen with many rows shares one brush.</summary>
    public SolidColorBrush Brush(ColorToken token)
    {
        var key = $"{token.Name}|{IsDark}|{IncreaseContrast}";
        if (_brushes.TryGetValue(key, out var brush)) return brush;
        brush = new SolidColorBrush(ToColour(token.Value(IsDark, IncreaseContrast)));
        _brushes[key] = brush;
        return brush;
    }

    /// <summary>
    /// The reduced-transparency ground: the panel colour at alpha 1. The spec says that is what Reduce Transparency draws -
    /// "Glass fallback under Reduce Transparency is the same colour, opaque" (docs/SPEC.md section 6.2) and "opaque
    /// fallback is the same colour at alpha 1" (docs/native-windows/DESIGN-TOKENS.md) - but the token carries alpha 0xDE
    /// because it is also the glass colour, so a brush built straight from it draws 87% opaque. Six surfaces did, and run
    /// 51248237036 measured one of them: the reduced panel drew #F3F3F6 where the spec says #F4F4F6. Every reduced ground
    /// goes through this, so a seventh surface cannot reach the translucent colour by accident.
    /// </summary>
    public SolidColorBrush ReducedGlass
    {
        get
        {
            var key = $"{CadenceColor.Panel.Name}|opaque|{IsDark}|{IncreaseContrast}";
            if (_brushes.TryGetValue(key, out var brush)) return brush;
            brush = new SolidColorBrush(ToColour(ReducedGlassValue(IsDark, IncreaseContrast)));
            _brushes[key] = brush;
            return brush;
        }
    }

    /// <summary>
    /// The same ground as a value, for a sheet that has to state the colour it expects a pixel to be. A capture is a PNG,
    /// so a pixel comes back composited and carries no alpha: a sheet expecting the token's eight-digit literal could never
    /// pass, even against a correct opaque panel.
    /// </summary>
    public static Rgba ReducedGlassValue(bool dark, bool increaseContrast = false)
    {
        var colour = CadenceColor.Panel.Value(dark, increaseContrast);
        return new Rgba(colour.R, colour.G, colour.B, 255);
    }

    /// <summary>The brush for a menu-bar hue on the bar it sits on.</summary>
    public SolidColorBrush BarBrush(BarHue hue, Bar bar) => new(ToColour(hue.On(bar, IncreaseContrast)));

    /// <summary>The brush for a colour world's part, in the theme the app is in.</summary>
    public SolidColorBrush WorldBrush(ColorToken part) => Brush(part);

    /// <summary>A token with its alpha replaced, for a tint over another surface.</summary>
    public SolidColorBrush Tint(ColorToken token, double opacity)
    {
        var colour = token.Value(IsDark, IncreaseContrast);
        return new SolidColorBrush(Windows.UI.Color.FromArgb((byte)Math.Round(Math.Clamp(opacity, 0, 1) * 255), colour.R, colour.G, colour.B));
    }

    public static Windows.UI.Color ToColour(Rgba rgba) => Windows.UI.Color.FromArgb(rgba.A, rgba.R, rgba.G, rgba.B);

    /// <summary>The shadow a floating surface carries. Content never has one.</summary>
    public static ShadowLayer FloatingShadow => ShadowLayer.Floating;
}
