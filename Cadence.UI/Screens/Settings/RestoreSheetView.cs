using System.Globalization;
using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Settings;
using Cadence.DesignSystem.Sheets;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.Settings;

/// <summary>
/// Restore, guided (the Mac's <c>RestoreSheet</c>): it lists the backups, says where they are, and never replaces the log.
/// The core refuses a restore from inside the app and says why - overwriting a live store is the one thing the reference
/// product deliberately does not do - so this sheet shows the backups and offers nothing that would overwrite them.
/// </summary>
public sealed class RestoreSheetView : UserControl
{
    /// <summary>How many backups the sheet lists: the newest five, which is what the Mac shows.</summary>
    public const int Listed = 5;

    public RestoreSheetView(IReadOnlyList<BackupDto>? backups, string folder, DateOnly today, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentCulture;

        var frame = new StackPanel { Spacing = 0 };

        var title = Block(CadenceType.Section, "Restore from a backup");
        title.Margin = new Thickness(0, 0, 0, CadenceSpace.S8);
        AutomationProperties.SetHeadingLevel(title, AutomationHeadingLevel.Level2);
        frame.Children.Add(title);

        // The Mac's own sentence, in its words (SettingsSheets.swift:101). This one used to say more - that restoring is copying
        // the file back with Cadence closed - which is true and is not what the Mac says: the sheet states what it will not do
        // and leaves the rest to the person.
        var sentence = Block(
            CadenceType.Body,
            "Restoring never overwrites your log. Cadence cannot restore from inside the app yet, so your backups stay as they are.");
        sentence.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink2);
        sentence.Margin = new Thickness(0, 0, 0, CadenceSpace.S12);
        frame.Children.Add(sentence);

        if (backups is null || backups.Count == 0)
        {
            var none = Block(CadenceType.Body, "There are no backups yet. The first one is made today.");
            none.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink2);
            frame.Children.Add(none);
        }
        else
        {
            foreach (var backup in backups.OrderByDescending(item => item.Day).Take(Listed))
            {
                frame.Children.Add(BackupRow(backup, today, culture));
            }
        }

        var where = Block(CadenceType.SettingsState, folder);
        where.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);
        where.IsTextSelectionEnabled = true;
        where.Margin = new Thickness(0, CadenceSpace.S12, 0, 0);
        frame.Children.Add(where);

        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = CadenceSpace.S8,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, CadenceSpace.S16, 0, 0),
        };
        var done = new CadenceButton { Kind = ButtonKind.Primary, Label = "Done", Height = CadenceSize.ControlSecondary };
        done.Click += (_, _) => Closed?.Invoke();
        footer.Children.Add(done);
        frame.Children.Add(footer);

        Content = new Border
        {
            Width = SheetLayout.Width,
            CornerRadius = new CornerRadius(SheetLayout.Radius),
            Background = CadenceTheme.Current.ReduceTransparency
                ? CadenceTheme.Current.ReducedGlass
                : CadenceTheme.Current.Brush(CadenceColor.Card),
            Padding = new Thickness(SheetLayout.Padding),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Child = frame,
        };
    }

    /// <summary>The sheet is finished.</summary>
    public event Action? Closed;

    /// <summary>A backup's own file should be shown where it lives.</summary>
    public event Action<string>? ShowBackup;

    private UIElement BackupRow(BackupDto backup, DateOnly today, CultureInfo culture)
    {
        var grid = new Grid { ColumnSpacing = CadenceSpace.S12, MinHeight = CadenceSize.SettingsRow };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var day = Block(CadenceType.SettingsRow, DataPane.Day(backup.Day, today, culture));
        day.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(day, 0);
        grid.Children.Add(day);

        var show = new CadenceButton { Kind = ButtonKind.Secondary, Label = "Show in folder", Height = CadenceSize.ControlSecondary };
        show.Click += (_, _) => ShowBackup?.Invoke(backup.Path);
        Grid.SetColumn(show, 1);
        grid.Children.Add(show);
        return grid;
    }

    private static TextBlock Block(TypeToken token, string text)
    {
        var block = CadenceTypeface.Current.Block(token, text);
        block.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink);
        block.TextWrapping = TextWrapping.Wrap;
        return block;
    }
}
