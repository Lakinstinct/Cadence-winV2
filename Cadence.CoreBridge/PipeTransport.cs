using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Text;
using System.Text.Json.Nodes;

namespace Cadence.Bridge;

/// <summary>Raised inside the bridge when the pipe cannot be reached. It never escapes to a caller as an exception.</summary>
public sealed class BridgeUnavailableException : Exception
{
    public BridgeUnavailableException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>
/// The line-delimited JSON-RPC connection to the core. One reader task drains the pipe and hands each reply to the call
/// waiting for its id, and each notification to the stream's subscribers. Writes are serialised. A dropped connection
/// fails every waiting call with a typed error and lets the next call reconnect, so a restarted core does not require a
/// restarted app.
/// </summary>
public sealed class PipeTransport : IAsyncDisposable
{
    private readonly BridgeOptions _options;
    private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonObject>> _pending = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _writeGate = new(1, 1);
    private readonly SemaphoreSlim _connectGate = new(1, 1);
    private readonly object _connectionGate = new();
    private NamedPipeClientStream? _pipe;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private CancellationTokenSource? _readerCancellation;
    private Task? _readerTask;
    private ICoreProcess? _core;
    private bool _saidThereIsNoCoreToStart;
    private bool _disposed;

    public PipeTransport(BridgeOptions options) => _options = options ?? throw new ArgumentNullException(nameof(options));

    /// <summary>Raised for every message from the core that is not a reply: today, only store changes.</summary>
    public event Action<JsonObject>? NotificationReceived;

    public bool IsConnected
    {
        get
        {
            lock (_connectionGate) return _pipe is { IsConnected: true };
        }
    }

    /// <summary>Connects if there is no live connection. Returns false when the core is not listening.</summary>
    public async Task<bool> EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (IsConnected) return true;
        lock (_connectionGate)
        {
            if (_disposed) return false;
        }

