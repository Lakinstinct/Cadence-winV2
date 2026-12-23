namespace Cadence.DesignSystem.Inbox;

/// <summary>What one key does in the inbox's inline title field.</summary>
public enum TitleKeyAction
{
    /// <summary>Not one of the two keys, or nothing to do with it.</summary>
    None,
    /// <summary>Return: the title is saved as typed.</summary>
    Save,
    /// <summary>Escape: the title stays as it was.</summary>
    Cancel,
}

/// <summary>
/// The inline title field's two keys, as a rule rather than as a branch inside a key handler (the Mac's InlineTitleField): Return
/// saves, Escape leaves the title as it was. It lives here because the handler that used to hold it cannot be reached by a test -
/// the field is a WinUI control - so the sentence under the field, "Return saves the title. Escape leaves it as it was.", was a
/// promise with nothing behind it. The rule has both directions, and the empty title, which is refused where it is typed rather
/// than by a round trip to the core.
/// </summary>
public static class InlineTitle
{
    /// <summary>The title as it should be saved: the field's text without the space a person leaves at either end.</summary>
    public static string Clean(string? text) => (text ?? string.Empty).Trim();

    /// <summary>What the key does, given the field's text and whether an entry is being edited at all.</summary>
    public static TitleKeyAction For(bool escape, bool enter, string? text, bool editing)
    {
        if (escape) return TitleKeyAction.Cancel;
        if (!enter) return TitleKeyAction.None;
        if (!editing) return TitleKeyAction.None;
        return Clean(text).Length == 0 ? TitleKeyAction.None : TitleKeyAction.Save;
    }
}
