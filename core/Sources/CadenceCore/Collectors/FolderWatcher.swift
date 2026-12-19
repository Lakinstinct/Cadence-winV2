import Foundation

/// Calls `onChange` when job files appear or change in a folder. The Windows stand-in for launchd's WatchPaths: it
/// polls the folder listing, so it needs no platform API and behaves the same everywhere. Like the macOS agent it
/// also fires once at start when jobs are already waiting (RunAtLoad).
public struct FolderWatcher {
    public let folder: URL

    public init(folder: URL) { self.folder = folder }

    /// Name and modification time of every `*.json` file that is not hidden.
    public func signature() -> [String: Date] {
        var found: [String: Date] = [:]
        for name in (try? FileManager.default.contentsOfDirectory(atPath: folder.path)) ?? [] where name.hasSuffix(".json") && !name.hasPrefix(".") {
            let attributes = try? FileManager.default.attributesOfItem(atPath: folder.appendingPathComponent(name).path)
            found[name] = (attributes?[.modificationDate] as? Date) ?? .distantPast
        }
        return found
    }

    /// Runs until `stop` returns true. `pause` waits between looks (a real sleep in the command, a no-op in tests).
    /// Returns how many times `onChange` ran.
    @discardableResult
    public func run(stop: () -> Bool, pause: () -> Void, onChange: () -> Void) -> Int {
        var fired = 0
        var last = signature()
        if !last.isEmpty {
            onChange()
            fired += 1
            last = signature()
        }
        while !stop() {
            pause()
            let now = signature()
            if now != last, !now.isEmpty {
                onChange()
                fired += 1
                last = signature()
            } else {
                last = now
            }
        }
        return fired
    }
}
