import CadenceCore
import Foundation
import Testing

@testable import CadenceLogic

/// The done-when of T3.5: a write by the real `cadence` binary reaches the model inside one second. The chain is
/// the real one, apart from the app shell: the CLI commits and posts the Darwin notification, the observer hears
/// it, the model reads the store off the main thread and publishes the new day. Both polls are an hour long, so
/// only the notification can make this fast. Everything lives in a temporary home.
@MainActor @Suite(.serialized) struct CLIWriteLatencyTests {
    struct WallClock: Clock {
        func now() -> Date { Date() }
    }

    #if os(Windows)
    nonisolated static let exeName = "cadence.exe"
    #else
    nonisolated static let exeName = "cadence"
    #endif

    #if !canImport(Darwin)
    // Windows has no store-changed notification yet, so the observer's poll is what hears the CLI: a visible surface
    // polls every 250 ms and the write is seen well inside the one second.
    static let timing = StoreWatchTiming(visiblePoll: 0.25, hiddenPoll: 0.25, coalesce: StoreWatchTiming.standard.coalesce)
    static let visible = true
    #else
    static let timing = StoreWatchTiming(visiblePoll: 3600, hiddenPoll: 3600, coalesce: StoreWatchTiming.standard.coalesce)
    static let visible = false
    #endif

    /// The `cadence` binary SwiftPM built next to the test bundle.
    nonisolated static func binary() throws -> URL {
        let root = URL(fileURLWithPath: #filePath).deletingLastPathComponent().deletingLastPathComponent().deletingLastPathComponent()
        let name = Self.exeName
        var candidates = [
            root.appendingPathComponent(".build/debug/\(name)"),
            root.appendingPathComponent(".build/out/Products/Debug/\(name)"),
        ]
        // SwiftPM's build folder names the platform (Debug-windows-x86_64); take whichever has the binary.
        let products = root.appendingPathComponent(".build/out/Products")
        for folder in (try? FileManager.default.contentsOfDirectory(atPath: products.path)) ?? [] where folder.hasPrefix("Debug") {
            candidates.append(products.appendingPathComponent(folder).appendingPathComponent(name))
        }
        guard let found = candidates.first(where: { FileManager.default.fileExists(atPath: $0.path) }) else {
            throw LatencyError.binaryMissing(candidates.map(\.path))
        }
        return found
    }

    enum LatencyError: Error { case binaryMissing([String]), failed(Int32, String) }

    /// Runs the CLI on a background thread, so the main actor stays free to hear the notification.
    nonisolated static func cli(_ arguments: [String], home: URL, userHome: URL) async throws {
        let executable = try binary()
        try await Task.detached {
            let process = Process()
            process.executableURL = executable
            process.arguments = arguments
            var environment = ProcessInfo.processInfo.environment
            environment["CADENCE_HOME"] = home.path
            environment["HOME"] = userHome.path
            environment["USERPROFILE"] = userHome.path
            process.environment = environment
            let err = Pipe()
            process.standardError = err
            process.standardOutput = Pipe()
            try process.run()
            let message = String(decoding: err.fileHandleForReading.readDataToEndOfFile(), as: UTF8.self)
            process.waitUntilExit()
            guard process.terminationStatus == 0 else { throw LatencyError.failed(process.terminationStatus, message) }
        }.value
    }

    func until(timeout: Duration, _ condition: () -> Bool) async -> Bool {
        let deadline = ContinuousClock.now.advanced(by: timeout)
        while ContinuousClock.now < deadline {
            if condition() { return true }
            try? await Task.sleep(for: .milliseconds(2))
        }
        return condition()
    }

    @Test func aCLIWriteUpdatesTheModelWithinOneSecond() async throws {
        let base = FileManager.default.temporaryDirectory.appendingPathComponent("cadence-latency-\(UUID().uuidString)", isDirectory: true)
        let home = base.appendingPathComponent("store", isDirectory: true)
        let userHome = base.appendingPathComponent("user", isDirectory: true)
        try FileManager.default.createDirectory(at: userHome, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: base) }

        // The first CLI run makes the store and plans one task.
        try await Self.cli(["plan", "add", "Review the ACME-101 change"], home: home, userHome: userHome)

        let roots = FileRoots(home: home)
        let clock = WallClock()
        let model = DayModel(loader: DayStoreLoader(location: .found(roots), clock: clock))
        let observer = StoreObserver(
            source: StoreVersionProbe(path: roots.database.path), clock: clock,
            timing: Self.timing, visible: Self.visible,
            onChange: { Task { @MainActor in model.reload() } })
        observer.start()
        defer { observer.stop() }
        #expect(await until(timeout: .seconds(3)) { model.state?.planned == 1 })

        // The measured write: a new CLI process adds a second task.
        let started = ContinuousClock.now
        try await Self.cli(["plan", "add", "Write the release notes"], home: home, userHome: userHome)
        let cliExited = ContinuousClock.now
        let seen = await until(timeout: .seconds(2)) { model.state?.planned == 2 }
        let shown = ContinuousClock.now

        let total = started.duration(to: shown)
        let afterExit = cliExited.duration(to: shown)
        print("T3.5 measured: CLI write to model update \(total.milliseconds) ms (CLI process \(started.duration(to: cliExited).milliseconds) ms, commit to model \(afterExit.milliseconds) ms after the CLI exited)")
        #expect(seen)
        #expect(model.state?.tasks.map(\.title) == ["Review the ACME-101 change", "Write the release notes"])
        // The one-second budget is for the machine the spec was written on, and this measurement is a whole CLI process
        // start plus a write, which is far more machine-sensitive than an in-process read. It therefore has its own factor
        // rather than borrowing the read budgets': CADENCE_LATENCY_SLACK, default 1, set to 2 in CI where the runner is
        // shared. The measured number is printed above whatever the gate allows, so the real figure stays visible.
        let slack = Double(ProcessInfo.processInfo.environment["CADENCE_LATENCY_SLACK"] ?? "") ?? 1
        let gate = 1.0 * slack
        #expect(total < .seconds(gate), "total \(total.milliseconds) ms against a gate of \(Int(gate * 1000)) ms")
    }
}

extension Duration {
    fileprivate var milliseconds: Int {
        let parts = components
        return Int(parts.seconds) * 1000 + Int(parts.attoseconds / 1_000_000_000_000_000)
    }
}
