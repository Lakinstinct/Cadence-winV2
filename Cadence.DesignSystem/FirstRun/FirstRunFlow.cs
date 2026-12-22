namespace Cadence.DesignSystem.FirstRun;

/// <summary>
/// First run's six steps (the Mac's <c>FirstRunStep</c>, docs/SPEC.md section 4.6). GitHub, Claude Code and History can be
/// skipped; the other three cannot, because they are the ones that make the app useful.
/// </summary>
public enum FirstRunStep
{
    Welcome,
    YourData,
    GitHub,
    ClaudeCode,
    History,
    Permissions,
}

/// <summary>
/// First run as a flow rather than a screen: which step is showing, what was skipped, and the two commands a person copies.
/// The view draws this; it does not decide it. Nothing here reads or writes the store, so the flow can be tested on its own.
/// </summary>
public sealed class FirstRunFlow
{
    /// <summary>The Mac's own command, unchanged: this side runs the same CLI.</summary>
    public const string ClaudeCodeCommand = "cadence setup claude-code --apply";

    private readonly List<FirstRunStep> _skipped = [];

    public FirstRunFlow(FirstRunStep start = FirstRunStep.Welcome)
    {
        Step = start;
    }

    /// <summary>The step showing.</summary>
    public FirstRunStep Step { get; private set; }

    /// <summary>The steps left without being done, in the order they were skipped.</summary>
    public IReadOnlyList<FirstRunStep> Skipped => _skipped;

    /// <summary>Whether setup was marked finished. Finishing twice is the same as finishing once.</summary>
    public bool Finished { get; private set; }

    /// <summary>The six steps, in order.</summary>
    public static IReadOnlyList<FirstRunStep> Steps { get; } =
    [
        FirstRunStep.Welcome,
        FirstRunStep.YourData,
        FirstRunStep.GitHub,
        FirstRunStep.ClaudeCode,
        FirstRunStep.History,
        FirstRunStep.Permissions,
    ];

    public static string Title(FirstRunStep step) => step switch
    {
        FirstRunStep.Welcome => "Welcome",
        FirstRunStep.YourData => "Your data",
        FirstRunStep.GitHub => "GitHub",
        FirstRunStep.ClaudeCode => "Claude Code",
        FirstRunStep.History => "History",
        FirstRunStep.Permissions => "Permissions",
        _ => throw new ArgumentOutOfRangeException(nameof(step)),
    };

    /// <summary>
    /// The pose Tempo holds on that step, as the core's pose vocabulary names it (the Mac's <c>OB_POSES</c>). The name is
    /// the same string the day story carries, so the same renderer draws it.
    /// </summary>
    public static string Pose(FirstRunStep step) => step switch
    {
        FirstRunStep.Welcome => "welcome",
        FirstRunStep.YourData => "lock",
        FirstRunStep.GitHub => "plug",
        FirstRunStep.ClaudeCode => "laptop",
        FirstRunStep.History => "carry",
        FirstRunStep.Permissions => "raise",
        _ => throw new ArgumentOutOfRangeException(nameof(step)),
    };

    /// <summary>The three steps that offer "Skip for now". The others are why the app works at all.</summary>
    public static bool IsSkippable(FirstRunStep step) =>
        step is FirstRunStep.GitHub or FirstRunStep.ClaudeCode or FirstRunStep.History;

    /// <summary>"Step 3 of 6", for the screen and for a screen reader.</summary>
    public string Progress => $"Step {Steps.ToList().IndexOf(Step) + 1} of {Steps.Count}";

    /// <summary>The October import, with the map that was found. Null when no map was, so no command is offered rather than a guess.</summary>
    public static string? ImportCommand(string? map) =>
        string.IsNullOrWhiteSpace(map)
            ? null
            : $"cadence import genai ~/Downloads/october-usage.csv --map maps/{map} --dry-run";

    /// <summary>The command a step offers to copy, if it offers one.</summary>
    public string? Command(FirstRunStep step, string? map) => step switch
    {
        FirstRunStep.ClaudeCode => ClaudeCodeCommand,
        FirstRunStep.History => ImportCommand(map),
        _ => null,
    };

    /// <summary>The next step, or the end of setup when there is none.</summary>
    public void Next()
    {
        var index = Steps.ToList().IndexOf(Step);
        if (index < 0 || index + 1 >= Steps.Count)
        {
            Finish();
            return;
        }

        Step = Steps[index + 1];
    }

    /// <summary>Back a step. At the first step there is nowhere to go, and nothing happens.</summary>
    public void Back()
    {
        var index = Steps.ToList().IndexOf(Step);
        if (index <= 0) return;
        Step = Steps[index - 1];
    }

    /// <summary>Leaves an optional step without doing it. A step that is not skippable stays where it is.</summary>
    public void Skip()
    {
        if (!IsSkippable(Step)) return;
        if (!_skipped.Contains(Step)) _skipped.Add(Step);
        Next();
    }

    /// <summary>Marks setup finished. Called twice it does nothing the second time.</summary>
    public void Finish()
    {
        Finished = true;
    }
}
