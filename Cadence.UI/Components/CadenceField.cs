using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Cadence.UI.Components;

/// <summary>
/// The one look for a field that is typed into inside a row: the Mac's <c>InlineTitleField</c> and <c>InlineLinkField</c> are
/// both a plain text field on a rounded track with a focus ring (LogParts.swift:131-155, LogView.swift:683-694). A WinUI
/// TextBox brings its own chrome - a filled box and an accent underline - which turns a row into a form, so it is dressed here
/// once rather than in each screen that needs a field.
/// <para>
/// Two fields on the tree are deliberately not dressed here, and the reason is the same for both: they sit inside a row that
/// is already a bordered track - the wrap-up's note field (WrapUpSheetView.cs:285-320) and Today's log field
/// (TodayView.cs:519-530) - so the Border owns the track and the field has to stay transparent. Dressing them would put a
/// track inside a track. Anywhere else a field is built inside a screen rather than on this class is a bug: the next shared
/// fix will miss it, which is how three fields ended up looking like three apps tonight.
/// </para>
/// </summary>
public static class CadenceField
{
    /// <summary>Dresses a field the way a row's field looks, and gives it the focus ring the design asks for.</summary>
    public static T Dress<T>(T field)
        where T : Control
    {
        ArgumentNullException.ThrowIfNull(field);
        if (field is TextBox boxed) boxed.CornerRadius = new CornerRadius(CadenceRadius.Small);
        if (field is PasswordBox masked) masked.CornerRadius = new CornerRadius(CadenceRadius.Small);
        field.Background = CadenceTheme.Current.Brush(CadenceColor.Track);
        // One transparent pixel of border, so the focus ring does not move the text when it appears.
        field.BorderThickness = new Thickness(1);
        field.BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        field.Padding = new Thickness(CadenceSpace.S8, CadenceSpace.S4, CadenceSpace.S8, CadenceSpace.S4);
        field.GotFocus += (_, _) => field.BorderBrush = CadenceTheme.Current.Brush(CadenceColor.Focus);
        field.LostFocus += (_, _) => field.BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        return field;
    }
}
