namespace Cadence.DesignSystem.Privacy;

/// <summary>
/// Discreet mode's rules (docs/SPEC.md section 6.7): titles become "Task 1" or "Item 1", links become "Link 1" and never put
/// their address on a surface, ticket keys are hidden, and Tempo is not drawn even when it is switched on.
///
/// The Mac keeps these in four places - <c>AppState.title</c>, <c>TodayInput.title</c>, <c>LogContent.shownTitle</c> and
/// <c>LinkTarget</c> - and the four agree because they all call the same idea. Here they are one rule, because a page, a list
/// and a capture sheet that each redact for themselves is how one surface ends up showing a title the other hid.
/// </summary>
public readonly record struct Discreet(bool Enabled)
{
    /// <summary>Discreet mode off: every rule returns what it was given.</summary>
    public static Discreet Off => new(false);

    /// <summary>
    /// A title as a surface may show it. <paramref name="word"/> is "Task" on Today's plan and "Item" in the Log and the
    /// found list, which is the Mac's own split.
    /// </summary>
    public string Title(string text, int index, string word = "Item") =>
        Enabled ? $"{word} {index + 1}" : text;

    /// <summary>A link's name: "Link 1", never its address.</summary>
    public string LinkName(string? title, string url, int index) =>
        Enabled ? $"Link {index + 1}" : string.IsNullOrEmpty(title) ? url : title;

    /// <summary>The address a surface may show, or null when discreet mode is on. The Mac hides the tooltip for the same reason.</summary>
    public string? Address(string? url) => Enabled ? null : url;

    /// <summary>A ticket key. Discreet mode hides it, on every surface that would print one.</summary>
    public string? Ticket(string? key) => Enabled ? null : key;

    /// <summary>Whether Tempo is drawn: on in Settings, and not discreet.</summary>
    public bool Tempo(bool switchedOn) => switchedOn && !Enabled;
}
