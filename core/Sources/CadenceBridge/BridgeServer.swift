import CadenceCore
import Foundation

/// The protocol the shell speaks: JSON-RPC 2.0, one object per line, over whatever the transport is. This type owns the
/// framing and nothing else — ids, notifications, cancellation, the three protocol errors — and hands the work to a
/// `BridgeMethods` table. That split is what lets the protocol be tested over a pair of pipes on a machine with no
/// Windows, while the method table is tested separately.
///
/// The rules it holds to, all of them the C# side's (`Cadence.CoreBridge/Wire.cs`, `PipeTransport.cs`):
/// - a request carries a string id; a notification carries none and gets no answer;
/// - `$/cancel` with an id cancels that request and is never answered;
/// - a line that is not a JSON object answers `-32700`;
/// - a method the table does not know answers `-32601`;
/// - a failure answers `error` with the contract's `kind`, a message and a detail.
public actor BridgeServer {
    public static let parseError = -32700
    public static let methodNotFound = -32601

    private let methods: any BridgeMethods
    private let note: @Sendable (String) -> Void
    /// The store's change feed, started when the shell subscribes with `events.watch` and never stopped while the process
    /// lives: the shell holds one subscription for the app's lifetime.
    private let feed: (any BridgeChangeFeed)?
    private var cancelled: Set<String> = []
    private var answered: Int = 0

    public init(
        methods: any BridgeMethods, note: @escaping @Sendable (String) -> Void = { _ in },
        feed: (any BridgeChangeFeed)? = nil
    ) {
        self.methods = methods
        self.note = note
        self.feed = feed
    }

    /// How many requests have been answered, for the tests and the log line at shutdown.
    public var answeredCount: Int { answered }

    /// True once a request has been cancelled by id.
    public func wasCancelled(_ id: String) -> Bool { cancelled.contains(id) }

    /// One line in, at most one line out. A notification answers nothing, which is what `nil` means.
    public func handle(line: String) async -> String? {
        let trimmed = line.trimmingCharacters(in: .whitespacesAndNewlines)
        if trimmed.isEmpty { return nil }

        let value: JSONValue
        do {
            value = try JSONParser.parse(trimmed)
        } catch {
            return encode(errorLine(id: .null, code: Self.parseError, message: "That was not JSON.", kind: "invalid", detail: "parse error"))
        }
        guard case .object(let object) = value else {
            return encode(errorLine(id: .null, code: Self.parseError, message: "That was not JSON.", kind: "invalid", detail: "not an object"))
        }

        let method = object["method"]?.stringValue ?? ""
        let id = object["id"]
        let params = object["params"] ?? .object([:])

        if method == "$/cancel" {
            if let target = params["id"]?.stringValue ?? id?.stringValue {
                cancelled.insert(target)
                note("cancelled \(target)")
            }
            return nil
        }

        // The shell subscribes to the store's changes once, for the app's lifetime, and then reads the notifications this
        // process pushes on the same connection.
        if method == "events.watch" {
            feed?.start()
            note("watching the store")
            return nil
        }

        // A notification has no id: the answer goes nowhere, so nothing is sent.
        guard let id, let idText = id.stringValue else {
            note("notification \(method) ignored")
            return nil
        }
        if method.isEmpty {
            return encode(errorLine(id: id, code: Self.methodNotFound, message: "No method.", kind: "invalid", detail: "missing method"))
        }

        let answer = await methods.answer(method: method, params: params, id: idText)
        if cancelled.contains(idText) {
            cancelled.remove(idText)
            return encode(errorLine(id: id, code: -32000, message: "Cancelled.", kind: "other", detail: "cancelled: \(method)"))
        }
        answered += 1
        switch answer {
        case .result(let result):
            return encode(["jsonrpc": .string("2.0"), "id": id, "result": result])
        case .failure(let failure):
            let kind = RPCFailure.kinds.contains(failure.kind) ? failure.kind : "other"
            return encode(
                errorLine(id: id, code: -32000, message: failure.message, kind: kind, detail: failure.detail))
        case .unknownMethod:
            return encode(
                errorLine(id: id, code: Self.methodNotFound, message: "No such method.", kind: "invalid", detail: method))
        }
    }

    private func errorLine(id: JSONValue, code: Int, message: String, kind: String, detail: String?) -> [String: JSONValue] {
        var data: [String: JSONValue] = ["kind": .string(kind)]
        if let detail { data["detail"] = .string(detail) }
        return [
            "jsonrpc": .string("2.0"),
            "id": id,
            "error": .object([
                "code": .int(Int64(code)),
                "message": .string(message),
                "data": .object(data),
            ]),
        ]
    }

    private func encode(_ object: [String: JSONValue]) -> String {
        // Canonical JSON is a subset of what the C# side parses, and it keeps the bytes stable for a log.
        (try? CanonicalJSON.string(.object(object))) ?? "{}"
    }
}
