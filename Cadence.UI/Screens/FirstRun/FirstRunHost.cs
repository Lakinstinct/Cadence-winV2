using Cadence.Contracts;
using Cadence.DesignSystem.Settings;
using Cadence.Platform;

namespace Cadence.UI.Screens.FirstRun;

/// <summary>
/// First run's answers, from the places that own them: the log's folder and the map from the store, BitLocker from Windows,
/// the GitHub source from the core's own collector list, and the login item from the logon task.
///
/// Nothing here decides a step or draws a word. It reads the facts and performs the two actions a step can take - copy a
/// command, approve the GitHub collector - so the view stays a drawing and the app stays thin.
/// </summary>
public sealed class FirstRunHost
{
    private readonly ICadenceBridge _bridge;
    private readonly Func<DataFolders> _folders;
    private readonly StartupTask _startup;

    public FirstRunHost(ICadenceBridge bridge, Func<DataFolders> folders, StartupTask? startup = null)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        _folders = folders ?? throw new ArgumentNullException(nameof(folders));
        _startup = startup ?? new StartupTask(Environment.ProcessPath ?? AppContext.BaseDirectory);
    }

    /// <summary>The folder as a person reads it, with the home directory written out, the way the Mac shows it.</summary>
    public string Folder
    {
        get
        {
            try
            {
                var root = _folders().Root;
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return home.Length > 0 && root.StartsWith(home, StringComparison.OrdinalIgnoreCase)
                    ? "~" + root[home.Length..]
                    : root;
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                return "";
            }
        }
    }

    /// <summary>
    /// The first map in the maps folder, which is what makes the October import possible. Read from the disk rather than
    /// guessed: no map means the step offers no command, which is the truth rather than a filename that will not exist.
    /// </summary>
    public string? Map
    {
        get
        {
            try
            {
                var maps = Path.Combine(_folders().Root, "maps");
                if (!Directory.Exists(maps)) return null;
                var names = Directory.GetFiles(maps).Select(Path.GetFileName).Where(name => name is { Length: > 0 }).Cast<string>().ToList();
                return names.FirstOrDefault(name => name.StartsWith("october", StringComparison.OrdinalIgnoreCase)) ?? names.FirstOrDefault();
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }
    }

    /// <summary>Whether the drive the log lives on is encrypted, read from Windows rather than assumed.</summary>
    public DiskEncryptionState Encryption => DiskEncryption.Read(DiskEncryption.DriveOf(SafeRoot()));

    /// <summary>The login item as Windows answers it, or null when it did not answer.</summary>
    public bool? OpenAtLogin
    {
        get
        {
            var status = _startup.Query();
            return status.UnsupportedPlatform ? null : status.Ok;
        }
    }

    /// <summary>
    /// Everything the screen needs. The GitHub offer is the collector whose builtin is github and which is enabled: its
    /// exact command comes from the core's own status, so what the step shows is what the approval will run.
    /// </summary>
    public async Task<FirstRunFacts> LoadAsync()
    {
        var github = await GitHubAsync();
        return new FirstRunFacts(Folder, Map, Encryption, github.Offer, github.Problem, OpenAtLogin);
    }

    /// <summary>Copies the command to the clipboard. The clipboard is the app's, so this is the one place that touches it.</summary>
    public static void Copy(string text)
    {
        var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
        package.SetText(text);
        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
    }

    /// <summary>Approves the GitHub collector's exact command. Null means it worked; anything else is why it did not.</summary>
    public async Task<string?> ApproveGitHubAsync(FirstRunGitHub offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        var status = await _bridge.GetCollectorStatusAsync(new PlainRequest(Guid.NewGuid().ToString("N")));
        var collector = status.Value?.FirstOrDefault(candidate => candidate.Name == offer.Name);
        if (collector is null) return $"{offer.Name} is no longer in the config, so nothing was approved.";

        var result = await _bridge.ApproveCollectorAsync(
            new ApproveCollectorRequest(Guid.NewGuid().ToString("N"), collector.Name, collector.Argv, collector.EnvKeys));
        return result is { IsOk: false } ? result.Error?.Message ?? "the core refused it" : null;
    }

    /// <summary>Turns the login item on or off. Null means it worked; anything else is why it did not.</summary>
    public string? SetOpenAtLogin(bool on)
    {
        var result = on ? _startup.Register() : _startup.Remove();
        return result.Ok ? null : result.Detail;
    }

    private async Task<(FirstRunGitHub? Offer, string? Problem)> GitHubAsync()
    {
        var config = await _bridge.GetConfigAsync(new PlainRequest(Guid.NewGuid().ToString("N")));
        if (config.Value is null) return (null, null);

        var declared = config.Value.Collectors.FirstOrDefault(collector =>
            collector.Enabled && string.Equals(collector.Builtin, "github", StringComparison.OrdinalIgnoreCase));
        if (declared is null) return (null, null);

        var status = await _bridge.GetCollectorStatusAsync(new PlainRequest(Guid.NewGuid().ToString("N")));
        var collectorStatus = status.Value?.FirstOrDefault(candidate => candidate.Name == declared.Name);
        if (collectorStatus is null)
        {
            // Declared but the core did not report it: the source exists and cannot run, which is what the step says.
            return (null, collectorStatus?.StateText ?? "the core did not report it");
        }

        var host = declared.Env.TryGetValue("GH_HOST", out var value) && value.Length > 0 ? value : "github.com";
        var schedule = declared.EveryMinutes is { } minutes ? $"Every {minutes} minutes." : "On the collector agent's schedule.";
        var command = SourcePane.Command(collectorStatus.Executable, collectorStatus.Argv);
        var approved = collectorStatus.State is not (CollectorState.NeedsApproval or CollectorState.Invalid);
        return (new FirstRunGitHub(collectorStatus.Name, command, host, schedule, approved), null);
    }

    private string SafeRoot()
    {
        try
        {
            return _folders().Root;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }
}
