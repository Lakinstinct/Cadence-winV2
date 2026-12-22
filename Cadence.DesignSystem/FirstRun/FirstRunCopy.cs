using Cadence.Contracts;

namespace Cadence.DesignSystem.FirstRun;

/// <summary>
/// The words first run says, in one place so the screen has nothing to invent. They are the Mac's, with the two things that
/// are genuinely different said differently: the log lives on this PC rather than this Mac, and encryption at rest is
/// BitLocker's answer rather than FileVault's.
/// </summary>
public static class FirstRunCopy
{
    /// <summary>
    /// How many permissions this side can actually ask for. One: the logon task. The Mac's second - notifications - has no
    /// surface here yet, so the heading counts one rather than promising two and showing one.
    /// </summary>
    public const int PermissionsOnThisSide = 1;

    /// <summary>
    /// The permissions step's heading, counting what is drawn. The Mac's words are "Two small permissions." and they come back
    /// the moment the second one exists; until then the heading matches the screen.
    /// </summary>
    public static string PermissionsHeadline(int shown) => shown switch
    {
        0 => "No permissions to set.",
        1 => "One small permission.",
        _ => $"{shown} small permissions.",
    };

    /// <summary>The permissions step's paragraph, in the singular when there is one.</summary>
    public static string PermissionsBody(int shown) => shown == 1
        ? "It is optional, and you can change it in Settings."
        : "Both are optional, and you can change them in Settings.";

    /// <summary>The step's headline.</summary>
    public static string Headline(FirstRunStep step) => step switch
    {
        FirstRunStep.Welcome => "Hello. I keep time for your work.",
        FirstRunStep.YourData => "Your log lives here.",
        FirstRunStep.GitHub => "Bring in your GitHub work?",
        FirstRunStep.ClaudeCode => "Log your Claude Code sessions?",
        FirstRunStep.History => "Start with some history?",
        FirstRunStep.Permissions => PermissionsHeadline(PermissionsOnThisSide),
        _ => throw new ArgumentOutOfRangeException(nameof(step)),
    };

    /// <summary>The step's paragraph: what it reads and what it sends.</summary>
    public static string Body(FirstRunStep step) => step switch
    {
        FirstRunStep.Welcome =>
            "I log what you plan and what you do, then help you tell the story at review time. Your log stays on this PC. "
            + "This app makes no network calls, and any source you connect runs only a command you approve.",
        FirstRunStep.YourData =>
            "A private folder on this PC, with daily backups. You can read it with the command-line tool whenever you like.",
        FirstRunStep.GitHub => "Merges and reviews can log themselves, if you approve this exact command.",
        FirstRunStep.ClaudeCode =>
            "A small hook records when sessions start and end, and a skill lets Claude log what it did. Nothing from your "
            + "code or prompts is read.",
        FirstRunStep.History =>
            "Bring in October so your usual range starts sooner. Backfilled entries are always labelled as backfilled.",
        FirstRunStep.Permissions => "Both are optional, and you can change them in Settings.",
        _ => throw new ArgumentOutOfRangeException(nameof(step)),
    };

    /// <summary>The small line under the command, when the step has one.</summary>
    public static string Hint(FirstRunStep step) => step switch
    {
        FirstRunStep.ClaudeCode =>
            "Cadence cannot change Claude Code's settings from inside its own process, so run this once in a terminal. "
            + "It saves a backup of your settings first.",
        FirstRunStep.History =>
            "Run it in a terminal with your own export file. The dry run writes nothing; run it again without --dry-run to "
            + "import. It reads only that file and sends nothing.",
        _ => "",
    };

    /// <summary>The GitHub step's line when no source is in <c>config.json</c> yet.</summary>
    public const string GitHubNoSource =
        "There is none yet. Add it whenever you like, and approve it in Settings, Sources.";

    /// <summary>The GitHub step's paragraph when there is no source to offer.</summary>
    public const string GitHubWithoutOffer =
        "Merges and reviews can log themselves through gh, once a GitHub source is in config.json.";

    /// <summary>The primary button's label. The last step finishes rather than continuing.</summary>
    public static string PrimaryTitle(FirstRunStep step) => step switch
    {
        FirstRunStep.Welcome => "Get started",
        FirstRunStep.Permissions => "Finish",
        _ => "Continue",
    };

    /// <summary>
    /// The encryption sentence, from the machine's own answer. Each of the three states says something true: the app never
    /// claims the log is encrypted when it could not read BitLocker.
    /// </summary>
    public static string Encryption(DiskEncryptionState state) => state switch
    {
        DiskEncryptionState.On => "BitLocker is on for this drive, so your log is encrypted at rest.",
        DiskEncryptionState.Off =>
            "BitLocker is off for this drive, so your log is not encrypted at rest. Turn it on in Settings, Privacy & security.",
        _ => "Cadence could not read BitLocker's state. Run manage-bde -status in a terminal to check.",
    };

    /// <summary>Whether that sentence is good news, so the strip can carry its icon as well as its colour.</summary>
    public static bool EncryptionIsGood(DiskEncryptionState state) => state == DiskEncryptionState.On;
}
