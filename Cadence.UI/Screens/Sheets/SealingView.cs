using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Motion;
using Cadence.DesignSystem.Sheets;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;
using System.Numerics;

namespace Cadence.UI.Screens.Sheets;

/// <summary>
/// The sealing moment (docs/SPEC.md sections 4.5, 5.3 and 5.7): the sealed world sweeps up over the sheet from its bottom
/// edge, Tempo tucks in under its blanket, and the words say the day is closed.
/// <para>
/// The sweep is a circle centred on the sheet's bottom edge whose diameter grows to twice the sheet's diagonal, over the
/// sweep's 1.40 seconds, with the words fading in and rising 12 as it goes. Reduce Motion shows the end state and no
/// sweep, because motion that confirms is not worth having when a person has asked for less of it.
/// </para>
/// </summary>
public sealed class SealingView : UserControl
{
    public const string Headline = "Sealed.";
    public const string Line = "Everything is accounted for. Rest well.";

    /// <summary>Tempo's pose for this moment.</summary>
    public const string TempoPose = "blanket";

    /// <summary>Tempo stands this tall over the words, as in the design.</summary>
    public const double TempoSize = CadenceSpace.S48 * 2 + CadenceSpace.S24;

    /// <summary>The end state stays on screen this long after the sweep, so the words can be read.</summary>
    public const double Hold = 1.40;

    private readonly Grid _root = new();
    private readonly Grid _ground = new();
    private readonly StackPanel _words = new();
    private CompositionEllipseGeometry? _ellipse;

    private static CadenceTheme Theme => CadenceTheme.Current;

    /// <summary>
    /// The frame the sweep is stopped on, for a capture. Null plays the moment as a person sees it; a number between 0 and 1
    /// draws exactly that frame and nothing else, using the same arithmetic the animation uses, so a sheet of "half way"
    /// is half way rather than a second drawing that merely resembles it.
    /// </summary>
    private readonly double? _freezeAt;

    public SealingView(FrameworkElement? tempo = null, bool settled = false, double? freezeAt = null)
    {
        _freezeAt = freezeAt;
        var world = ColorWorld.Forest;

        _words.Spacing = 0;
        _words.HorizontalAlignment = HorizontalAlignment.Center;
        _words.VerticalAlignment = VerticalAlignment.Center;

        if (tempo is not null)
        {
            tempo.Width = TempoSize;
            tempo.Height = TempoSize;
            tempo.HorizontalAlignment = HorizontalAlignment.Center;
            tempo.Margin = new Thickness(0, 0, 0, CadenceSpace.S8);
            _words.Children.Add(tempo);
        }

        var headline = Block(CadenceType.NumeralLarge, Headline);
        headline.Foreground = Theme.Brush(world.Ink);
        headline.HorizontalAlignment = HorizontalAlignment.Center;
        AutomationProperties.SetHeadingLevel(headline, AutomationHeadingLevel.Level2);
        _words.Children.Add(headline);

        var line = Block(SheetType.SealLine, Line);
        line.Foreground = Theme.Brush(world.Ink);
        line.HorizontalAlignment = HorizontalAlignment.Center;
        line.TextAlignment = TextAlignment.Center;
        line.Margin = new Thickness(0, CadenceSpace.S6, 0, 0);
        _words.Children.Add(line);

        _ground.Background = Theme.Brush(world.Bg);
        _ground.Children.Add(_words);
        _root.Children.Add(_ground);
        Content = _root;

        AutomationProperties.SetName(this, $"{Headline} {Line}");
        AutomationProperties.SetLiveSetting(this, AutomationLiveSetting.Assertive);

        var reduce = !new UISettings().AnimationsEnabled;
        if (_freezeAt is { } frame)
        {
            Loaded += (_, _) => Freeze(frame);
        }
        else if (settled || reduce)
        {
            EndState();
        }
        else
        {
            Loaded += (_, _) => Sweep();
        }
    }

    /// <summary>The moment is over: the wrap-up closes itself.</summary>
    public event Action? Finished;

    /// <summary>How long the whole moment lasts, from the seal to the sheet closing.</summary>
    public static double Duration(bool reduceMotion) => reduceMotion ? Hold : MotionToken.Sweep.DurationSeconds + Hold;

