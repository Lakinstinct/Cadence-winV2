namespace Cadence.DesignSystem.Sheets;

/// <summary>Where a row came from, which decides whether it starts ticked.</summary>
public enum PlanRowGroup
{
    /// <summary>A task carried over from yesterday. Ticked, and untickable: leaving it unticked drops it.</summary>
    Carried,

    /// <summary>A suggestion from a source. Unticked until picked.</summary>
    Suggested,

    /// <summary>Already on the plan, or typed here. Always ticked.</summary>
    Added,
}

/// <summary>One line of the morning sheet.</summary>
public sealed record PlanRow(string Id, PlanRowGroup Group, string Title, string? Ticket = null, string? Note = null, string? TaskId = null);

/// <summary>How many tasks a person usually plans, as a range, when the core knows it.</summary>
public readonly record struct PlanUsual(int Low, int High)
{
    public string Range => Low == High ? $"{Low}" : $"{Low} to {High}";
}

/// <summary>
/// What the morning plan sheet holds while you pick (the Mac's <c>Sheets/PlanSheet.swift</c>, <c>PlanSheetModel</c>).
/// It writes nothing until "Start the day": this is the sheet's state, not the store's.
/// <para>
/// Pure, so the whole sheet's behaviour is tested without a window: which rows start ticked, what a toggle does, when the
/// quiet note appears, what the count says, and exactly what the commit is asked for.
/// </para>
/// </summary>
public sealed class PlanSheetModel
{
    /// <summary>More planned tasks than this shows the quiet note.</summary>
    public const int QuietLimit = 7;

    public const string QuietNote = "That is a lot for one day. You can still start, and anything open can move to tomorrow.";

    private readonly List<PlanRow> _rows = [];
    private readonly HashSet<string> _picked = new(StringComparer.Ordinal);
    private int _typed;

    public PlanSheetModel(DateOnly day, IEnumerable<PlanRow> carried, IEnumerable<PlanRow> suggested, IEnumerable<PlanRow> added, PlanUsual? usual)
    {
        Day = day;
        Usual = usual;

        foreach (var row in carried) _rows.Add(row with { Group = PlanRowGroup.Carried });
        foreach (var row in suggested) _rows.Add(row with { Group = PlanRowGroup.Suggested });
        foreach (var row in added) _rows.Add(row with { Group = PlanRowGroup.Added });

        // Carried and added tasks start ticked; a suggestion joins only when it is picked.
        foreach (var row in _rows)
        {
            if (row.Group != PlanRowGroup.Suggested) _picked.Add(row.Id);
        }
    }

    public DateOnly Day { get; }

    /// <summary>Tasks planned per day, usually. Null while there is no range.</summary>
    public PlanUsual? Usual { get; }

    public IReadOnlyList<PlanRow> Rows => _rows;

    /// <summary>The add field's text.</summary>
    public string Draft { get; set; } = string.Empty;

    public IReadOnlyList<PlanRow> RowsIn(PlanRowGroup group) => _rows.Where(row => row.Group == group).ToList();

    public bool IsPicked(PlanRow row) => _picked.Contains(row.Id);

    /// <summary>Carried and suggested rows tick and untick. Added rows are the plan already, so they stay ticked.</summary>
    public void Toggle(string id)
    {
        var row = _rows.FirstOrDefault(candidate => candidate.Id == id);
        if (row is null || row.Group == PlanRowGroup.Added) return;
        if (!_picked.Remove(id)) _picked.Add(id);
    }

    /// <summary>Adds the typed task, ticked. False when the field is empty.</summary>
    public bool AddDraft()
    {
        var title = Draft.Trim();
        if (title.Length == 0) return false;

        _typed++;
        var id = $"typed-{_typed}";
        _rows.Add(new PlanRow(id, PlanRowGroup.Added, title));
        _picked.Add(id);
        Draft = string.Empty;
        return true;
    }

    public int Planned => _rows.Count(row => _picked.Contains(row.Id));

    public bool CanStart => Planned > 0 || Draft.Trim().Length > 0;

    /// <summary>"4 planned. You usually plan 3 to 5, and suggestions only join your plan if you pick them."</summary>
    public string CountNote => Usual is { } usual
        ? $"{Planned} planned. You usually plan {usual.Range}, and suggestions only join your plan if you pick them."
        : $"{Planned} planned. Suggestions only join your plan if you pick them.";

    public bool ShowsQuietNote => Planned > QuietLimit;

    /// <summary>
    /// What the commit is asked for: the picked tasks already in the store, in sheet order, then the titles to add,
    /// suggestions first. Carried tasks left unticked are dropped by the commit.
    /// </summary>
    public (IReadOnlyList<string> Picked, IReadOnlyList<string> Added) CommitRequest()
    {
        var chosen = _rows.Where(row => _picked.Contains(row.Id)).ToList();
        var picked = chosen.Where(row => row.TaskId is not null).Select(row => row.TaskId!).ToList();
        var added = chosen.Where(row => row.TaskId is null).Select(row => row.Title).ToList();
        return (picked, added);
    }
}
