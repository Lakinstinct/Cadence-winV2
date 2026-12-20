import CadenceCore
import Foundation

/// Something the bridge can start and stop when the shell subscribes to the store's changes.
public protocol BridgeChangeFeed: Sendable {
    func start()
    func stop()
}

/// Pushes `store.changed` to the shell when the store moves.
///
/// The watching is the Mac's own `StoreObserver`, which listens for the cross-process signal and polls
/// `PRAGMA data_version`, so a lost post costs a poll and never a wrong screen. The shell coalesces what it receives
/// (`Cadence.CoreBridge/ChangeStream.cs`), so this side sends one notification per change it sees and no more: the
/// sequence number is what lets the shell tell the last one from the ones before it.
public final class StoreChangeFeed: BridgeChangeFeed, @unchecked Sendable {
    private let path: String
    private let clock: any Clock
    private let emit: @Sendable (String) -> Void
    private let queue = DispatchQueue(label: "in.ashwingopalsamy.cadence.store-change-feed")
    private var observer: StoreObserver?
    private var seq: Int64 = 0

    public init(path: String, clock: any Clock, emit: @escaping @Sendable (String) -> Void) {
        self.path = path
        self.clock = clock
        self.emit = emit
    }

    public func start() {
        guard queue.sync(execute: { self.observer == nil }) else { return }
        let observer = StoreObserver(
            source: StoreVersionProbe(path: path), clock: clock, timing: .standard, visible: true
        ) { [weak self] in self?.changed() }
        queue.sync { self.observer = observer }
        observer.start()
    }

    public func stop() {
        let observer = queue.sync { () -> StoreObserver? in
            let current = self.observer
            self.observer = nil
            return current
        }
        observer?.stop()
    }

    /// One line the shell reads as a notification: the method it filters on, and the sequence and time it keeps.
    private func changed() {
        let number = queue.sync { () -> Int64 in
            seq += 1
            return seq
        }
        let message: JSONValue = [
            "jsonrpc": .string("2.0"),
            "method": .string("store.changed"),
            "params": .object(["seq": .int(number), "at": .string(Timestamp.utc(clock.now()))]),
        ]
        guard let line = try? CanonicalJSON.string(message) else { return }
        emit(line)
    }
}
