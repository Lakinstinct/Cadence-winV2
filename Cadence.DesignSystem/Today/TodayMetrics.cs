using Cadence.Contracts;

namespace Cadence.DesignSystem.Today;

/// <summary>
/// The day's four metric cards, as the core sends them (the Mac's <c>TodayInput.metrics</c>: Delivery, Reviews, Day length and
/// Beyond the plan, in that order). This only words what the core answered: the numbers are the core's, and the view draws them.
/// </summary>
public static class TodayMetrics
{
    /// <summary>The order the Mac shows the cards in, named once so a card cannot drift to another slot.</summary>
    public static readonly IReadOnlyList<string> Order = ["Delivery", "Reviews", "Day length", "Beyond the plan"];

    /// <summary>
    /// A value as one line: the number and its unit joined the way the numeral role sets them, with a space when the unit is a
    /// word and no space when it is a mark such as a percent sign or a duration suffix.
    /// </summary>
    public static string Value(IReadOnlyList<DayMetricPartDto>? parts)
    {
        if (parts is null || parts.Count == 0) return "-";

        var text = new System.Text.StringBuilder();
        foreach (var part in parts)
        {
            if (part.Number.Length == 0) continue;
            if (text.Length > 0) text.Append(' ');
            text.Append(part.Number);
            if (part.Unit.Length == 0) continue;
            if (NeedsSpace(part.Unit)) text.Append(' ');
            text.Append(part.Unit);
        }

        return text.Length == 0 ? "-" : text.ToString();
    }

    /// <summary>
    /// The units that hug their number rather than sitting a space away: a duration's "h" and "m", a percentage, a count mark.
    /// Everything else is a word and gets a space, so a card reads "3 reviews" and "4h 20m" rather than "3reviews" or
    /// "4 h 20 m".
    /// </summary>
    private static readonly HashSet<string> Marks = new(StringComparer.Ordinal) { "%", "h", "m", "s", "×", "×/day" };

    /// <summary>Whether a unit is a word (a space before it) rather than a mark that hugs the number.</summary>
    private static bool NeedsSpace(string unit) => !Marks.Contains(unit);

    /// <summary>
    /// The cards to draw, in the Mac's order, keeping any card the core sent that this list does not name at the end rather
    /// than dropping it: a card the shell did not expect is still something the core chose to say.
    /// </summary>
    public static IReadOnlyList<DayMetricDto> InOrder(IReadOnlyList<DayMetricDto>? cards)
    {
        if (cards is null || cards.Count == 0) return [];

        var ordered = new List<DayMetricDto>(cards.Count);
        foreach (var label in Order)
        {
            var match = cards.FirstOrDefault(card => string.Equals(card.Label, label, StringComparison.Ordinal));
            if (match is not null) ordered.Add(match);
        }

        foreach (var card in cards)
        {
            if (!ordered.Contains(card)) ordered.Add(card);
        }

        return ordered;
    }
}
