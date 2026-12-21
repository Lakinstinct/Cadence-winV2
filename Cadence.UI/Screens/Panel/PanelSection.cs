using Cadence.Contracts;
using Cadence.DesignSystem.Panel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TaskStatus = Cadence.Contracts.TaskStatus;

namespace Cadence.UI.Screens.Panel;

/// <summary>
/// The panel wired to the core: one read of the day, the day turned into <see cref="PanelInput"/>, and the panel drawn from
/// it. The same view serves the tray flyout and the frame's section, so what a screenshot shows is what the tray shows.
/// <para>
/// Two things are not wired yet and are named rather than left as dead controls: Undo, because the Mac's Undo exists to
/// cancel a tick that is waiting, and that waiting state has no home on this side yet; and the one action, which raises
/// <see cref="ActionChosen"/> for the host to answer, because each action opens a different surface and those surfaces are
/// the sheets (B11) that are not built yet.
/// </para>
/// </summary>
public sealed class PanelSection : UserControl, ISection
{
    private readonly ICadenceBridge _bridge;
    private readonly Grid _root = new();

    public PanelSection(ICadenceBridge bridge)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        Content = _root;
    }

    /// <summary>The day the panel is drawn from, once the core has answered.</summary>
    public DayStateDto? Day { get; private set; }

    /// <summary>Why the last read or write failed, while it stands. Shown as the panel's own note.</summary>
    public string? Issue { get; private set; }

    /// <summary>The panel's one action was chosen. The host decides what it opens.</summary>
    public event Action<PanelAction>? ActionChosen;

    /// <summary>The note's button was chosen.</summary>
    public event Action<PanelNoteButton>? NoteChosen;

    /// <summary>"Working after all" was chosen.</summary>
    public event Action? WorkingAfterAllChosen;

    /// <summary>A day off was declared.</summary>
    public event Action<DayState>? DayOffChosen;

    /// <summary>Open Cadence, Insights or Recap was chosen from the footer.</summary>
    public event Action<string>? Opened;

    /// <summary>Reads the day and draws the panel in the frame.</summary>
    public async Task LoadAsync()
    {
        var view = await RenderAsync();
        _root.Children.Clear();
        _root.Children.Add(view);
    }

    /// <summary>
    /// Reads the day and returns a panel to show. The tray flyout calls this every time it opens, so the panel shows the
    /// day as it is rather than as it was when the app started.
    /// </summary>
    public async Task<FrameworkElement> RenderAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var result = await _bridge.GetDayAsync(new DayRequest(Guid.NewGuid().ToString("N"), today));

        if (result is { IsOk: true, Value: { } day })
        {
            Day = day;
            Issue = null;
        }
        else
        {
            Day = null;
            Issue = result.Error?.Message ?? "The core did not answer.";
        }

        var input = InputFrom(Day, today);
        var content = new PanelContent(input);

        var view = new PanelView(content, Handlers());
        return view;
    }

    /// <summary>The day as the panel reads it. Every field is something the core said.</summary>
    private PanelInput InputFrom(DayStateDto? day, DateOnly today)
    {
        var input = new PanelInput
        {
            Date = today,
            Story = day?.Story,
            Issue = Issue,
            Items = day?.Context?.Entries.Count ?? 0,
            StartedAt = Clock(day?.StartedAt),
            SealedAt = Clock(day?.SealedAt),
            Plan = day?.Tasks ?? [],
            // Carried tasks are not on the wire yet: the contract sends the plan, and carrying is a property of a plan that
            // has not been committed. The panel's carried area therefore stays empty until the contract carries them.
            Carried = [],
        };

        return input;
    }

    /// <summary>A local clock time such as "09:41", or null when the core did not send one.</summary>
    private static string? Clock(DateTimeOffset? at) => at?.ToLocalTime().ToString("HH:mm");

    private PanelHandlers Handlers() => new()
    {
        Tick = async id =>
        {
            // An async void handler: nothing awaits it, so it is the one place an exception would go unhandled and take the
            // app down. It is caught and becomes the panel's own note instead.
            try
            {
                var result = await _bridge.ResolvePlanTaskAsync(
                    new ResolvePlanTaskRequest(Guid.NewGuid().ToString("N"), id, TaskResolution.Done));
                if (result is { IsOk: false }) Issue = result.Error?.Message ?? "The tick was not saved.";
                await LoadAsync();
            }
            catch (Exception failure)
            {
                Issue = failure.Message;
                await LoadAsync();
            }
        },
        Log = async text =>
        {
            try
            {
                var result = await _bridge.LogEntryAsync(
                    new CaptureRequestDto(Guid.NewGuid().ToString("N"), text, Day: DateOnly.FromDateTime(DateTime.Now)));
                if (result is { IsOk: false })
                {
                    Issue = result.Error?.Message ?? "The line was not saved.";
                    await LoadAsync();
                    return false;
                }

                Issue = null;
                await LoadAsync();
                return true;
            }
            catch (Exception failure)
            {
                Issue = failure.Message;
                await LoadAsync();
                return false;
            }
        },
        Action = action => ActionChosen?.Invoke(action),
        Note = button => NoteChosen?.Invoke(button),
        WorkingAfterAll = () => WorkingAfterAllChosen?.Invoke(),
        DayOff = state => DayOffChosen?.Invoke(state),
        OpenToday = () => Opened?.Invoke("Today"),
        OpenInsights = () => Opened?.Invoke("Insights"),
        OpenRecap = () => Opened?.Invoke("Recap"),
    };
}
