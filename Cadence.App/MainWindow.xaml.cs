using Cadence.Platform;
using Cadence.UI.Screens;
using Cadence.UI.Screens.Inbox;
using Cadence.UI.Screens.Insights;
using Cadence.UI.Screens.Log;
using Cadence.UI.Screens.Proof;
using Cadence.UI.Screens.Recap;
using Cadence.UI.Screens.Settings;
using Cadence.UI.Screens.Today;
using Microsoft.UI.Xaml;
using Windows.ApplicationModel.DataTransfer;

namespace Cadence.App;

/// <summary>
/// The Phase 1 shell: one window that shows what the app actually found on this machine, so a build can be checked
/// without a single invented screen. The real surfaces arrive in Phase 3 and Phase 5, from the design system and the
/// view models the other half owns; nothing here pretends to be one of them.
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly Shell _shell;
    private WindowFrame? _frame;
    private bool _notificationsNoticeDismissed;

    public MainWindow(Shell shell)
    {
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
        InitializeComponent();
        Title = "Cadence";
        // The proof's file pickers need the window's handle, and the design-system project cannot reach the app to ask.
        ProofFileDialogs.Window = WinRT.Interop.WindowNative.GetWindowHandle(this);
        AppWindow.Resize(new Windows.Graphics.SizeInt32(760, 560));
        if (_shell.IsCoreRunning)
        {
            // The core answered, so the window is the app: first run the first time, then the frame with Today in it.
            if (_shell.Settings.SetupCompleted) ShowApp();
            else ShowFirstRun();
            return;
        }

        // No core: the window says what this build found instead of drawing a day it does not have.
        SubtitleText.Text = "Native Windows shell. No WebView, no browser control, no network code in this process.";
        FooterText.Text = "The core is not running, so there is no day to show. The log below says why.";
        Refresh();
    }

    /// <summary>
    /// The frame, with Today in it. A section is registered here by the commit that builds it, so the toolbar never offers
    /// a place to go that leads nowhere.
    /// </summary>
    private void ShowApp()
    {
        var frame = new WindowFrame();
        frame.Register("Today", () =>
        {
            var today = new TodaySection(
                _shell.Bridge,
                () => _shell.Settings.EffectivePreferences.ShowStreak,
                () => _shell.Settings.EffectivePreferences.ShowTempo,
                frame.Open,
                () => _shell.Settings.EffectivePreferences.Discreet);
            // A write that fails is the window's to say: Today asks the frame for its notice row instead of drawing a second
            // banner under the toolbar.
            today.Notice = frame.ShowNotice;
            // A sheet the day's action opens belongs to the window: the frame hosts it over everything, and Escape closes it.
            today.SheetRequested += frame.ShowSheet;
            today.SheetClosed += frame.HideSheet;
            return today;
        });
        frame.Register("Log", () => new LogSection(_shell.Bridge, () => _shell.Settings.EffectivePreferences.Discreet));
        frame.Register("Insights", () => new InsightsSection(_shell.Bridge));
        frame.Register("Recap", () => new RecapSection(_shell.Bridge));
        frame.Register("Panel", () => new Cadence.UI.Screens.Panel.PanelSection(
            _shell.Bridge,
            () => _shell.Settings.EffectivePreferences.ShowTempo,
            cue => _shell.Sounds.Play(cue),
            () => _shell.MilestonesPlayed(),
            played => _shell.RecordMilestones(played),
            () => _shell.Settings.EffectivePreferences.Discreet));
        frame.Register("Proof", () => new ProofSection(_shell.Bridge));
        frame.Register("Inbox", () => new InboxSection(
            _shell.Bridge, () => _shell.Settings.EffectivePreferences.Discreet));
        frame.Register("Settings", () => new SettingsSection(_shell.Bridge, SettingsFor()));
        frame.Open("Today");
        _frame = frame;
        ShowNotificationsNotice(frame);
        Content = frame;
    }

    /// <summary>
    /// The count waiting in the Inbox, on the toolbar's own segment. The app already reads the day for the tray mark, and the
    /// count is part of that same read, so the badge and the Inbox page cannot disagree about how much is waiting.
    /// </summary>
    public void SetInboxCount(int? count) => _frame?.SetInboxCount(count);

    /// <summary>
    /// Rebuilds the section that is showing. Discreet mode changes while the window is open - it is the mode you turn on with a
    /// call starting - so the page on screen has to be redacted now rather than the next time it is opened. Sections are built
    /// from their factories on every open, so re-opening is the whole rebuild.
    /// </summary>
    public void Rerender() => _frame?.Open(_frame.OpenSection ?? "Today");

    /// <summary>Opens a section by name, for the tray's menu and anything else outside the toolbar.</summary>
    public void Open(string section)
    {
        _frame?.Open(section);
        Activate();
    }

    /// <summary>
    /// The notice at the top of the window when Windows will not deliver notifications: reminders cannot reach this person, and
    /// the tray icon is what still shows a wrap-up is due. It is put away for this launch only, as on the Mac, because the next
    /// launch is another day whose wrap-up may also not arrive.
    /// </summary>
    private void ShowNotificationsNotice(WindowFrame frame)
    {
        if (_notificationsNoticeDismissed) return;

        var capability = _shell.Notifications.Capability;
        if (!Cadence.DesignSystem.Notifications.NotificationsOffBanner.ShouldShow(capability)) return;

        frame.ShowNotice(new NotificationsOffBanner(
            capability!,
            openSettings: () => _ = Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:notifications")),
            dismiss: () =>
            {
                _notificationsNoticeDismissed = true;
                frame.ShowNotice(null);
                LogLine("notifications: the notice was put away for this launch; reminders are still off in Windows.");
            }));
    }

    /// <summary>
    /// First run: the card, its facts and its answers all live in the design system's own screen, so the window's part is to
    /// show it and to open the day when it says it finished. Finishing writes the flag first, so the next launch opens the
    /// day; a write that fails is logged and the day still opens, rather than the person being held on a finished card.
    /// </summary>
    private void ShowFirstRun()
    {
        var screen = new Cadence.UI.Screens.FirstRun.FirstRunScreen(_shell.Bridge, () => _shell.Folders);
        screen.LastProblem += message => LogLine($"first run: {message}");
        screen.Finished += () =>
        {
            try
            {
                _shell.MarkSetupCompleted();
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                LogLine($"first run: setup was not recorded, so it will be offered again: {failure.Message}");
            }
            ShowApp();
        };

        Content = screen;
    }

    /// <summary>Where first run's problems go: the app's own log, so a refused logon task is visible rather than lost.</summary>
    private void LogLine(string message)
    {
        try
        {
            File.AppendAllText(_shell.LogPath, $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // A log that cannot be written is not a reason to fail the screen.
        }
    }

    /// <summary>
    /// What the Settings panes may ask of the app: whether Cadence starts at login, which is the logon task, and the Windows
    /// preferences, which live in windows.json. A task that cannot be read on this platform answers null, so the pane says
    /// Windows did not say rather than that the setting is off.
    /// </summary>
    private SettingsSurface SettingsFor()
    {
        var login = new StartupTask(Environment.ProcessPath ?? AppContext.BaseDirectory);
        return new SettingsSurface
        {
            LoginItem = () =>
            {
                var query = login.Query();
                return query.UnsupportedPlatform ? null : query.Ok;
            },
            SetLoginItem = on =>
            {
                var result = on ? login.Register() : login.Remove();
                return result.Ok ? null : result.Detail;
            },
            NotificationDelivery = () => _shell.Notifications.Capability,
            Preferences = () => _shell.Settings.EffectivePreferences,
            SavePreferences = preferences =>
            {
                try
                {
                    _shell.SavePreferences(preferences);
                    return null;
                }
                catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
                {
                    return failure.Message;
                }
            },
        };
    }

    private void Refresh()
    {
        StatusText.Text = _shell.Diagnostics();
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e) => _shell.OpenStoreFolder();

    private void CopyDiagnostics_Click(object sender, RoutedEventArgs e)
    {
        var package = new DataPackage();
        package.SetText(_shell.Diagnostics());
        Clipboard.SetContent(package);
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();
}
