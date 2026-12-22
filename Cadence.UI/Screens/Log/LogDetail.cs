using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.Log;

/// <summary>
/// One entry's detail (the Mac's <c>Log/LogContent.swift</c> detail and <c>LogView.swift</c>'s details pane): what the entry
/// says, where it came from, and every version of it with the actor that made it. Edits add a version and nothing is
/// overwritten, so the list is the entry's whole history rather than its last state.
/// </summary>
public sealed class LogDetail : UserControl
{
    private readonly StackPanel _column = new() { Spacing = CadenceSpace.S12 };
    private readonly TextBlock _title;
    private readonly TextBlock _where;
    private readonly StackPanel _rows = new() { Spacing = CadenceSpace.S6 };
    private readonly StackPanel _versions = new() { Spacing = CadenceSpace.S6 };

    public LogDetail()
    {
        _title = CadenceTypeface.Current.Block(CadenceType.Claim);
        _title.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink);
        _title.TextWrapping = TextWrapping.Wrap;
        _where = CadenceTypeface.Current.Block(CadenceType.Comparison);
        _where.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);

        _column.Children.Add(_title);
        _column.Children.Add(_where);
        _column.Children.Add(_rows);
        _column.Children.Add(Label("VERSIONS"));
        _column.Children.Add(_versions);
        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _column,
            Padding = new Thickness(CadenceSpace.WindowContent),
        };
    }

    /// <summary>
    /// Discreet mode (docs/SPEC.md 6.7): the title becomes "Item n", a link becomes "Link n", and no address is printed. The
    /// index is the row's place in its day, which the list knows and hands over.
    /// </summary>
    public bool Discreet { get; set; }

    /// <summary>The row's place in its day, so a discreet title matches the row that opened this.</summary>
    public int RowIndex { get; set; }

    private Cadence.DesignSystem.Privacy.Discreet Privacy => new(Discreet);

    /// <summary>Draws one entry. `versions` is the core's own history, oldest first; an empty list says so rather than
    /// pretending the entry has none.</summary>
    public void Show(EntryDto entry, IReadOnlyList<EntryVersionDto> versions)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(versions);

        _title.Text = Privacy.Title(entry.Title, RowIndex);
        // The words, not the enum's names: "PR merged", "AI", not "PrMerged", "Ai".
        var family = EntryWords.FamilyName(entry.Family);
        var kind = EntryWords.KindName(entry.Kind);
        _where.Text = entry.OccurredAt is { } at
            ? $"{entry.Day:ddd d MMM yyyy} at {at:HH:mm} · {family} · {kind}"
            : $"{entry.Day:ddd d MMM yyyy} · {family} · {kind}";

        _rows.Children.Clear();
        Row("Origin", EntryWords.OriginName(entry.Origin));
        if (Privacy.Ticket(entry.Ticket?.Key) is { } key)
        {
            Row("Ticket", entry.Ticket!.SelfInitiated ? $"{key} (self-started)" : key);
        }
        if (!string.IsNullOrEmpty(entry.Note)) Row("Note", entry.Note!);
        Row("Status", EntryWords.StatusName(entry.Status));
        if (entry.Links.Count > 0)
        {
            // A link is "Link 1" in discreet mode and its address is nowhere: not in the row, and not in a tooltip either.
            Row("Links", string.Join(", ", entry.Links.Select((l, i) => Privacy.LinkName(l.Title, l.Url, i))));
        }

        _versions.Children.Clear();
        if (versions.Count == 0)
        {
            _versions.Children.Add(Text("No versions recorded."));
            return;
        }
        foreach (var version in versions)
        {
            var line = new StackPanel { Spacing = CadenceSpace.S2 };
            line.Children.Add(Text($"v{version.Version} · {version.Actor} · {version.At:ddd d MMM HH:mm}"));
            if (!string.IsNullOrEmpty(version.Change)) line.Children.Add(Text(version.Change));
            _versions.Children.Add(line);
        }
    }

    private void Row(string label, string value)
    {
        var row = new Grid { ColumnSpacing = CadenceSpace.S8 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var name = Label(label);
        row.Children.Add(name);
        var text = Text(value);
        text.TextWrapping = TextWrapping.Wrap;
        Grid.SetColumn(text, 1);
        row.Children.Add(text);
        _rows.Children.Add(row);
    }

    private static TextBlock Label(string text) => Text(text, CadenceColor.Ink3, CadenceType.Label);

    private static TextBlock Text(string text, ColorToken? colour = null, TypeToken? type = null)
    {
        var block = CadenceTypeface.Current.Block(type ?? CadenceType.Body, text);
        block.Foreground = CadenceTheme.Current.Brush(colour ?? CadenceColor.Ink2);
        return block;
    }
}
