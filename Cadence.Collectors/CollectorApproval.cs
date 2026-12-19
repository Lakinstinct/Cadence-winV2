using System.Security.Cryptography;
using System.Text;

namespace Cadence.Collectors;

/// <summary>Why a collector command was refused before it ever ran.</summary>
public sealed record CommandRefusal(string Reason);

/// <summary>
/// What a collector is allowed to run, and the digest of exactly that. The rule from the macOS app carries over
/// unchanged: an argument list, never a shell; an absolute path; a fixed environment, plus only the keys the collector
/// declares; and a digest of the approved argv and environment keys, so a later change to either is refused until the
/// person approves it again.
/// </summary>
public static class CollectorApproval
{
    /// <summary>Checks a command before it is offered for approval.</summary>
    public static CommandRefusal? Validate(string name, IReadOnlyList<string> argv)
    {
        if (string.IsNullOrWhiteSpace(name)) return new CommandRefusal("a collector needs a name");
        if (argv.Count == 0) return new CommandRefusal("a collector needs a command");
        var executable = argv[0];
        if (string.IsNullOrWhiteSpace(executable)) return new CommandRefusal("the command has an empty first element");
        if (executable.Contains('\n') || executable.Contains('\r'))
            return new CommandRefusal("the executable path has a line break in it");
        foreach (var argument in argv)
        {
            if (argument.Contains('\0')) return new CommandRefusal("an argument has a null character in it");
        }
        // The shell rule is asked first, on purpose, and it reads a path from either platform. A shell is refused as a
        // shell wherever it is seen: asking the absolute-path rule first would answer a Windows reader of "/bin/sh"
        // with "not an absolute path", which is true there but hides the reason the command was really refused.
        if (LooksLikeShell(executable))
            return new CommandRefusal("a shell would let the command grow past what was approved");
        // Then the path rule, against the platform the collector will actually run on: a POSIX path is not absolute on
        // Windows and could not be started there, so it is refused rather than stored as something that cannot run.
        if (!Path.IsPathFullyQualified(executable))
            return new CommandRefusal("the executable must be an absolute path, so a changed PATH cannot swap it");
        return null;
    }

    /// <summary>
    /// The digest a person approves: the collector's name, its argv in order, and its environment keys in order. Values
    /// are deliberately not in the digest, because they are secrets and the point is to pin the shape, not to store them.
    /// </summary>
    public static string Digest(string name, IReadOnlyList<string> argv, IReadOnlyList<string> envKeys)
    {
        var builder = new StringBuilder();
        builder.Append("collector/1\n").Append(name).Append('\n');
        builder.Append(argv.Count).Append('\n');
        foreach (var argument in argv) builder.Append(argument.Length).Append(':').Append(argument).Append('\n');
        var keys = envKeys.OrderBy(key => key, StringComparer.Ordinal).ToList();
        builder.Append(keys.Count).Append('\n');
        foreach (var key in keys) builder.Append(key.Length).Append(':').Append(key).Append('\n');
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>True when a stored approval still covers this command. A changed argv or a new environment key is a new approval.</summary>
    public static bool IsApproved(string storedDigest, string name, IReadOnlyList<string> argv, IReadOnlyList<string> envKeys) =>
        !string.IsNullOrEmpty(storedDigest) &&
        string.Equals(storedDigest, Digest(name, argv, envKeys), StringComparison.Ordinal);

    /// <summary>
    /// The names that mean "a shell", on either platform. Windows writes them with an extension and Unix does not, so
    /// the extension comes off before the name is compared: bash.exe and bash are the same shell, and so are cmd.exe and
    /// sh.exe. The list is the shells the two platforms ship, plus the ones a developer commonly has on PATH.
    /// </summary>
    private static bool LooksLikeShell(string executable)
    {
        var name = executable.Replace('\\', '/');
        var cut = name.LastIndexOf('/');
        var file = (cut >= 0 ? name[(cut + 1)..] : name).ToLowerInvariant();
        if (file.EndsWith(".exe", StringComparison.Ordinal)) file = file[..^4];
        return file is "sh" or "bash" or "zsh" or "dash" or "ksh" or "fish" or "csh" or "tcsh"
            or "cmd" or "powershell" or "pwsh" or "wsl";
    }
}
