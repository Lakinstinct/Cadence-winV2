import CadenceBridge
import CadenceCore
import Foundation

// Exercises the bridge protocol the way the shell will use it: one line in, at most one line out. The method table here
// is a stand-in, because what is under test is the framing, not the core.

struct StubMethods: BridgeMethods {
    func answer(method: String, params: JSONValue, id: String) async -> RPCAnswer {
        switch method {
        case "day.get": return .result(.object(["date": params["date"] ?? .string("2026-12-20"), "state": .string("quiet")]))
        case "proof.export": return .failure(RPCFailure(kind: "corrupt", message: "The chain is broken.", detail: "event 4"))
        case "slow.call":
            // Long enough for a cancel to land while it is in flight.
            try? await Task.sleep(nanoseconds: 300_000_000)
            return .result(.string("finished"))
        default: return .unknownMethod
        }
    }
}

var failures = 0
func check(_ name: String, _ body: () async -> Bool) async {
    if await body() { print("PASS  \(name)") } else { failures += 1; print("FAIL  \(name)") }
}

let server = BridgeServer(methods: StubMethods())

await check("a request answers with its id and result") {
    let reply = await server.handle(line: #"{"jsonrpc":"2.0","id":"1","method":"day.get","params":{"date":"2026-12-20"}}"#)
    guard let reply, let value = try? JSONParser.parse(reply) else { return false }
    return value["id"]?.stringValue == "1" && value["result"]?["state"]?.stringValue == "quiet"
}

await check("a failure carries the contract's kind, message and detail") {
    let reply = await server.handle(line: #"{"jsonrpc":"2.0","id":"2","method":"proof.export","params":{}}"#)
    guard let reply, let value = try? JSONParser.parse(reply) else { return false }
    let error = value["error"]
    return error?["data"]?["kind"]?.stringValue == "corrupt"
        && error?["message"]?.stringValue == "The chain is broken."
        && error?["data"]?["detail"]?.stringValue == "event 4"
}

await check("an unknown method answers -32601") {
    let reply = await server.handle(line: #"{"jsonrpc":"2.0","id":"3","method":"nope.nope","params":{}}"#)
    guard let reply, let value = try? JSONParser.parse(reply) else { return false }
    return value["error"]?["code"]?.intValue == Int64(BridgeServer.methodNotFound)
}

await check("a line that is not JSON answers -32700") {
    let reply = await server.handle(line: "this is not json")
    guard let reply, let value = try? JSONParser.parse(reply) else { return false }
    return value["error"]?["code"]?.intValue == Int64(BridgeServer.parseError) && value["id"] == .null
}

await check("a notification answers nothing") {
    await server.handle(line: #"{"jsonrpc":"2.0","method":"day.get","params":{}}"#) == nil
}

await check("an empty line answers nothing") {
    await server.handle(line: "   ") == nil
}

await check("a cancel ends the call with the contract's words") {
    let call = Task { await server.handle(line: #"{"jsonrpc":"2.0","id":"9","method":"slow.call","params":{}}"#) }
    try? await Task.sleep(nanoseconds: 50_000_000)
    _ = await server.handle(line: #"{"jsonrpc":"2.0","method":"$/cancel","params":{"id":"9"}}"#)
    guard let reply = await call.value, let value = try? JSONParser.parse(reply) else { return false }
    return value["error"]?["message"]?.stringValue == "Cancelled." && value["id"]?.stringValue == "9"
}

await check("the answered count skips notifications and cancels") {
    await server.answeredCount == 3
}

print(failures == 0 ? "ALL PASS" : "\(failures) FAILED")
exit(failures == 0 ? 0 : 1)
