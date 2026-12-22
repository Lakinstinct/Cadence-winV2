using Cadence.Contracts;

namespace Cadence.DesignSystem.Panel;

/// <summary>One entry of the tray's right-click menu (the Mac's <c>StatusMenuItem</c>).</summary>
public enum StatusMenuKind
{
    LogSomething,
    NextStep,
    OpenCadence,
    Pause,
    Resume,
    NotWorkingToday,
    Settings,
    Quit,
    Separator,
}

/// <summary>An entry: what it is, the words it shows, and the shortcut it carries when it has one.</summary>
public sealed record StatusMenuEntry(StatusMenuKind Kind, string Title, string? Shortcut = null, PanelAction? Action = null);

/// <summary>
/// The tray's right-click menu as data (the Mac's <c>StatusMenuModel</c>, docs/SPEC.md 4.1): Log something, the day's next
/// step, Open Cadence, Pause or Resume capture, Not working today, Settings and Quit. Built from the panel's own content, so
/// the menu and the panel cannot disagree about the day's next step or about whether a day off can be declared. Items that do
/// not apply are left out rather than greyed.
/// </summary>
public static class StatusMenu
{
    /// <summary>
    /// The days off the submenu offers, in the Mac's order, and the kind each one declares. Sick leave is a planned leave day
    /// labelled "sick", which is what the core reads back as sick (DayStory.DayOff.init(kind:label:)); there is no sick kind.
    /// </summary>
    public static readonly IReadOnlyList<(string Label, DayKind Kind, string? DayLabel)> DaysOff =
    [
        ("Leave", DayKind.LeavePlanned, null),
        ("Sick", DayKind.LeavePlanned, "sick"),
        ("Holiday", DayKind.Holiday, null),
    ];

    public static IReadOnlyList<StatusMenuEntry> Items(
        DayState? state, PanelAction? action, bool showsDayOff, bool paused, string pauseUntil, string? captureShortcut = null)
    {
        var problem = state == DayState.StoreProblem;
        var items = new List<StatusMenuEntry>();

        if (!problem) items.Add(new StatusMenuEntry(StatusMenuKind.LogSomething, "Log something", captureShortcut));

        if (action is { } step && step.Kind is PanelActionKind.PlanDay or PanelActionKind.PlanToday or PanelActionKind.WrapUp)
        {
            // The menu names the step; the open count belongs to the panel.
            var title = step.Kind == PanelActionKind.WrapUp ? "Wrap up" : step.Title;
            items.Add(new StatusMenuEntry(StatusMenuKind.NextStep, title, Action: step));
        }

        items.Add(new StatusMenuEntry(StatusMenuKind.OpenCadence, "Open Cadence", "Ctrl+O"));

        var middle = new List<StatusMenuEntry>();
        if (paused) middle.Add(new StatusMenuEntry(StatusMenuKind.Resume, "Resume capture"));
        else if (!problem) middle.Add(new StatusMenuEntry(StatusMenuKind.Pause, $"Pause capture until {pauseUntil}"));
        if (showsDayOff) middle.Add(new StatusMenuEntry(StatusMenuKind.NotWorkingToday, "Not working today"));
        if (middle.Count > 0)
        {
            items.Add(new StatusMenuEntry(StatusMenuKind.Separator, string.Empty));
            items.AddRange(middle);
        }

        items.Add(new StatusMenuEntry(StatusMenuKind.Separator, string.Empty));
        items.Add(new StatusMenuEntry(StatusMenuKind.Settings, "Settings..."));
        items.Add(new StatusMenuEntry(StatusMenuKind.Quit, "Quit Cadence"));
        return items;
    }
}
