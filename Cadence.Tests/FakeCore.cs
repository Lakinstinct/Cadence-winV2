using System.IO.Pipes;
using System.Text;
using System.Text.Json.Nodes;
using Cadence.Bridge;

namespace Cadence.Tests;

/// <summary>
/// A stand-in core for the bridge tests: a real named pipe, a real line protocol, and a handler the test writes. It is a
/// test double and nothing else; the shipped core is the Swift one, and this class never enters a product path.
/// </summary>
public sealed class FakeCore : IAsyncDisposable
{
    private readonly NamedPipeServerStream _server;
    private readonly Func<JsonObject, JsonObject?> _handler;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;

    public FakeCore(string pipeName, Func<JsonObject, JsonObject?> handler)
    {
        PipeName = pipeName;
        _handler = handler;
        _server = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        _loop = Task.Run(() => ServeAsync(_stop.Token));
    }

    public string PipeName { get; }
    public List<string> Methods { get; } = new();

    /// <summary>Sends a notification to whoever is connected, the way the core pushes a store change.</summary>
    public async Task NotifyAsync(JsonObject notification)
    {
        var bytes = Encoding.UTF8.GetBytes(notification.ToJsonString() + "\n");
        await _server.WriteAsync(bytes).ConfigureAwait(false);
        await _server.FlushAsync().ConfigureAwait(false);
    }

    private async Task ServeAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _server.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
            using var reader = new StreamReader(_server, new UTF8Encoding(false), false, 8192, leaveOpen: true);
            using var writer = new StreamWriter(_server, new UTF8Encoding(false), 8192, leaveOpen: true) { AutoFlush = true };
            while (!cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                if (line is null) return;
                if (line.Length == 0) continue;
                var request = JsonNode.Parse(line) as JsonObject;
                if (request is null) continue;
                var method = request["method"]?.GetValue<string>() ?? string.Empty;
                lock (Methods) Methods.Add(method);
                var reply = _handler(request);
                if (reply is null) continue;
                await writer.WriteLineAsync(reply.ToJsonString()).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        try { await _loop.ConfigureAwait(false); } catch (OperationCanceledException) { }
        await _server.DisposeAsync().ConfigureAwait(false);
        _stop.Dispose();
    }
}

public static class Replies
{
    public static JsonObject Result(string id, object value) => new()
    {
        ["jsonrpc"] = "2.0",
        ["id"] = id,
        ["result"] = JsonNode.Parse(Wire.ToJson(value)),
    };

    public static JsonObject Error(string id, string kind, string message, string? detail = null) => new()
    {
        ["jsonrpc"] = "2.0",
        ["id"] = id,
        ["error"] = new JsonObject
        {
            ["code"] = -32000,
            ["message"] = message,
            ["data"] = new JsonObject { ["kind"] = kind, ["detail"] = detail },
        },
    };
}
