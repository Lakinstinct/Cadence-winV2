import CadenceBridge
import CadenceCore
import Foundation

// Drives the real method table through the real protocol against a real store: the same lines the shell sends, answered
// by the Mac's own code. This is the first end-to-end check of the bridge.

let environment = ProcessInfo.processInfo.environment
let home = URL(fileURLWithPath: environment["HOME"] ?? NSTemporaryDirectory())
let roots = FileRoots.resolve(environment: environment, userHome: home)
for folder in roots.folders { try PlatformInfo.preparePrivateFolder(folder, repair: true) }

let clock = SystemClock()
let ids = ULIDGenerator(clock: clock, random: SystemRandomSource())
let store = try SQLiteStore(
    path: roots.database.path, clock: clock, ids: ids, projector: LedgerProjector(), busyTimeoutMilliseconds: 3000)
let config = try ConfigStore.load(from: roots.config, fallbackZone: PlatformInfo.systemZoneIdentifier()).0
let journal = try Journal(store: store, config: config, clock: clock, ids: ids, actor: .cli)

let server = BridgeServer(methods: CoreMethods(open: { journal }))
var failures = 0

func call(_ id: String, _ method: String, _ params: String = "{}") async -> JSONValue? {
    let line = #"{"jsonrpc":"2.0","id":"\#(id)","method":"\#(method)","params":\#(params)}"#
    guard let reply = await server.handle(line: line) else { return nil }
    return try? JSONParser.parse(reply)
}

func check(_ name: String, _ ok: Bool, _ detail: String = "") {
    if ok { print("PASS  \(name)") } else { failures += 1; print("FAIL  \(name) \(detail)") }
}

let today = journal.today().description

let logged = await call("1", "entry.log", #"{"text":"wrote the bridge harness","duration_min":20}"#)
check("entry.log answers with an entry", logged?["result"]?["title"]?.stringValue == "wrote the bridge harness",
      String(describing: logged))

let day = await call("2", "day.get", #"{"date":"\#(today)"}"#)
check("day.get answers with that day's entries", (day?["result"]?["entries"]?.arrayValue?.count ?? 0) >= 1,
      String(describing: day))

let sealed = await call("3", "day.seal", #"{"date":"\#(today)"}"#)
check("day.seal answers with the seal", sealed?["result"]?["day"]?.stringValue == today, String(describing: sealed))

let proof = await call("4", "proof.export", #"{"from":"\#(today)","to":"\#(today)"}"#)
let digest = proof?["result"]?["export_digest"]?.stringValue
check("proof.export answers with a digest and bytes",
      (digest?.count ?? 0) == 64 && proof?["result"]?["bytes_base64"]?.stringValue != nil, String(describing: proof))

if let bytes = proof?["result"]?["bytes_base64"]?.stringValue {
    let verified = await call("5", "proof.verify", #"{"bytes_base64":"\#(bytes)"}"#)
    check("proof.verify accepts the proof this core just wrote",
          verified?["result"]?["passed"]?.boolValue == true, String(describing: verified))
}

let unknown = await call("6", "insights.get")
check("a method the table does not have yet answers -32601",
      unknown?["error"]?["code"]?.intValue == Int64(BridgeServer.methodNotFound), String(describing: unknown))

let bad = await call("7", "day.get", #"{"date":"not-a-date"}"#)
check("a bad parameter answers invalid with the contract's kind",
      bad?["error"]?["data"]?["kind"]?.stringValue == "invalid", String(describing: bad))

print(failures == 0 ? "ALL PASS" : "\(failures) FAILED")
exit(failures == 0 ? 0 : 1)
