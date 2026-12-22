namespace Cadence.DesignSystem.Panel;

/// <summary>
/// A tick that reads as done before it is written, so Undo can take it back (the Mac's <c>PendingTick</c> in
/// <c>AppState.swift</c>, docs/SPEC.md section 4.2). The window is four seconds; the write happens when it passes, when the
/// panel closes, or when the app quits, and a second tick writes the one already waiting rather than losing it.
/// <para>
/// Pure, with the clock passed in, so the four seconds are a fact a test can check instead of a sleep.
/// </para>
/// </summary>
public sealed class PanelTick
{
    /// <summary>How long a tick waits for Undo before it is written (docs/SPEC.md section 4.2).</summary>
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(4);

    private string? _task;
    private DateTimeOffset _since;

    /// <summary>The task whose tick is waiting, or null when nothing is waiting.</summary>
    public string? Task => _task;

    /// <summary>Whether a tick is waiting.</summary>
    public bool Waiting => _task is not null;

    /// <summary>
    /// Ticks a task. The id it returns is the tick that was already waiting and must be written first, or null when nothing
    /// was waiting. Ticking the task that is already waiting changes nothing and returns null, which is the Mac's own guard.
    /// </summary>
    public string? Tick(string task, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrEmpty(task);
        if (_task == task) return null;

        var waiting = _task;
        _task = task;
        _since = now;
        return waiting;
    }

    /// <summary>Takes the waiting tick back. Nothing was written.</summary>
    public void Undo() => _task = null;

    /// <summary>The id to write once the window has passed, or null while it has not.</summary>
    public string? Due(DateTimeOffset now) => _task is not null && now - _since >= Window ? Take() : null;

    /// <summary>
    /// Hands over the waiting id and forgets it, for a caller that writes it itself: a panel closing or the app quitting
    /// writes the tick it is holding rather than dropping it.
    /// </summary>
    public string? Take()
    {
        var task = _task;
        _task = null;
        return task;
    }
}
