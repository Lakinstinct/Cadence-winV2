using System.Text.Json.Nodes;
using System.Threading.Channels;
using Cadence.Contracts;

namespace Cadence.Bridge;

/// <summary>
/// The store's change stream. The core watches the database and pushes a notification; this coalesces them so a burst
/// of writes cannot flood the interface, while always delivering the last one, because the last one is the state the
/// interface must end up showing.
///
/// Ten a second is the ceiling the contract names. A quiet stream stays quiet: the shell holds one subscription for the
/// app's lifetime and fans it out, so nothing is left listening after a section closes.
/// </summary>
public sealed class ChangeStream
{
    private static readonly TimeSpan Window = TimeSpan.FromMilliseconds(100);

    private readonly PipeTransport _transport;
    private readonly Channel<ChangeEvent> _out = Channel.CreateUnbounded<ChangeEvent>(new UnboundedChannelOptions { SingleReader = true });
    private readonly object _gate = new();
    private JsonObject? _latest;
    private bool _started;
    private Task? _pump;
    private CancellationTokenSource? _pumpCancellation;

    public ChangeStream(PipeTransport transport)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _transport.NotificationReceived += OnNotification;
    }

    /// <summary>Every change, coalesced. Ends when the caller's token is cancelled.</summary>
    public async IAsyncEnumerable<ChangeEvent> WatchAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Start();
        try
        {
            await foreach (var change in _out.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
                yield return change;
        }
        finally
        {
            Stop();
        }
    }

    private void Start()
    {
        lock (_gate)
        {
            if (_started) return;
            _started = true;
            _pumpCancellation = new CancellationTokenSource();
            var token = _pumpCancellation.Token;
            _pump = Task.Run(() => PumpAsync(token));
        }
        try
        {
            _transport.NotifyAsync("events.watch", null).GetAwaiter().GetResult();
        }
        catch (BridgeUnavailableException)
        {
            // The pump keeps running; the next successful call reconnects, and the core re-subscribes on connect.
        }
    }

    private void Stop()
    {
        lock (_gate)
        {
            if (!_started) return;
            _started = false;
            _pumpCancellation?.Cancel();
            _pumpCancellation?.Dispose();
            _pumpCancellation = null;
        }
    }

    private void OnNotification(JsonObject message)
    {
        var method = message["method"]?.GetValue<string>();
        if (method != "store.changed") return;
        lock (_gate) _latest = message["params"] as JsonObject ?? new JsonObject();
    }

    private async Task PumpAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            JsonObject? pending;
            lock (_gate)
            {
                pending = _latest;
                _latest = null;
            }
            if (pending is null)
            {
                try
                {
                    await Task.Delay(Window, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                continue;
            }
            var seq = pending["seq"]?.GetValue<long>() ?? 0;
            var at = pending["at"]?.GetValue<string>();
            var when = DateTimeOffset.TryParse(at, out var parsed) ? parsed : DateTimeOffset.UtcNow;
            await _out.Writer.WriteAsync(new ChangeEvent(ChangeType.StoreChanged, seq, when), cancellationToken).ConfigureAwait(false);
            try
            {
                await Task.Delay(Window, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
