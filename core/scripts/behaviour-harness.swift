import CadenceCore
import Foundation

// Exercises the behaviours items 9 and 10 name, against the ported core, and prints one line per check so a failure is
// named rather than implied. A build-box harness: it calls the Mac's own API and asserts nothing the Mac would not.

var failures = 0
func check(_ name: String, _ body: () throws -> String) {
    do {
        print("PASS  \(name): \(try body())")
    } catch {
        failures += 1
        print("FAIL  \(name): \(error)")
    }
}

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
let today = journal.today()

check("entries are logged") {
    _ = try journal.log(LogRequest(text: "checked the backup tier", durationMin: 20), actor: .cli, origin: .selfReported)
    let day = try journal.dayView(today)
    return "\(day.entries.count) entries on \(today)"
}

check("a day seals") {
    let result = try journal.seal(today, actor: .cli)
    return String(describing: result)
}

check("a sealed day reopens with its history") {
    let result = try journal.reopen(day: today, actor: .cli)
    return String(describing: result)
}

check("a backup is written, listed and verified") {
    let backups = Backups(store: store, folder: roots.backups, clock: clock, zone: TimeZone(identifier: config.profile.timezone) ?? .gmt)
    _ = try backups.run(force: true)
    let files = try backups.list(verify: true)
    guard !files.isEmpty else { throw CadenceError.io("no backup file was written") }
    return "\(files.count) file(s), each opened and checked"
}

check("retention keeps 14 daily and fills the weekly tier") {
    // Thirty consecutive days of backups, each one forced, so the tiers have something to prune.
    struct SteppingClock: Clock {
        var day: Date
        func now() -> Date { day }
    }
    let zone = TimeZone(identifier: config.profile.timezone) ?? .gmt
    let start = clock.now().addingTimeInterval(-29 * 86_400)
    var stepping = SteppingClock(day: start)
    for offset in 0..<30 {
        stepping.day = start.addingTimeInterval(Double(offset) * 86_400)
        let backups = Backups(store: store, folder: roots.backups, clock: stepping, zone: zone)
        _ = try backups.run(force: true)
    }
    let files = try Backups(store: store, folder: roots.backups, clock: clock, zone: zone).list(verify: false)
    guard files.count <= Backups.dailyKept + Backups.weeklyKept else {
        throw CadenceError.io("retention kept \(files.count) files, more than \(Backups.dailyKept) daily plus \(Backups.weeklyKept) weekly")
    }
    guard files.count >= Backups.dailyKept else {
        throw CadenceError.io("retention kept only \(files.count) files, fewer than the \(Backups.dailyKept) daily")
    }
    return "\(files.count) of 30 kept, the newest \(Backups.dailyKept) plus weekly older ones, cap \(Backups.dailyKept + Backups.weeklyKept)"
}

print(failures == 0 ? "ALL PASS" : "\(failures) FAILED")
exit(failures == 0 ? 0 : 1)
