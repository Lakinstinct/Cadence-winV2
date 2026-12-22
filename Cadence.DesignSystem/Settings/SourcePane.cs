using System.Text;
using Cadence.Contracts;

namespace Cadence.DesignSystem.Settings;

/// <summary>
/// The Sources pane (the Mac's <c>SettingsRows.sources</c>): the rule that a source runs only after its exact command is
/// approved, then one row per collector with the command it would run, what it reads, where it stands and the one action
/// that stands offers.
///
/// The state and the action are the core's answer, carried on <see cref="CollectorStatusDto"/>: this pane does not decide
/// whether a source is approved or failing, because a second reading of that rule here could disagree with the one the
/// collector runner obeys.
/// </summary>
public static class SourcePane
{
    /// <summary>The line the pane leads with, in the Mac's words.</summary>
    public const string Rule = "A source only runs after you approve its exact command.";

    /// <summary>What a pane with nothing in it says.</summary>
    public const string Nothing = "No sources yet. Add one to config.json and it appears here for approval.";

    /// <summary>The whole pane: the rule, a problem if the config could not be read, then the sources.</summary>
    public static IReadOnlyList<SettingsRow> Rows(IReadOnlyList<CollectorStatusDto>? collectors, string? problem)
    {
        List<SettingsRow> rows = [new SettingsHintRow(Rule)];

        if (!string.IsNullOrWhiteSpace(problem))
        {
            rows.Add(new SettingsStatusRow("config", $"Sources are off. {problem}", false));
        }

        if (collectors is null || collectors.Count == 0)
        {
            rows.Add(new SettingsHintRow(Nothing));
            return rows;
        }

        foreach (var collector in collectors) rows.Add(Row(collector));
        return rows;
    }

    /// <summary>One source: its name, the command it would run, what it reads, its state and the action it offers.</summary>
    public static SettingsSourceRowData Row(CollectorStatusDto collector)
    {
        ArgumentNullException.ThrowIfNull(collector);
        return new SettingsSourceRowData(
            collector.Name,
            collector.Title.Length == 0 ? collector.Name : collector.Title,
            Command(collector.Executable, collector.Argv),
            collector.Reads,
            collector.EnvKeys ?? [],
            collector.StateText,
            collector.State,
            collector.Action);
    }

    /// <summary>
    /// The variables the command reads, named rather than counted: a person approving a command is entitled to see what it
    /// will be given. Empty when the core named none, so the sheet says nothing rather than claiming there are none.
    /// </summary>
    public static string EnvironmentLine(IReadOnlyList<string>? keys)
    {
        if (keys is null || keys.Count == 0) return string.Empty;
        return keys.Count == 1
            ? $"Reads one variable: {keys[0]}"
            : $"Reads these variables: {string.Join(", ", keys)}";
    }

    /// <summary>The button a row offers, in the Mac's words.</summary>
    public static string ActionLabel(SourceAction action) => action switch
    {
        SourceAction.Approve => "Approve",
        SourceAction.RunNow => "Run now",
        _ => "Details",
    };

    /// <summary>
    /// The exact command, as the approval will run it: the executable and every argument, each quoted when it would
    /// otherwise split into two words. This is the text a person approves, so a missing quote is the difference between
    /// approving one command and approving another.
    /// </summary>
    public static string Command(string executable, IReadOnlyList<string> argv)
    {
        ArgumentNullException.ThrowIfNull(executable);
        if (argv is null || argv.Count == 0) return Quote(executable);

        var text = new StringBuilder(Quote(executable));
        foreach (var argument in argv) text.Append(' ').Append(Quote(argument));
        return text.ToString();
    }

    private static string Quote(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length > 0 && value.All(character => !char.IsWhiteSpace(character) && character != '"')) return value;
        return "\"" + value.Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
    }
}
