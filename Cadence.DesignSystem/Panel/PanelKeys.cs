namespace Cadence.DesignSystem.Panel;

/// <summary>Where the panel's keyboard is (the Mac's <c>PanelFocus</c>): the log field, a plan row, or the "more in Today" line.</summary>
public readonly record struct PanelFocus(PanelFocusKind Kind, string? RowId = null)
{
    public static readonly PanelFocus Log = new(PanelFocusKind.Log);
    public static readonly PanelFocus More = new(PanelFocusKind.More);

    public static PanelFocus Row(string id) => new(PanelFocusKind.Row, id);
}

public enum PanelFocusKind { Log, Row, More }

/// <summary>
/// The panel's row keys as a model (the Mac's own <c>targets</c> and <c>move</c> in <c>PanelView.swift</c>): which rows the
/// keyboard can reach, and where up and down go. Pure, so the order and the edges are tested without a window. Space, Ctrl
/// and Enter are the view's own - a row that is a button already answers them - and Escape belongs to the window.
/// </summary>
public static class PanelKeys
{
    /// <summary>
    /// Rows the keyboard can reach, top to bottom, after the log field. Only a row that can be ticked, or one whose tick is
    /// waiting for Undo, is a target: a sealed plan and a carried list are read, not pressed.
    /// </summary>
    public static IReadOnlyList<PanelFocus> Targets(PanelContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var targets = new List<PanelFocus>();
        foreach (var row in content.Area.Rows)
        {
            if (row.Tickable || row.Held) targets.Add(PanelFocus.Row(row.Id));
        }

        if (content.Area.MoreText is not null) targets.Add(PanelFocus.More);
        return targets;
    }

    /// <summary>
    /// Down goes from the log field to the first row and on down the list; up comes back up and, from the first row, back to
    /// the field when the field can be typed in. Null means the key is not the panel's to answer.
    /// </summary>
    public static PanelFocus? Move(PanelFocus? focus, int step, PanelContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (step == 0) return focus;

        var targets = Targets(content);
        if (targets.Count == 0) return focus;

        var index = focus is { } current ? IndexOf(targets, current) : -1;
        if (index < 0)
        {
            // Nothing focused yet: down starts at the first row, and up has nowhere to come from.
            return step > 0 ? targets[0] : focus;
        }

        if (step > 0) return targets[Math.Min(targets.Count - 1, index + 1)];
        return index == 0
            ? content.LogEnabled ? PanelFocus.Log : focus
            : targets[index - 1];
    }

    /// <summary>Which target a focus is, or -1 when it is the field or nothing.</summary>
    public static int IndexOf(IReadOnlyList<PanelFocus> targets, PanelFocus focus)
    {
        for (var index = 0; index < targets.Count; index++)
        {
            if (targets[index] == focus) return index;
        }

        return -1;
    }
}
