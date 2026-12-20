import CadenceCore

/// A failure in the contract's own vocabulary. The C# side reads `kind` out of `error.data.kind` and maps it to one of
/// its eight values (`Cadence.CoreBridge/Wire.cs`, `KindName`), so the spelling here is the contract's, not ours.
public struct RPCFailure: Error, Sendable, Equatable {
    public var kind: String
    public var message: String
    public var detail: String?

    public init(kind: String, message: String, detail: String? = nil) {
        self.kind = kind
        self.message = message
        self.detail = detail
    }

    public static func invalid(_ message: String, _ detail: String? = nil) -> RPCFailure {
        RPCFailure(kind: "invalid", message: message, detail: detail)
    }

    public static func other(_ message: String, _ detail: String? = nil) -> RPCFailure {
        RPCFailure(kind: "other", message: message, detail: detail)
    }

    /// The eight kinds the contract defines, so a bridge cannot invent a ninth by accident.
    public static let kinds: Set<String> = [
        "missing", "busy", "newer_schema", "denied", "disk_full", "corrupt", "invalid", "other",
    ]
}

/// What the server calls to answer a method. The method table implements this; the server owns only the framing.
public protocol BridgeMethods: Sendable {
    func answer(method: String, params: JSONValue, id: String) async -> RPCAnswer
}

/// One answer to one request.
public enum RPCAnswer: Sendable {
    case result(JSONValue)
    case failure(RPCFailure)
    /// The table does not answer this method. The server turns it into `-32601`, which is the protocol's answer and not
    /// a failure of the call.
    case unknownMethod
}
