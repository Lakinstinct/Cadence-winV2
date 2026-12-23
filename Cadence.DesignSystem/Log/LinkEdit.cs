namespace Cadence.DesignSystem.Log;

/// <summary>
/// The words and the one rule for editing an entry's links (the Mac's <c>LinkEdit</c>): what the field is called, what it says
/// when the address is not one, and what counts as a link at all. The rule lives here rather than in the view so the same answer
/// comes back from the field and from anything else that ever offers to add one.
/// </summary>
public static class LinkEdit
{
    public const string AddLink = "Add a link";
    public const string Add = "Add";
    public const string Links = "LINKS";
    public const string Placeholder = "Paste a link";
    public const string CancelHint = "Return adds the link. Escape leaves the entry as it was.";

    /// <summary>An address that was only spaces.</summary>
    public const string Empty = "Paste a link first.";

    /// <summary>Something was typed, but it is not a web address.</summary>
    public const string NotWeb = "A link starts with http:// or https:// and has a host.";

    /// <summary>
    /// Whether a typed address is a link a person can open: http or https, with a host. The Mac's own rule - a bare word or a
    /// <c>mailto:</c> is not a link here, because the only thing this app does with one is hand it to the browser.
    /// </summary>
    public static bool LooksWeb(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return false;
        if (!Uri.TryCreate(address.Trim(), UriKind.Absolute, out var uri)) return false;
        return (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && !string.IsNullOrEmpty(uri.Host);
    }

    /// <summary>The line to show under the field, or null when the address is one the app can add.</summary>
    public static string? Problem(string? address) =>
        string.IsNullOrWhiteSpace(address) ? Empty : LooksWeb(address) ? null : NotWeb;
}
