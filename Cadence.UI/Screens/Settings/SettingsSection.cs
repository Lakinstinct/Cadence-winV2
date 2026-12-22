using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.Settings;

/// <summary>
/// Settings, wired to the core: it asks for the config, the collectors, the privacy facts and the store facts once, then
/// builds the eight panes from what came back.
///
/// A pane whose facts could not be read says so in the core's words rather than showing a plausible default. That matters
/// most on the privacy pane, where a blank would read as "this app talks to nothing".
/// </summary>
public sealed class SettingsSection : UserControl, ISection
{
    private static readonly string[] Panes =
        ["General", "Reminders", "Capture", "Sources", "Tickets", "Privacy", "Data", "About"];

    private readonly ICadenceBridge _bridge;
    private readonly ContentControl _host = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock _notice;

    public SettingsSection(ICadenceBridge bridge)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        _notice = CadenceTypeface.Current.Block(CadenceType.Body);
        _notice.Foreground = CadenceTheme.Current.Brush(CadenceColor.Warn);
        _notice.TextWrapping = TextWrapping.Wrap;
        _notice.Visibility = Visibility.Collapsed;
        _notice.Margin = new Thickness(CadenceSpace.WindowContent, CadenceSpace.S12, CadenceSpace.WindowContent, 0);

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_notice, 0);
        root.Children.Add(_notice);
        Grid.SetRow(_host, 1);
        root.Children.Add(_host);
        Content = root;
    }

    public async Task LoadAsync()
    {
        var id = Guid.NewGuid().ToString("N");
        var config = await _bridge.GetConfigAsync(new PlainRequest(id));
        var collectors = await _bridge.GetCollectorStatusAsync(new PlainRequest(Guid.NewGuid().ToString("N")));
        var privacy = await _bridge.GetPrivacyFactsAsync(new PlainRequest(Guid.NewGuid().ToString("N")));
        var store = await _bridge.GetStoreFactsAsync(new PlainRequest(Guid.NewGuid().ToString("N")));

        var problems = new List<string>();
        if (!config.IsOk) problems.Add(config.Error!.Message);
        if (!collectors.IsOk) problems.Add(collectors.Error!.Message);
        if (!privacy.IsOk) problems.Add(privacy.Error!.Message);
        if (!store.IsOk) problems.Add(store.Error!.Message);
        _notice.Text = string.Join("\n", problems);
        _notice.Visibility = problems.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

        var panes = new Dictionary<string, IReadOnlyList<(string, string)>>(StringComparer.Ordinal);
        var c = config.Value;
        panes["General"] =
        [
            ("Day starts at", c is null ? NotAnswered : $"{c.DayBoundaryHour:00}:{c.DayBoundaryMinute:00}"),
            ("Wrap-up reminders", c is null || c.WrapTimes.Count == 0 ? NotAnswered : string.Join(", ", c.WrapTimes)),
            ("Notification titles", c is null ? NotAnswered : c.NotificationTitles ? "Shown" : "Hidden"),
            ("Sounds", c is null ? NotAnswered : c.Sounds.ToString()),
        ];
        panes["Reminders"] = c is null
            ? [("Reminders", NotAnswered)]
            : [.. c.Reminders.Select(r => (r.Kind.ToString(), r.At ?? r.After ?? NotAnswered))];
        panes["Capture"] =
        [
            ("Capture hotkey", c is null || c.HotkeyCapture.Length == 0 ? NotAnswered : c.HotkeyCapture),
            ("Quick note hotkey", c is null || c.HotkeyQuickNote.Length == 0 ? NotAnswered : c.HotkeyQuickNote),
            ("Discreet hotkey", c is null || c.HotkeyDiscreet.Length == 0 ? NotAnswered : c.HotkeyDiscreet),
        ];
        panes["Sources"] = collectors.Value is { } list
            ? [.. list.Select(x => (x.Title.Length == 0 ? x.Name : x.Title, $"{x.State} · {x.Reads}"))]
            : [("Sources", NotAnswered)];
        panes["Tickets"] = c is null
            ? [("Ticket rules", NotAnswered)]
            : [("Key pattern", c.Tickets.Pattern), ("Self-initiated", c.Tickets.SelfInitiated), ("Title window", c.Tickets.TitleWindow.ToString())];
        panes["Privacy"] = privacy.Value is { } p
            ?
            [
                ("What the app talks to", p.NetworkSummary.Length == 0 ? NotAnswered : p.NetworkSummary),
                ("Approved sources' network", p.ApprovedSourcesNetwork.Length == 0 ? NotAnswered : p.ApprovedSourcesNetwork),
                ("Isolation", p.Isolated ? "Isolated" : "Not isolated"),
                ("Isolation detail", p.IsolationDetail.Length == 0 ? NotAnswered : p.IsolationDetail),
            ]
            : [("Privacy", NotAnswered)];
        panes["Data"] = store.Value is { } s
            ?
            [
                ("Folder", s.FolderDisplay),
                ("Size", s.Bytes is { } bytes ? $"{bytes / 1024.0 / 1024.0:0.0} MB" : NotAnswered),
                ("Backups", s.Backups.Count.ToString()),
                ("Encrypted at rest", s.EncryptedAtRest ? "Yes" : "No"),
            ]
            : [("Store", NotAnswered)];
        panes["About"] =
        [
            ("Version", typeof(SettingsSection).Assembly.GetName().Version?.ToString() ?? NotAnswered),
            ("Licence", "Apache-2.0"),
            ("Port of", "Cadence by Ashwin Gopalsamy, b720f224"),
        ];

        var view = new SettingsView(Panes, panes);

        // The Reminders pane is the first with a control: the wrap-up times are chips, and each change is written as a patch
        // and then read back, so the pane shows the file rather than what was asked for.
        if (c is not null)
        {
            view.ControlHandlers = ReminderHandlers(c);
            view.Controls = new Dictionary<string, IReadOnlyList<Cadence.DesignSystem.Settings.SettingsRow>>(StringComparer.Ordinal)
            {
                ["Reminders"] = ReminderRows(c),
            };
        }

        _host.Content = view;
    }

    /// <summary>The words a pane uses when the core had nothing to say about a row. Never a plausible default.</summary>
    private const string NotAnswered = "not answered by the core";

    /// <summary>The reminder times the pane offers before any it finds in the config.</summary>
    private static readonly string[] WrapPresets = ["17:00", "17:30", "18:00"];

    private static IReadOnlyList<Cadence.DesignSystem.Settings.SettingsRow> ReminderRows(ConfigDto config) =>
    [
        new Cadence.DesignSystem.Settings.SettingsWrapTimesRow(
            config.WrapTimes,
            Cadence.DesignSystem.Settings.SettingsChips.Shown(WrapPresets, config.WrapTimes)),
        new Cadence.DesignSystem.Settings.SettingsHintRow("Changes are saved as you pick them."),
    ];

    private SettingsView.Handlers ReminderHandlers(ConfigDto config) => new()
    {
        RemoveTime = time => _ = SetWrapTimesAsync(Cadence.DesignSystem.Settings.WrapTimes.Toggle(config.WrapTimes, time)),
        AddTime = (hour, minute) => _ = SetWrapTimesAsync(Cadence.DesignSystem.Settings.WrapTimes.Add(config.WrapTimes, hour, minute)),
    };

    /// <summary>Writes the whole list of times, because a reminder list is a list and a patch of one time would race another.</summary>
    private async Task SetWrapTimesAsync(IReadOnlyList<string> times)
    {
        var reminders = times.Select(time => new ReminderDto(ReminderKind.Wrap, At: time)).ToList();
        var result = await _bridge.SetConfigAsync(new SetConfigRequest(
            Guid.NewGuid().ToString("N"),
            new ConfigPatchDto(Reminders: reminders, WrapTimes: times)));

        if (result is { IsOk: false })
        {
            _notice.Text = result.Error?.Message ?? "The reminder times were not saved.";
            _notice.Visibility = Visibility.Visible;
        }
        else
        {
            _notice.Visibility = Visibility.Collapsed;
        }

        await LoadAsync();
    }
}
