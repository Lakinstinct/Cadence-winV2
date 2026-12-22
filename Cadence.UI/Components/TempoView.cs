using System.Runtime.InteropServices.WindowsRuntime;
using Cadence.Capture;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Tempo;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Cadence.UI.Components;

/// <summary>
/// Tempo, drawn by the same renderer the pose comparison measures against the Mac's references, so what a person sees is
/// what the measurement measures rather than a second drawing that can drift from it.
///
/// The pose is the core's: <see cref="For"/> parses the name the core sent and returns null for one this build does not
/// know. A null is a fact the panel shows as its own note; drawing some other character instead would be the one thing this
/// view exists to prevent.
/// </summary>
public static class TempoView
{
    /// <summary>Pixels per point. Two, so the 44-point slot is drawn at the runner's 2x like the rest of the captures.</summary>
    public const int Scale = 2;

    /// <summary>The character for a pose, or null when the name is not one of the poses this build knows.</summary>
    public static Image? For(string? pose, bool dark) => For(pose, dark, CadenceColor.Card.Value(dark));

    /// <summary>
    /// The character on a named ground. The pose is drawn into a bitmap, so the ground is part of the picture: on the card it is
    /// the card's colour, and on first run's lilac panel it has to be the lilac, or the character arrives in a white box on a
    /// coloured panel.
    /// </summary>
    public static Image? For(string? pose, bool dark, Rgba ground)
    {
        if (string.IsNullOrWhiteSpace(pose)) return null;
        if (!Enum.TryParse<TempoPose.PoseName>(pose, ignoreCase: true, out var name)) return null;

        var canvas = TempoComparison.Render(new TempoSpec { Name = name }, ground, Scale);
        var pixels = canvas.ToBgra();
        var bitmap = new WriteableBitmap(canvas.Width, canvas.Height);
        using (var stream = bitmap.PixelBuffer.AsStream())
        {
            stream.Write(pixels, 0, pixels.Length);
        }

        bitmap.Invalidate();
        return new Image { Source = bitmap, Stretch = Stretch.Uniform };
    }
}
