import CadenceCore
import Foundation

// Produces a real proof file from a real store, so the Mac's own tools/verify_proof.py can be pointed at it. This is a
// build-box harness for item 11, not product code: it uses only public API the CLI uses.

let environment = ProcessInfo.processInfo.environment
let home = URL(fileURLWithPath: environment["HOME"] ?? NSTemporaryDirectory())
let roots = FileRoots.resolve(environment: environment, userHome: home)
for folder in roots.folders { try PlatformInfo.preparePrivateFolder(folder, repair: true) }

let clock = SystemClock()
let ids = ULIDGenerator(clock: clock, random: SystemRandomSource())
let store = try SQLiteStore(
    path: roots.database.path, clock: clock, ids: ids, projector: LedgerProjector(), busyTimeoutMilliseconds: 3000)
let loaded = try ConfigStore.load(from: roots.config, fallbackZone: PlatformInfo.systemZoneIdentifier())
let config = loaded.0
let journal = try Journal(store: store, config: config, clock: clock, ids: ids, actor: .cli)
let today = journal.today()

_ = try journal.log(
    LogRequest(text: "built the proof exporter harness", durationMin: 30), actor: .cli, origin: .selfReported)
_ = try journal.log(
    LogRequest(text: "reviewed the ledger rules against the spec", durationMin: 45), actor: .cli, origin: .selfReported)

let request = ProofRequest(
    from: today, to: today, zone: config.profile.timezone, name: config.profile.name, role: config.profile.role,
    rules: DayRules(config: config), generatedAt: clock.now())
let proof = try ProofExporter.export(journal.store, request)
let out = CommandLine.arguments.count > 1 ? CommandLine.arguments[1] : "proof.json"
try Data(proof.bytes).write(to: URL(fileURLWithPath: out))
print("day \(today) events \(proof.events) items \(proof.items) witnesses \(proof.witnesses)")
print("digest \(proof.exportDigest)")
print("wrote \(out) (\(proof.bytes.count) bytes)")
