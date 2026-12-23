using Cadence.Contracts;

namespace Cadence.DesignSystem.Capture;

/// <summary>
/// What a log field holds and what it has asked the parser, in one place, so that setting the line and typing it cannot take
/// different paths.
///
/// This exists because they did, three times. The capture bar parsed on the change event, so a line set in code never parsed and the
/// sheet drew a bar with no chips. The panel was fixed by calling the parse from its own <c>SetLine</c>, and Today was not, so Today's
/// sheet drew a field with no chips and a disabled Log button. Each time the fix went where the fault showed rather than where the rule
/// lives, and the next surface inherited it.
///
/// So the rule is here, as a type: <see cref="SetAsync"/> is the only way the line changes, and it always asks the parser. A caller
/// cannot set a line and skip the parse, because there is no other setter.
/// </summary>
public sealed class LogFieldState
{
    private Func<string, Task<CaptureParseDto?>>? _parse;
    private int _token;

    public LogFieldState(Func<string, Task<CaptureParseDto?>>? parse = null)
    {
        _parse = parse;
    }

    /// <summary>Points the state at a parser, for a field that is given one after it was built.</summary>
    public void ParseWith(Func<string, Task<CaptureParseDto?>>? parse) => _parse = parse;

    /// <summary>The line, as last set.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>The parser's last answer for the line, or null when the line is empty or nothing has been asked yet.</summary>
    public CaptureParseDto? Answer { get; private set; }

    /// <summary>The kind a person picked on the chip, which stays until the line is cleared.</summary>
    public EntryKind? Picked { get; private set; }

    /// <summary>How many times the parser has been asked. A test reads it to prove that setting a line asks, whoever set it.</summary>
    public int Parses { get; private set; }

    /// <summary>
    /// Sets the line and asks the parser. A blank line clears the pick, which is the Mac's rule: clearing the field lets the words
    /// choose the kind again.
    /// </summary>
    public async Task SetAsync(string text)
    {
        Text = text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(Text))
        {
            Answer = null;
            Picked = null;
            return;
        }

        if (_parse is null)
        {
            Answer = null;
            return;
        }

        // A late answer for a line that has moved on is dropped: two sets in a row must not leave the older answer on screen.
        var token = ++_token;
        CaptureParseDto? answer;
        try
        {
            answer = await _parse(Text);
        }
        catch (Exception)
        {
            // A parse that throws does not cost the line: the field draws no chip rather than a kind nobody read.
            answer = null;
        }

        if (token != _token) return;
        Parses++;
        Answer = answer;
    }

    /// <summary>Picks a kind, or takes the pick back with null.</summary>
    public void Pick(EntryKind? kind) => Picked = kind;
}
