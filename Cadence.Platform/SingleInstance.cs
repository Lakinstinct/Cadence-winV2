namespace Cadence.Platform;

/// <summary>
/// One Cadence per user session. The first launch holds an exclusive lock on a file in the store folder; a second launch
/// finds it taken, tells the running app to come to the front, and exits. The lock is a file rather than a named mutex
/// because a named mutex is not portable, and because a lock file left behind by a crash is released by the operating
/// system the moment the process dies, which is exactly the behaviour wanted.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private readonly FileStream? _lock;
    private readonly EventWaitHandle? _activation;
    private readonly CancellationTokenSource? _watcher;
    private bool _disposed;

    private SingleInstance(string lockPath, FileStream? held, EventWaitHandle? activation, CancellationTokenSource? watcher)
    {
        LockPath = lockPath;
        _lock = held;
        _activation = activation;
        _watcher = watcher;
    }

    public string LockPath { get; }

    /// <summary>True when this process is the one that owns the session.</summary>
    public bool IsFirst => _lock is not null;

    /// <summary>Raised on a background thread when a later launch asks this one to show itself.</summary>
    public event Action? ActivationRequested;

    /// <summary>
    /// Tries to become the session's instance. When another instance already holds the lock, the running app is
    /// signalled and the returned object has <see cref="IsFirst"/> false, which the caller uses to exit quietly.
    /// </summary>
    public static SingleInstance Acquire(DataFolders folders, string? eventName = null)
    {
        Directory.CreateDirectory(folders.Root);
        var lockPath = Path.Combine(folders.Root, "instance.lock");
        var name = eventName ?? $"Cadence.{Environment.UserName}.activate";

        FileStream? held = null;
        try
        {
            held = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            held = null;
        }
        catch (UnauthorizedAccessException)
        {
            held = null;
        }

        EventWaitHandle? activation = null;
        CancellationTokenSource? watcher = null;
        if (held is not null && OperatingSystem.IsWindows())
        {
            activation = TryCreateActivation(name);
            if (activation is not null) watcher = new CancellationTokenSource();
        }

        var instance = new SingleInstance(lockPath, held, activation, watcher);
        if (instance.IsFirst && activation is not null && watcher is not null)
        {
            var token = watcher.Token;
            var handle = activation;
            var thread = new Thread(() =>
            {
                while (!token.IsCancellationRequested)
                {
                    if (!handle.WaitOne(250)) continue;
                    if (token.IsCancellationRequested) return;
                    instance.ActivationRequested?.Invoke();
                }
            })
            { IsBackground = true, Name = "cadence-activation" };
            thread.Start();
        }
        return instance;
    }

    /// <summary>
    /// Asks the running instance to show itself. Returns false when there is nothing to signal, which is the honest
    /// answer on a platform with no named events; the caller then exits anyway.
    /// </summary>
    public static bool SignalRunningInstance(string? eventName = null)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var name = eventName ?? $"Cadence.{Environment.UserName}.activate";
        try
        {
            if (!EventWaitHandle.TryOpenExisting(name, out var existing)) return false;
            using (existing) existing.Set();
            return true;
        }
        catch (Exception failure) when (failure is PlatformNotSupportedException or IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            return false;
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static EventWaitHandle? TryCreateActivation(string name)
    {
        try
        {
            return new EventWaitHandle(false, EventResetMode.AutoReset, name);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return null;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _watcher?.Cancel();
        _watcher?.Dispose();
        _activation?.Dispose();
        _lock?.Dispose();
    }
}
