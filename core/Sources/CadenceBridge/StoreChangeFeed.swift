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
    private let lock = NSLock()
    private var observer: StoreObserver?
    private var seq: Int64 = 0

    public init(path: String, clock: any Clock, emit: @escaping @Sendable (String) -> Void) {
        self.path = path
        self.clock = clock
        self.emit = emit
    }

    public func start() {
        lock.lock()
        let already = observer != nil
        lock.unlock()
        guard !already else { return }
        let observer = StoreObserver(
            source: StoreVersionProbe(path: path), clock: clock, timing: .standard, visible: true
        ) { [weak self] in self?.changed() }
        lock.lock()
        self.observer = observer
        lock.unlock()
        observer.start()
    }

    public func stop() {
        lock.lock()
        let observer = self.observer
        self.observer = nil
        lock.unlock()
        observer?.stop()
    }

    /// One line the shell reads as a notification: the method it filters on, and the sequence and time it keeps.
    private func changed() {
        lock.lock()
        seq += 1
        let number = seq
        lock.unlock()
        let message: JSONValue = [
            "jsonrpc": .string("2.0"),
            "method": .string("store.changed"),
            "params": .object(["seq": .int(number), "at": .string(Timestamp.utc(clock.now()))]),
        ]
        guard let line = try? CanonicalJSON.string(message) else { return }
        emit(line)
    }
}
