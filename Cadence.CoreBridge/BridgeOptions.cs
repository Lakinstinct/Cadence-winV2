namespace Cadence.Bridge;

/// <summary>
/// How the shell reaches the core. The pipe name is derived from the user and the app instance so two accounts on one
/// machine never meet, and the executable is the one shipped beside the app.
/// </summary>
public sealed record BridgeOptions
{
    /// <summary>The pipe the core is listening on. Set by the app from the store's folder and the user's identity.</summary>
    public string PipeName { get; init; } = "cadence-bridge";

    /// <summary>How long to wait for a connection before reporting that the core is not running.</summary>
    public TimeSpan ConnectTimeout { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>How long to wait before the first retry, doubling to <see cref="MaxReconnectDelay"/>.</summary>
    public TimeSpan ReconnectDelay { get; init; } = TimeSpan.FromMilliseconds(250);

    public TimeSpan MaxReconnectDelay { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The core's executable. When set, the shell starts it if nothing is listening; when null, the shell only connects,
    /// which is what the tests use and what a developer running the core by hand wants.
    /// </summary>
    /// <remarks>
    /// The shell sets this from the core shipped beside it (F-099), so a machine where the logon task is missing, disabled or installed for
    /// another user still works. The lifetime is the bridge's: the started process belongs to it and <see cref="CoreBridge.DisposeAsync"/> is
    /// where it ends, so a shell that exits - including the diagnostics run - leaves no core behind. A core that outlives its shell holds its
    /// own executable open, and an uninstaller then cannot remove it: that is not hypothetical, it is what the installer job hit at 13:07 on
    /// 26 December, with a cadence-core process still running during the uninstall.
    /// </remarks>
    public string? CoreExecutable { get; init; }

    /// <summary>The arguments the shell passes when it starts the core. The pipe name is appended by the shell.</summary>
    /// <remarks>
    /// The flag is not decoration. The core's own parser declares the pipe as an option - <c>--pipe &lt;name&gt;</c>, in
    /// <c>core/Sources/cadence/BridgeCommand.swift</c> - so a bare pipe name after <c>bridge</c> is an unexpected argument and the core
    /// exits at its parser before it opens anything. A fake core in a test takes whatever arguments it is given, which is why the shipped
    /// pair is proved by running the real binary with these arguments rather than by a test of the list alone.
    /// </remarks>
    public IReadOnlyList<string> CoreArguments { get; init; } = new[] { "bridge", "--pipe" };

    /// <summary>
    /// How a core is started when nothing is listening and <see cref="CoreExecutable"/> names one. Null means the bridge only ever connects,
    /// which is what a test wants and what a developer running the core by hand wants (F-099).
    /// </summary>
    public ICoreLauncher? Launcher { get; init; }

    /// <summary>
    /// Where the bridge says what it did about the core: that it started one and with what arguments, that it could not and why, that a
    /// started core never answered, or that there was no core beside the shell to start.
    /// </summary>
    /// <remarks>
    /// The window says "the core is not running" when nothing answered, and the sentence a person needs next is why. Without a sink like this
    /// a launcher that threw - a missing runtime library, a folder this account may not read - read exactly like a machine with no core at all,
    /// and the log said nothing either way. The shell passes its logger here.
    /// </remarks>
    public Action<string>? Note { get; init; }
}
