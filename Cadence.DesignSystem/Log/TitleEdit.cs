namespace Cadence.DesignSystem.Log;

/// <summary>
/// The words and the one rule for editing an entry's title (the Mac's <c>TitleEdit</c>, LogContent.swift:335-357): what the
/// button says, what the field says when the words are not enough, and what counts as a title at all. It lives here rather than
/// in the view so the field and anything else that ever offers to rename an entry give the same answer.
/// </summary>
public static class TitleEdit
{
    public const string Edit = "Edit";
    public const string EditTitle = "Edit title";
    public const string Done = "Done";
    public const string Placeholder = "The entry's title";
    public const string Hint = "Return saves a new version. Escape keeps the title as it was.";

    /// <summary>An entry keeps its words: a title of spaces is a refusal, not an empty entry.</summary>
    public const string Empty = "A title needs a few words. Nothing was changed.";

    /// <summary>The words to save, trimmed, or null when there are none.</summary>
    public static string? Clean(string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return null;
        return title.Trim();
    }

    /// <summary>The line to show under the field, or null when the title is one the ledger will take.</summary>
    public static string? Problem(string? title) => Clean(title) is null ? Empty : null;

    /// <summary>
    /// Whether saving would change anything. A title that comes back the same is not a version: the ledger keeps a version per
    /// change, and an edit that changed nothing would put a version in the history that says nothing happened.
    /// </summary>
    public static bool Changes(string? current, string? typed) =>
        Clean(typed) is { } next && !string.Equals(next, current?.Trim(), StringComparison.Ordinal);
}
