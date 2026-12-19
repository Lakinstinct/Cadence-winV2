using Cadence.Security;

namespace Cadence.Platform;

/// <summary>
/// Writes a file so a reader never sees half of it: the bytes go to a temporary file beside the target, are flushed to
/// disk, and are then swapped into place. The access rule is applied to the new file before the swap, so there is no
/// moment when the real file exists with a wider rule than intended.
/// </summary>
public static class AtomicFile
{
    public static void WriteAllText(string path, string content, string? accountName = null)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
        var temporary = path + ".tmp";
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false)))
        {
            writer.Write(content);
            writer.Flush();
            stream.Flush(flushToDisk: true);
        }
        OwnerOnlyAcl.ApplyToFile(temporary, accountName);
        File.Move(temporary, path, overwrite: true);
    }
}
