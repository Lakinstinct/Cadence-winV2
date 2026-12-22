namespace Cadence.DesignSystem.Today;

/// <summary>
/// Stepping through earlier days in Today (docs/SPEC.md section 4.8): the left and right arrows go to the previous or next
/// day and never past today, and leaving Today or crossing the day boundary returns to the live day.
///
/// This is the Mac's <c>Window/Today/DayBrowser.swift</c> with the reading taken out. The Mac's class also owns the read of
/// the shown day; here the caller does the read, so what is left is the part that can be wrong quietly: which day is shown,
/// whether a step is allowed, and when an earlier day is put away. <see cref="CanStep"/> is false when the day cannot be
/// read at all, and then a step does nothing rather than blanking the page.
/// </summary>
public sealed class DayBrowser
{
    private DateOnly? _shown;
    private DateOnly? _anchor;

    /// <summary>Whether an earlier day can be read. Without one, Today stays on the live day (DayBrowser.swift:32).</summary>
    public bool CanStep { get; set; } = true;

    /// <summary>
    /// The earlier day to show while <paramref name="today"/> is the live day, or null for the live day. An earlier day picked
    /// under a live day that has since moved on is not shown: it belongs to the day it was picked under.
    /// </summary>
    public DateOnly? Shown(DateOnly today) => _anchor == today ? _shown : null;

    /// <summary>
    /// One day back for a negative <paramref name="by"/>, forward for a positive one. Reaching today returns to the live day,
    /// which is what makes the arrows stop at today rather than running into a day that has not happened.
    /// </summary>
    /// <returns>Whether the shown day changed, so the caller knows to read again.</returns>
    public bool Step(int by, DateOnly today)
    {
        if (!CanStep || by == 0) return false;
        var from = Shown(today) ?? today;
        var target = from.AddDays(by);
        if (target >= today)
        {
            var changed = _shown is not null;
            BackToToday();
            return changed;
        }

        _anchor = today;
        _shown = target;
        return true;
    }

    /// <summary>Back to the live day, as leaving Today or pressing Escape does.</summary>
    public void BackToToday()
    {
        _anchor = null;
        _shown = null;
    }

    /// <summary>The live day is now <paramref name="today"/>: an earlier day picked under another live day is put away.</summary>
    public void Follow(DateOnly today)
    {
        if (_anchor is not null && _anchor != today) BackToToday();
    }
}
