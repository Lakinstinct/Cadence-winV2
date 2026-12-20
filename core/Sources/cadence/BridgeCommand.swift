import ArgumentParser
import CadenceBridge
import CadenceCore
import CadenceLogic
import Foundation

/// `cadence bridge`: the core as a process, serving the contract over a transport the shell owns.
///
/// On macOS the core is a library inside the app. On Windows the shell is C# and the core is Swift, so the core runs as
/// its own process and the contract is the boundary. The same process is where the Mac's in-process work belongs, so
/// housekeeping starts here: the same object, schedule and jobs the Mac starts at `Sources/CadenceApp/main.swift:253`,
/// with the Windows agent reader in place of `SMAppServiceAgentStatus`.
///
/// Transport: standard input and output, one JSON-RPC object per line. The named-pipe server is the next piece and is not
/// here yet; a bridge that claimed to serve a pipe it had never opened would be worse than one that says stdio only.
struct BridgeCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "bridge",
        abstract: "Serve the contract on stdin and stdout, one JSON-RPC object per line.",
        discussion: """
            Each line is a request: {"jsonrpc":"2.0","id":"1","method":"day.get","params":{"date":"2026-12-20"}}.
            The answer is one line: a result, or an error carrying the contract's kind. A method this build does not
            answer yet returns -32601 rather than a made-up result. "$/cancel" with an id cancels that request.
            """)

    /// Serve on a named pipe of this name instead of standard input and output. The shell's client is a
    /// `NamedPipeClientStream` with this name; without the option the bridge is stdio only.
    @Option(name: .long, help: "Serve on a named pipe of this name instead of stdin and stdout.") var pipe: String?

    func run() throws {
        let context = CLIContext.current()
        try context.prepareFolders()

        // Two threads write the transport: the request loop with its answers, and the change feed with its notifications.
        // One writer, so a notification can never land inside a reply.
        let out = BridgeWriter()
        let feed = StoreChangeFeed(path: context.roots.database.path, clock: context.clock) { line in out.line(line) }
        let server = BridgeServer(
            methods: CoreMethods(
                open: { try context.openJournal(actor: .app) }, roots: context.roots, clock: context.clock,
                doctor: { try DoctorCommand.reportJSON() }, selfExecutable: currentExecutablePath()),
            note: { message in FileHandle.standardError.write(Data("bridge: \(message)\n".utf8)) },
            feed: feed)

        startHousekeeping(context: context)

        if let pipe, !pipe.isEmpty {
            #if os(Windows)
                // The shell connects to this pipe and holds it for the app's lifetime; the answers are the same ones the
                // stdio loop gives, from the same server.
                let blocking = BlockingBridge(server: server)
                let pipeServer = NamedPipeServer(name: pipe) { line in blocking.answer(line) }
                FileHandle.standardError.write(Data("bridge: serving \(pipeServer.path)\n".utf8))
                try pipeServer.run()
                return
            #else
                throw CadenceError.validation("a named pipe is a Windows transport; use stdin and stdout here")
            #endif
        }

        let finished = DispatchSemaphore(value: 0)
        Task {
            while let line = readLine(strippingNewline: true, from: .standardInput) {
                if line.trimmingCharacters(in: .whitespaces).isEmpty { continue }
                if let answer = await server.handle(line: line) {
                    out.line(answer)
                }
            }
            finished.signal()
        }
        finished.wait()
    }

    /// Starts the Mac's housekeeping in this process: spool drain, daily backup, agent status and source health, on the
    /// schedule `HousekeepingSchedule.standard` gives, and once at launch.
    private func startHousekeeping(context: CLIContext) {
        let writer = AppWriter(location: .found(context.roots), clock: context.clock)
        let housekeeping = Housekeeping(work: writer, agent: WindowsAgentStatus(), clock: context.clock)
        housekeeping.onChange = { status in
            FileHandle.standardError.write(Data("bridge: housekeeping behind=\(status.behind)\n".utf8))
        }
        housekeeping.start()
    }
}

/// Reads one line from a handle without Foundation's buffered `readLine`, so the process answers each line as it arrives.
private func readLine(strippingNewline: Bool, from handle: FileHandle) -> String? {
    var bytes: [UInt8] = []
    while true {
        let chunk = handle.availableData
        if chunk.isEmpty { return bytes.isEmpty ? nil : String(decoding: bytes, as: UTF8.self) }
        for byte in chunk {
            if byte == 0x0A { return String(decoding: bytes, as: UTF8.self) }
            bytes.append(byte)
        }
    }
}

/// The one writer to the transport. A reply and a change notification come from different threads, so the lines are
/// serialised here rather than by luck. A serial queue rather than a lock: this is called from the answer loop, which is
/// async, and Swift will not let a lock be taken there.
final class BridgeWriter: @unchecked Sendable {
    private let queue = DispatchQueue(label: "in.ashwingopalsamy.cadence.bridge-writer")

    func line(_ text: String) {
        queue.sync { FileHandle.standardOutput.write(Data((text + "\n").utf8)) }
    }
}

/// Bridges the pipe's synchronous read loop to the server actor: one line in, one answer out, in order.
final class BlockingBridge: @unchecked Sendable {
    private let server: BridgeServer
    private let answered = DispatchSemaphore(value: 0)
    private let queue = DispatchQueue(label: "in.ashwingopalsamy.cadence.bridge-blocking")
    private var reply: String?

    init(server: BridgeServer) {
        self.server = server
    }

    func answer(_ line: String) -> String? {
        Task {
            let answer = await server.handle(line: line)
            queue.sync { reply = answer }
            answered.signal()
        }
        answered.wait()
        return queue.sync { reply }
    }
}