    private void Sweep()
    {
        var width = _root.ActualWidth;
        var height = _root.ActualHeight;
        if (width <= 0 || height <= 0)
        {
            EndState();
            Finish(Duration(reduceMotion: false));
            return;
        }

        // The sweep is a circle centred on the sheet's bottom edge, growing until its far edge has passed the top corners.
        var reach = (float)(Math.Sqrt(width / 2 * (width / 2) + height * height) * 2);
        var visual = ElementCompositionPreview.GetElementVisual(_ground);
        var compositor = visual.Compositor;

        _ellipse = compositor.CreateEllipseGeometry();
        _ellipse.Center = new Vector2((float)(width / 2), (float)height);
        _ellipse.Radius = new Vector2(0, 0);
        visual.Clip = compositor.CreateGeometricClip(_ellipse);

        var radius = compositor.CreateVector2KeyFrameAnimation();
        radius.InsertKeyFrame(1f, new Vector2(reach / 2, reach / 2));
        radius.Duration = TimeSpan.FromSeconds(MotionToken.Sweep.DurationSeconds);
        _ellipse.StartAnimation("Radius", radius);

        var seconds = MotionToken.Sweep.DurationSeconds;
        var easing = new CubicEase { EasingMode = EasingMode.EaseInOut };

        var storyboard = new Storyboard();

        var fade = new DoubleAnimation { From = 0, To = 1, Duration = new Duration(TimeSpan.FromSeconds(seconds)), EasingFunction = easing };
        Storyboard.SetTarget(fade, _words);
        Storyboard.SetTargetProperty(fade, "Opacity");
        storyboard.Children.Add(fade);

        var rise = new DoubleAnimation { From = CadenceSpace.S12, To = 0, Duration = new Duration(TimeSpan.FromSeconds(seconds)), EasingFunction = easing };
        Storyboard.SetTarget(rise, _words);
        Storyboard.SetTargetProperty(rise, "(UIElement.RenderTransform).(TranslateTransform.Y)");
        _words.RenderTransform = new TranslateTransform();
        storyboard.Children.Add(rise);

        _words.Opacity = 0;
        storyboard.Begin();
        Finish(Duration(reduceMotion: false));
    }

    /// <summary>
    /// Draws the sweep at <paramref name="progress"/> (0 to 1) and stops: the same circle, the same easing, the same words.
    /// The radius is the animation's own key frame evaluated at that point, and the words take the cubic ease-in-out the
    /// storyboard applies, so a sheet taken here is the frame a person would have seen.
    /// </summary>
    public void Freeze(double progress)
    {
        var width = _root.ActualWidth;
        var height = _root.ActualHeight;
        if (width <= 0 || height <= 0)
        {
            EndState();
            return;
        }

        var step = Math.Clamp(progress, 0, 1);
        var reach = (float)(Math.Sqrt(width / 2 * (width / 2) + height * height) * 2);
        var visual = ElementCompositionPreview.GetElementVisual(_ground);
        var compositor = visual.Compositor;
        var ellipse = compositor.CreateEllipseGeometry();
        ellipse.Center = new Vector2((float)(width / 2), (float)height);
        ellipse.Radius = new Vector2(reach / 2 * (float)step, reach / 2 * (float)step);
        visual.Clip = compositor.CreateGeometricClip(ellipse);

        // CubicEase, EaseInOut: the same curve the storyboard's DoubleAnimations use for the words.
        var eased = step < 0.5 ? 4 * step * step * step : 1 - Math.Pow(-2 * step + 2, 3) / 2;
        _words.Opacity = eased;
        _words.RenderTransform = new TranslateTransform { Y = CadenceSpace.S12 * (1 - eased) };
    }

    private void EndState()
    {
        // The end state is the sweep's last frame: no clip at all, and the words simply on screen.
        _words.Opacity = 1;
        _words.RenderTransform = new TranslateTransform();
        ElementCompositionPreview.GetElementVisual(_ground).Clip = null;
    }

    /// <summary>
    /// Raises <see cref="Finished"/> when the moment is over. The delay is the whole moment, so the words are on screen for
    /// the hold before the sheet closes.
    /// </summary>
    private void Finish(double seconds)
    {
        var queue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        _ = Task.Delay(TimeSpan.FromSeconds(seconds)).ContinueWith(_ => queue.TryEnqueue(() => Finished?.Invoke()));
    }

    private static TextBlock Block(TypeToken token, string text) => CadenceTypeface.Current.Block(token, text);
}
