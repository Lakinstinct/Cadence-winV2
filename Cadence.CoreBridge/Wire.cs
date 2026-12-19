using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Cadence.Contracts;

namespace Cadence.Bridge;

/// <summary>
/// The wire format between the shell and the core: JSON-RPC 2.0, one object per line, with the field names the store
/// and the command line already use (snake_case) and enums spelled the way the ledger spells them. Keeping the two in
/// step is what lets the same method names serve the CLI, the MCP server and this bridge without a second vocabulary.
/// </summary>
public static class Wire
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DictionaryKeyPolicy = null,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
        WriteIndented = false,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Serializes a request or response object, or a parameter bag, to one line.</summary>
    public static string ToJson<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static JsonNode? ToNode<T>(T value) => JsonSerializer.SerializeToNode(value, Options);

    public static T FromJson<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Options) ?? throw new JsonException("the core sent an empty result");

    /// <summary>
    /// Turns the core's error object into the contract's failure. The kind travels as a string so the eight kinds stay
    /// the same on both sides, and an unknown kind becomes <see cref="CadenceErrorKind.Other"/> rather than guessing.
    /// </summary>
    public static CadenceError ToError(JsonNode? errorNode, string call)
    {
        if (errorNode is not JsonObject error)
            return CadenceError.Other("The core did not answer.", $"no error object for {call}");
        var message = error["message"]?.GetValue<string>();
        var data = error["data"] as JsonObject;
        var kindText = data?["kind"]?.GetValue<string>();
        var kind = kindText switch
        {
            "missing" => CadenceErrorKind.Missing,
            "busy" => CadenceErrorKind.Busy,
            "newer_schema" => CadenceErrorKind.NewerSchema,
            "denied" => CadenceErrorKind.Denied,
            "disk_full" => CadenceErrorKind.DiskFull,
            "corrupt" => CadenceErrorKind.Corrupt,
            "invalid" => CadenceErrorKind.Invalid,
            _ => CadenceErrorKind.Other,
        };
        var detail = data?["detail"]?.GetValue<string>() ?? error["code"]?.ToJsonString();
        return new CadenceError(kind, string.IsNullOrWhiteSpace(message) ? "The core refused that." : message, detail);
    }

    /// <summary>The kind string a core uses for a failure, so both sides agree on the spelling.</summary>
    public static string KindName(CadenceErrorKind kind) => kind switch
    {
        CadenceErrorKind.Missing => "missing",
        CadenceErrorKind.Busy => "busy",
        CadenceErrorKind.NewerSchema => "newer_schema",
        CadenceErrorKind.Denied => "denied",
        CadenceErrorKind.DiskFull => "disk_full",
        CadenceErrorKind.Corrupt => "corrupt",
        CadenceErrorKind.Invalid => "invalid",
        _ => "other",
    };
}
