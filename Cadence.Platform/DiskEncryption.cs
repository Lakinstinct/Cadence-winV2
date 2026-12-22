using Cadence.Contracts;

namespace Cadence.Platform;


/// <summary>
/// Encryption at rest, read from Windows itself with <c>manage-bde</c> rather than assumed. First run and the Privacy pane
/// both make a promise about the log being encrypted, so the answer comes from the machine: a hard-coded "yes" would be the
/// kind of claim this app exists not to make.
///
/// The state is read without elevation. A machine that refuses the query, or has no BitLocker at all (Windows Home), reads
/// as <see cref="DiskEncryptionState.Unknown"/> and the surface says it could not tell, which is true.
/// </summary>
public static class DiskEncryption
{
    /// <summary>The drive letter a path lives on, as <c>C:</c>. Empty when the path has none.</summary>
    public static string DriveOf(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "";
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(path));
            return root is { Length: >= 2 } && root[1] == ':' ? root[..2] : "";
        }
        catch (Exception failure) when (failure is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return "";
        }
    }

    /// <summary>
    /// Reads the state of <paramref name="drive"/> (<c>C:</c>). <paramref name="run"/> is the process seam, so the parse is
    /// tested with BitLocker's real output off Windows.
    /// </summary>
    public static DiskEncryptionState Read(string drive, Func<string, string[], (int Code, string Output)>? run = null)
    {
        if (string.IsNullOrWhiteSpace(drive) || !OperatingSystem.IsWindows()) return DiskEncryptionState.Unknown;
        var (code, output) = (run ?? ManageBde)(drive, ["-status"]);
        return code == 0 ? Parse(output) : DiskEncryptionState.Unknown;
    }

    /// <summary>
    /// BitLocker's own words: "Conversion Status:    Fully Encrypted" or "Fully Decrypted". Anything else, including a
    /// volume mid-conversion, is unknown - a half-encrypted drive is not a promise kept.
    /// </summary>
    public static DiskEncryptionState Parse(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return DiskEncryptionState.Unknown;
        var text = status.Replace('\u00A0', ' ');
        if (text.Contains("Fully Encrypted", StringComparison.OrdinalIgnoreCase)) return DiskEncryptionState.On;
        if (text.Contains("Fully Decrypted", StringComparison.OrdinalIgnoreCase)) return DiskEncryptionState.Off;
        return DiskEncryptionState.Unknown;
    }

    private static (int Code, string Output) ManageBde(string drive, string[] arguments)
    {
        try
        {
            var info = new System.Diagnostics.ProcessStartInfo("manage-bde.exe")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            foreach (var argument in arguments) info.ArgumentList.Add(argument);
            using var process = System.Diagnostics.Process.Start(info);
            if (process is null) return (-1, "manage-bde could not be started");
            var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            process.WaitForExit(15_000);
            return (process.HasExited ? process.ExitCode : -1, output);
        }
        catch (Exception failure) when (failure is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return (-1, failure.Message);
        }
    }
}