        // Two calls starting together must not both open a pipe: the second would connect to a server that is already
        // talking to the first, fail, and report a core that is in fact running.
        await _connectGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (IsConnected) return true;
            return await ConnectCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _connectGate.Release();
        }
    }

    private async Task<bool> ConnectCoreAsync(CancellationToken cancellationToken)
    {
        var pipe = await TryOpenAsync(_options.ConnectTimeout, cancellationToken).ConfigureAwait(false);
        if (pipe is not null)
        {
            Attach(pipe);
            return true;
        }

        // Nothing was listening. If the options name a core and a way to start one, start it and keep trying for as long as the caller was
        // willing to wait: that is what makes a machine without the logon task work (F-099), and it is the difference between a window that
        // says "the core is not running" and one that shows a day.
        if (!await StartCoreAsync(cancellationToken).ConfigureAwait(false)) return false;

        var deadline = DateTime.UtcNow + _options.ConnectTimeout;
        while (DateTime.UtcNow < deadline)
        {
            pipe = await TryOpenAsync(TimeSpan.FromMilliseconds(250), cancellationToken).ConfigureAwait(false);
            if (pipe is not null)
            {
                Attach(pipe);
                return true;
            }
            await Task.Delay(100, cancellationToken).ConfigureAwait(false);
        }
        _options.Note?.Invoke(
            $"the core was started but nothing answered on the pipe within {_options.ConnectTimeout.TotalSeconds:0.#} seconds");
        return false;
    }

    /// <summary>Opens the pipe once, or returns null when nothing answered within the wait.</summary>
    private async Task<NamedPipeClientStream?> TryOpenAsync(TimeSpan wait, CancellationToken cancellationToken)
    {
        var pipe = new NamedPipeClientStream(".", _options.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        try
        {
            await pipe.ConnectAsync((int)wait.TotalMilliseconds, cancellationToken).ConfigureAwait(false);
            return pipe;
        }
        catch (Exception failure) when (failure is TimeoutException or IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            await pipe.DisposeAsync().ConfigureAwait(false);
            if (failure is OperationCanceledException && cancellationToken.IsCancellationRequested) throw;
            return null;
        }
    }

    private void Attach(NamedPipeClientStream pipe)
    {
        lock (_connectionGate)
        {
            _pipe = pipe;
            _reader = new StreamReader(pipe, new UTF8Encoding(false), false, 8192, leaveOpen: true);
            _writer = new StreamWriter(pipe, new UTF8Encoding(false), 8192, leaveOpen: true) { AutoFlush = false };
            _readerCancellation = new CancellationTokenSource();
            _readerTask = Task.Run(() => ReadLoopAsync(_reader, _readerCancellation.Token));
        }
    }

    /// <summary>
    /// Starts a core, once. Not once per call: two calls that both find nothing listening would otherwise leave two cores on one store, and
    /// the second would hold the pipe the first is about to open. A core that was started and has since exited is started again, because that
    /// is a core that died rather than one that is slow.
    /// </summary>
    private Task<bool> StartCoreAsync(CancellationToken cancellationToken)
    {
        if (_options.CoreExecutable is not { Length: > 0 } executable || _options.Launcher is not { } launcher)
        {
            // Said once, not once per call: a window that asks for a day, a story and a streak would otherwise repeat the same line three times
            // in the log a person is reading.
            if (!_saidThereIsNoCoreToStart)
            {
                _saidThereIsNoCoreToStart = true;
                _options.Note?.Invoke("no core beside the shell, so the bridge only connects");
            }
            return Task.FromResult(false);
        }
        lock (_connectionGate)
        {
            if (_disposed) return Task.FromResult(false);
            if (_core is { HasExited: false }) return Task.FromResult(false);
            var arguments = _options.CoreArguments.Append(_options.PipeName).ToArray();
            try
            {
                _core = launcher.Start(executable, arguments);
                _options.Note?.Invoke($"started the core at {executable} as \"{string.Join(' ', arguments)}\"");
            }
            catch (Exception failure)
            {
                // A core that cannot be started is a core that is not running: the caller gets the same answer as before, and the window says
                // why in its own words rather than showing an exception from a bridge. What changed here is that the reason is now recorded
                // rather than dropped: "the core is not running" with no reason is what a person had, and it names no cause at all.
                _core = null;
                _options.Note?.Invoke($"the core at {executable} could not be started: {failure.GetType().Name}: {failure.Message}");
                return Task.FromResult(false);
            }
        }
        return Task.FromResult(true);
    }

    /// <summary>
    /// Sends one request and waits for its reply. A failure to reach the core is a <see cref="BridgeUnavailableException"/>;
    /// a failure the core reports comes back as the error object, for the caller to map.
    /// </summary>
    public async Task<JsonObject> CallAsync(string method, JsonNode? parameters, string requestId, CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource<JsonObject>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_pending.TryAdd(requestId, completion))
            throw new BridgeUnavailableException($"a call with id {requestId} is already in flight");

        try
        {
            if (!await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false))
                throw new BridgeUnavailableException("the core is not running");

            var request = new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = requestId,
                ["method"] = method,
            };
            if (parameters is not null) request["params"] = parameters;
            await WriteLineAsync(request.ToJsonString(), cancellationToken).ConfigureAwait(false);

            using var registration = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
            return await completion.Task.ConfigureAwait(false);
        }
        finally
        {
            _pending.TryRemove(requestId, out _);
        }
    }

    /// <summary>
    /// Asks the core to abandon a call. A notification, not a request: nothing waits for an answer, and asking twice
    /// is harmless.
    /// </summary>
    public async Task CancelAsync(string requestId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!IsConnected) return;
            var notification = new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["method"] = "$/cancel",
                ["params"] = new JsonObject { ["id"] = requestId },
            };
            await WriteLineAsync(notification.ToJsonString(), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception failure) when (failure is IOException or ObjectDisposedException or BridgeUnavailableException)
        {
            // A cancel that cannot be delivered means the call is already gone with the connection.
        }
    }

    /// <summary>Sends a notification that expects no reply, such as the change subscription.</summary>
    public async Task NotifyAsync(string method, JsonNode? parameters, CancellationToken cancellationToken = default)
    {
        if (!await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false))
            throw new BridgeUnavailableException("the core is not running");
        var notification = new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["method"] = method,
        };
        if (parameters is not null) notification["params"] = parameters;
        await WriteLineAsync(notification.ToJsonString(), cancellationToken).ConfigureAwait(false);
    }

    private async Task WriteLineAsync(string line, CancellationToken cancellationToken)
    {
        await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            StreamWriter? writer;
            lock (_connectionGate) writer = _writer;
            if (writer is null) throw new BridgeUnavailableException("the pipe is not open");
            await writer.WriteLineAsync(line.AsMemory(), cancellationToken).ConfigureAwait(false);
            await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception failure) when (failure is IOException or ObjectDisposedException)
        {
            DropConnection(failure);
            throw new BridgeUnavailableException("the connection to the core was lost", failure);
        }
        finally
        {
            _writeGate.Release();
        }
    }

    private async Task ReadLoopAsync(StreamReader reader, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                if (line is null) break;
                if (line.Length == 0) continue;
                JsonObject? message;
                try
                {
                    message = JsonNode.Parse(line) as JsonObject;
                }
                catch (System.Text.Json.JsonException)
                {
                    continue;
                }
                if (message is null) continue;

                if (message["id"]?.GetValue<string>() is { } id && _pending.TryGetValue(id, out var waiting))
                {
                    waiting.TrySetResult(message);
                    continue;
                }
                NotificationReceived?.Invoke(message);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException failure)
        {
            DropConnection(failure);
        }
        finally
        {
            FailPending(new BridgeUnavailableException("the connection to the core was closed"));
        }
    }

    private void DropConnection(Exception failure)
    {
        lock (_connectionGate)
        {
            _writer = null;
            _reader = null;
            _pipe = null;
        }
        FailPending(new BridgeUnavailableException("the connection to the core was lost", failure));
    }

    private void FailPending(BridgeUnavailableException failure)
    {
        foreach (var (_, waiting) in _pending)
            waiting.TrySetException(failure);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        CancellationTokenSource? cancellation;
        Task? readerTask;
        NamedPipeClientStream? pipe;
        lock (_connectionGate)
        {
            cancellation = _readerCancellation;
            readerTask = _readerTask;
            pipe = _pipe;
        }
        cancellation?.Cancel();
        if (readerTask is not null)
        {
            try { await readerTask.ConfigureAwait(false); } catch (OperationCanceledException) { }
        }
        if (pipe is not null) await pipe.DisposeAsync().ConfigureAwait(false);
        cancellation?.Dispose();
        ICoreProcess? core;
        lock (_connectionGate)
        {
            core = _core;
            _core = null;
        }
        // The core this bridge started ends with it, so a shell that exits leaves nothing holding its own executable open.
        core?.Dispose();
        _writeGate.Dispose();
        _connectGate.Dispose();
    }
}
