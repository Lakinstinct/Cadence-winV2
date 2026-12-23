using Cadence.Contracts;

namespace Cadence.DesignSystem.Proof;

/// <summary>Where a set of witness codes goes when the codes card's button is pressed.</summary>
public interface IClipboard
{
    void SetText(string text);
}

/// <summary>
/// The codes card's own text, and the button's whole job: one line per code, the day and then the code. It lives here rather
/// than in the section because the section reached the platform clipboard, which no test can drive - so the string was only
/// ever checked by a person clicking the button and pasting. With the clipboard behind <see cref="IClipboard"/> a test holds
/// one, fires the request and reads back exactly what would have been pasted.
/// </summary>
public static class ProofCodes
{
    /// <summary>The codes as text: the day as yyyy-MM-dd, a space, the code, one per line.</summary>
    public static string Text(IEnumerable<WitnessDto> witnesses)
    {
        ArgumentNullException.ThrowIfNull(witnesses);
        return string.Join(
            Environment.NewLine,
            witnesses.Select(witness => $"{witness.Day:yyyy-MM-dd} {witness.Code}"));
    }

    /// <summary>Puts the codes on the clipboard. Nothing to copy is not a copy: an empty range writes nothing at all.</summary>
    public static void Copy(IEnumerable<WitnessDto> witnesses, IClipboard clipboard)
    {
        ArgumentNullException.ThrowIfNull(clipboard);
        var text = Text(witnesses);
        if (text.Length == 0) return;
        clipboard.SetText(text);
    }
}
