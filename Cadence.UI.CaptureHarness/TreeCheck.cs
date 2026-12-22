using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Cadence.UI.CaptureHarness;

/// <summary>
/// What a picture can be asked that a person was being asked instead. The harness already refuses a blank sheet; these are the
/// three things every "I looked at it" pass checks by eye, written down so the run checks them:
///
/// 1. Every visible button says what it is to a screen reader. A button whose visible text is its name and which announces as
///    "button" is the defect the accessibility block exists to prevent, and it is invisible in a picture.
/// 2. Every visible piece of text is inside the sheet. A label drawn at a negative x was clipped off the left edge of the band for
///    two runs because no check looked, and the sheet still passed as "drawn".
/// 3. Nothing visible is zero-sized. An element laid out to nothing is a control that exists in the tree and not on the screen.
///
/// The first rule fails the run. The other two report: they can be wrong about a deliberately clipped or scrolled surface, so they
/// are promoted to failures only once a run's report is clean and the rule has earned it.
/// </summary>
internal static class TreeCheck
{
    public sealed record Result(IReadOnlyList<string> Failures, IReadOnlyList<string> Warnings);

    public static Result Check(FrameworkElement root, IReadOnlyList<string>? expectedNames = null)
    {
        var failures = new List<string>();
        var warnings = new List<string>();
        var found = new HashSet<string>(StringComparer.Ordinal);
        var width = root.ActualWidth;
        var height = root.ActualHeight;
        Walk(root, element =>
        {
            if (element is not FrameworkElement visual || visual.Visibility != Visibility.Visible) return;

            var own = AutomationProperties.GetName(visual);
            if (!string.IsNullOrEmpty(own)) found.Add(own);

            // 1. A button with text but no name.
            if (element is Button button)
            {
                var name = AutomationProperties.GetName(button);
                var text = button.Content as string ?? (button as ContentControl)?.Content?.ToString();
                if (string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(text))
                {
                    failures.Add($"a button reading \"{Trim(text)}\" has no automation name");
                }
            }

            // 3. A visible element laid out to nothing.
            if ((visual.ActualWidth <= 0 || visual.ActualHeight <= 0) && !(element is Panel) && !(element is Border))
            {
                var what = element is TextBlock block && block.Text.Length > 0 ? $"the text \"{Trim(block.Text)}\"" : element.GetType().Name;
                warnings.Add($"{what} is visible but laid out to {visual.ActualWidth:0}x{visual.ActualHeight:0}");
            }

            // 2. Text outside the sheet.
            if (element is TextBlock label && label.Text.Length > 0 && InsideScrollViewer(label) is false && width > 0 && height > 0)
            {
                Rect bounds;
                try
                {
                    bounds = label.TransformToVisual(root).TransformBounds(new Rect(0, 0, label.ActualWidth, label.ActualHeight));
                }
                catch (ArgumentException)
                {
                    return;
                }

                if (bounds.Left < -1 || bounds.Top < -1 || bounds.Right > width + 1 || bounds.Bottom > height + 1)
                {
                    warnings.Add($"the text \"{Trim(label.Text)}\" is drawn outside the sheet " +
                        $"({bounds.Left:0},{bounds.Top:0} to {bounds.Right:0},{bounds.Bottom:0} in {width:0}x{height:0})");
                }
            }
        });

        // 4. The names this sheet is supposed to contain. A row that says "the day's action is drawn" is proven by the control
        // being in the tree under the name it is announced by, which the run can check and a picture cannot.
        foreach (var expected in expectedNames ?? [])
        {
            if (!found.Contains(expected)) failures.Add($"the sheet should contain \"{expected}\" and does not");
        }

        return new Result(failures, warnings);
    }

    private static bool InsideScrollViewer(DependencyObject element)
    {
        for (var parent = VisualTreeHelper.GetParent(element); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is ScrollViewer) return true;
        }

        return false;
    }

    private static void Walk(DependencyObject element, Action<DependencyObject> visit)
    {
        visit(element);
        var count = VisualTreeHelper.GetChildrenCount(element);
        for (var i = 0; i < count; i++) Walk(VisualTreeHelper.GetChild(element, i), visit);
    }

    private static string Trim(string text) => text.Length <= 48 ? text : text[..48] + "...";
}
