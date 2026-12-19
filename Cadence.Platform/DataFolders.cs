using Cadence.Security;

namespace Cadence.Platform;

/// <summary>
/// The store's folder and its seven subfolders, the same shape the macOS app keeps so the core finds what it expects:
/// the database, the config, the spool, the jobs, the inbox, the exports, the backups and the logs. On Windows it lives
/// under the user's local app data, never in a synced or network folder, and it is created owner-only.
/// </summary>
public sealed class DataFolders
{
    /// <summary>The subfolders the core reads and writes. Nothing else is created.</summary>
    public static readonly IReadOnlyList<string> Subfolders = new[] { "spool", "jobs", "inbox", "exports", "backups", "logs" };

    private DataFolders(string root)
    {
        Root = root;
        Database = Path.Combine(root, "cadence.db");
        Config = Path.Combine(root, "config.json");
        WindowsSettings = Path.Combine(root, "windows.json");
        Spool = Path.Combine(root, "spool");
        Jobs = Path.Combine(root, "jobs");
        Inbox = Path.Combine(root, "inbox");
        Exports = Path.Combine(root, "exports");
        Backups = Path.Combine(root, "backups");
        Logs = Path.Combine(root, "logs");
        Log = Path.Combine(Logs, "cadence.log");
        Crashes = Path.Combine(Logs, "crashes");
    }

    public string Root { get; }
    public string Database { get; }
    public string Config { get; }
    public string WindowsSettings { get; }
    public string Spool { get; }
    public string Jobs { get; }
    public string Inbox { get; }
    public string Exports { get; }
    public string Backups { get; }
    public string Logs { get; }
    public string Log { get; }
    public string Crashes { get; }

    /// <summary>
    /// The default folder: <c>%LOCALAPPDATA%\Cadence</c> on Windows, and the same idea on other platforms so the tests
    /// can run anywhere. A <c>CADENCE_HOME</c> environment variable wins, which is how the core is pointed at a
    /// development or demo home without touching the real one.
    /// </summary>
    public static DataFolders Default(string? environmentOverride = null)
    {
        var overridden = environmentOverride ?? Environment.GetEnvironmentVariable("CADENCE_HOME");
        if (!string.IsNullOrWhiteSpace(overridden)) return new DataFolders(Path.GetFullPath(overridden));

        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(local))
            local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
        return new DataFolders(Path.Combine(local, AppIdentity.FolderName));
    }

    public static DataFolders At(string root) => new(Path.GetFullPath(root));

    /// <summary>
    /// Creates the folder and its subfolders, then makes them owner-only. Existing folders are left as they are except
    /// for the access rule, which is checked and reported rather than assumed.
    /// </summary>
    public IReadOnlyList<AclOutcome> Ensure(string? accountName = null)
    {
        var outcomes = new List<AclOutcome>();
        Directory.CreateDirectory(Root);
        outcomes.Add(OwnerOnlyAcl.ApplyToDirectory(Root, accountName));
        foreach (var name in Subfolders)
        {
            var path = Path.Combine(Root, name);
            Directory.CreateDirectory(path);
            outcomes.Add(OwnerOnlyAcl.ApplyToDirectory(path, accountName));
        }
        Directory.CreateDirectory(Crashes);
        outcomes.Add(OwnerOnlyAcl.ApplyToDirectory(Crashes, accountName));
        return outcomes;
    }

    /// <summary>True when every folder exists. Does not check the access rule; <see cref="Ensure"/> reports that.</summary>
    public bool Exists()
    {
        if (!Directory.Exists(Root)) return false;
        return Subfolders.All(name => Directory.Exists(Path.Combine(Root, name)));
    }
}
