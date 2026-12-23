using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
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
    private readonly StackPanel _links = new() { Spacing = CadenceSpace.S2 };
    private readonly TextBlock _linkProblem;
    private Control? _field;
    private readonly StackPanel _titleRow = new() { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S8 };
    private readonly TextBlock _titleProblem;
    private Control? _titleField;
    private CadenceButton? _editTitle;
    private EntryDto? _entry;

    public LogDetail()
    {
        _title = CadenceTypeface.Current.Block(CadenceType.Claim);
        _title.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink);
        _title.TextWrapping = TextWrapping.Wrap;
        _where = CadenceTypeface.Current.Block(CadenceType.Comparison);
        _where.Foreground = CadenceTheme.Current.Brush(CadenceColor.Ink3);

        // The title and its Edit button share a line, and the problem line sits under them: the Mac puts the field in the
        // title's own place and says why a save was refused underneath (LogView.swift:122-175, LogParts.swift:122-174).
        _titleRow.Children.Add(_title);
        _editTitle = new CadenceButton { Kind = ButtonKind.Quiet, Label = Cadence.DesignSystem.Log.TitleEdit.Edit };
        AutomationProperties.SetName(_editTitle, Cadence.DesignSystem.Log.TitleEdit.EditTitle);
        // One button, two jobs: it opens the field and then saves it, and its word says which (the Mac's Edit becoming Done,
        // LogView.swift:199-205). Two buttons would leave the closed one doing nothing while the field was open.
        _editTitle.Click += (_, _) =>
        {
            if (_titleField is null) BeginTitleEdit();
            else SaveTitleField();
        };
        _titleRow.Children.Add(_editTitle);
        _titleProblem = Text(Cadence.DesignSystem.Log.TitleEdit.Empty, CadenceColor.Warn, CadenceType.Comparison);
        _titleProblem.Visibility = Visibility.Collapsed;

        _column.Children.Add(_titleRow);
        _column.Children.Add(_titleProblem);
        _column.Children.Add(_where);
        _column.Children.Add(_rows);
        _column.Children.Add(_links);
        _linkProblem = Text(Cadence.DesignSystem.Log.LinkEdit.NotWeb, CadenceColor.Warn, CadenceType.Comparison);
        _linkProblem.Visibility = Visibility.Collapsed;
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

        _entry = entry;
        _title.Text = Privacy.Title(entry.Title, RowIndex);
        CloseTitleField();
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
        Links(entry);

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

    /// <summary>
    /// The entry's links, each with a way to take it off, then the field that adds one (LogView.swift:560-590). A change is a new
    /// version: the old links stay in the history, which is why removing one is a write rather than a deletion.
    ///
    /// In discreet mode a link is "Link 1" and its address is nowhere - not on the row, and not in the field either, which is why
    /// the field masks what is typed.
    /// </summary>
    private void Links(EntryDto entry)
    {
        _column.Children.Insert(_column.Children.IndexOf(_rows) + 1, Label(Cadence.DesignSystem.Log.LinkEdit.Links));
        _links.Children.Clear();
        for (var i = 0; i < entry.Links.Count; i++)
        {
            var link = entry.Links[i];
            var line = new Grid { ColumnSpacing = CadenceSpace.S8, MinHeight = CadenceSize.ControlToolbar };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var name = Text(Privacy.LinkName(link.Title, link.Url, i), CadenceColor.Ink2);
            name.MaxLines = 1;
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            name.VerticalAlignment = VerticalAlignment.Center;
            line.Children.Add(name);

            var remove = new CadenceButton
            {
                Kind = ButtonKind.Quiet,
                Label = "Remove",
                Height = CadenceSize.ControlToolbar,
            };
            AutomationProperties.SetName(remove, $"Remove {Privacy.LinkName(link.Title, link.Url, i)}");
            var target = link;
            remove.Click += (_, _) => LinkRemoveRequested?.Invoke(target);
            Grid.SetColumn(remove, 1);
            line.Children.Add(remove);
            _links.Children.Add(line);
        }

        var add = new CadenceButton
        {
            Kind = ButtonKind.Quiet,
            Label = Cadence.DesignSystem.Log.LinkEdit.AddLink,
            Height = CadenceSize.ControlToolbar,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        AutomationProperties.SetName(add, $"Add a link to {Privacy.Title(entry.Title, RowIndex)}");
        add.Click += (_, _) => ShowLinkField();
        _links.Children.Add(add);
        _linkProblem.Visibility = Visibility.Collapsed;
        _links.Children.Add(_linkProblem);
    }

    /// <summary>Raised with the title a person typed, once the field's own rule has accepted it.</summary>
    public event Action<string>? TitleSaved;

    /// <summary>
    /// Opens the title as a field, in the place the title was. Return saves, Escape leaves the entry as it was, and a title of
    /// spaces says why rather than closing (the Mac's InlineTitleField, LogParts.swift:122-155).
    /// </summary>
    public void BeginTitleEdit() => ShowTitleField();

    /// <summary>Saves what is in the field, or says why it will not. The same rule the Return key uses.</summary>
    private void SaveTitleField()
    {
        if (_titleField is null) return;
        var typed = _titleField is PasswordBox masked ? masked.Password : ((TextBox)_titleField).Text;
        if (Cadence.DesignSystem.Log.TitleEdit.Problem(typed) is { } problem)
        {
            _titleProblem.Text = problem;
            _titleProblem.Visibility = Visibility.Visible;
            return;
        }

        if (Cadence.DesignSystem.Log.TitleEdit.Clean(typed) is { } title) TitleSaved?.Invoke(title);
        CloseTitleField();
    }

    private void ShowTitleField()
    {
        if (_titleField is not null || _entry is not { } entry) return;
        // Discreet mode uses the platform's masked field, as the link field does: a title shown while it is typed is the leak
        // the mode exists to stop.
        Control field = Discreet
            ? new PasswordBox { Password = entry.Title }
            : new TextBox { Text = entry.Title };
        field.FontSize = CadenceType.Claim.Size;
        CadenceField.Dress(field);
        AutomationProperties.SetName(field, Cadence.DesignSystem.Log.TitleEdit.EditTitle);
        AutomationProperties.SetHelpText(field, Cadence.DesignSystem.Log.TitleEdit.Hint);
        field.KeyDown += (_, args) =>
        {
            if (args.Key == Windows.System.VirtualKey.Escape)
            {
                args.Handled = true;
                CloseTitleField();
                return;
            }

            if (args.Key != Windows.System.VirtualKey.Enter) return;
            args.Handled = true;
            SaveTitleField();
        };

        _title.Visibility = Visibility.Collapsed;
        if (_editTitle is not null)
        {
            _editTitle.Content = Cadence.DesignSystem.Log.TitleEdit.Done;
            AutomationProperties.SetName(_editTitle, "Save the title");
        }
        _titleRow.Children.Insert(0, field);
        _titleField = field;
        field.Loaded += (_, _) => field.Focus(FocusState.Programmatic);
    }

    /// <summary>Puts the title back and takes the field away, leaving the entry as it was.</summary>
    private void CloseTitleField()
    {
        if (_titleField is null) return;
        _titleRow.Children.Remove(_titleField);
        _titleField = null;
        _title.Visibility = Visibility.Visible;
        _titleProblem.Visibility = Visibility.Collapsed;
        if (_editTitle is not null)
        {
            _editTitle.Content = Cadence.DesignSystem.Log.TitleEdit.Edit;
            AutomationProperties.SetName(_editTitle, Cadence.DesignSystem.Log.TitleEdit.EditTitle);
        }
    }

    /// <summary>
    /// The field that adds a link: Return adds it, Escape leaves the entry as it was, and a line under it says which of the two
    /// mistakes was made rather than failing silently (LogView.swift:666-700).
    /// </summary>
    private void ShowLinkField()
    {
        if (_field is not null) return;
        // Discreet mode uses the platform's own masked field: an address shown while it is typed is the leak the mode exists to
        // stop, and a password box is the control Windows already has for that rather than a second one drawn here.
        _field = Discreet ? new PasswordBox() : new TextBox();
        if (_field is TextBox plain) plain.PlaceholderText = Cadence.DesignSystem.Log.LinkEdit.Placeholder;
        if (_field is PasswordBox masked) masked.PlaceholderText = Cadence.DesignSystem.Log.LinkEdit.Placeholder;
        _field.FontSize = CadenceType.Body.Size;
        // The same look as the Inbox's title field, because the Mac uses one field style for both (LogView.swift:683-694).
        CadenceField.Dress(_field);
        AutomationProperties.SetName(_field, Cadence.DesignSystem.Log.LinkEdit.AddLink);
        AutomationProperties.SetHelpText(_field, Cadence.DesignSystem.Log.LinkEdit.CancelHint);
        _field.KeyDown += (_, args) =>
        {
            if (args.Key == Windows.System.VirtualKey.Escape)
            {
                args.Handled = true;
                CloseLinkField();
                return;
            }

            if (args.Key != Windows.System.VirtualKey.Enter) return;
            args.Handled = true;
            var address = _field is PasswordBox masked ? masked.Password : ((TextBox)_field).Text;
            if (Cadence.DesignSystem.Log.LinkEdit.Problem(address) is { } problem)
            {
                _linkProblem.Text = problem;
                _linkProblem.Visibility = Visibility.Visible;
                return;
            }

            LinkAddRequested?.Invoke(address.Trim());
            CloseLinkField();
        };
        _links.Children.Insert(_links.Children.Count - 2, _field);
        _field.Loaded += (_, _) => _field.Focus(FocusState.Programmatic);
    }

    private void CloseLinkField()
    {
        if (_field is null) return;
        _links.Children.Remove(_field);
        _field = null;
        _linkProblem.Visibility = Visibility.Collapsed;
    }

    /// <summary>Raised when a link should be added to the entry on the page. The section does the write.</summary>
    public event Action<string>? LinkAddRequested;

    /// <summary>Raised when one of the entry's links should be taken off. A change is a version, so the section writes it.</summary>
    public event Action<LinkDto>? LinkRemoveRequested;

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
