#if os(Windows)
import Foundation

/// Windows runner: argv only, the exact environment given, optional stdin, bounded stdout, a stderr tail and a
/// wall-clock limit (docs/SPEC.md section 10.2), built on Foundation's `Process`, which uses CreateProcess.
///
/// Differences from the POSIX runner, by design:
/// - There are no signals. At the timeout the whole process tree is ended with `taskkill /T /F`, so `killGrace` is
///   not used and a timed-out run reports `.signalled(1)`.
/// - Absolute means a drive path (`C:\...`) or a UNC path (`\\server\...`).
///
/// STATUS: written for the port, compiled and tested only by the Windows CI job (see docs/PORTING.md).
public struct SystemProcessRunner: ProcessRunner {
    public init() {}

    static let drainLimit: Double = 1

    static func isAbsolute(_ path: String) -> Bool {
        let chars = Array(path.unicodeScalars)
        if chars.count >= 3, chars[1] == ":", chars[2] == "\\" || chars[2] == "/" { return true }
        return path.hasPrefix("\\\\")
    }

    public func run(_ request: ProcessRequest) throws -> ProcessResult {
        guard Self.isAbsolute(request.executable) else {
            throw CadenceError.validation("process: the executable must be an absolute path")
        }
        for text in [request.executable] + request.arguments + request.environment.flatMap({ [$0.key, $0.value] })
        where text.utf8.contains(0) {
            throw CadenceError.validation("process: arguments and environment must not contain NUL")
        }

        let process = Process()
        process.executableURL = URL(fileURLWithPath: request.executable)
        process.arguments = request.arguments
        process.environment = request.environment
        process.currentDirectoryURL = request.workingDirectory
        let outPipe = Pipe()
        let errPipe = Pipe()
        process.standardOutput = outPipe
        process.standardError = errPipe
        let inPipe = request.stdin == nil ? nil : Pipe()
        // A child with no stdin still needs a readable handle. `FileHandle.nullDevice` is /dev/null, which does not exist
        // on Windows, so a child that reads stdin — python's `sys.stdin.buffer.read()`, which is how the tests exercise
        // this — failed on a broken handle instead of seeing end-of-file. NUL is the Windows equivalent: a readable handle
        // that is always empty.
        let nullInput = request.stdin == nil
            ? (try? FileHandle(forReadingFrom: URL(fileURLWithPath: "NUL"))) ?? FileHandle.nullDevice
            : nil
        process.standardInput = inPipe ?? nullInput!

        let box = Collected(stdoutLimit: request.stdoutLimit, tailLimit: request.stderrTailLimit)
        let outDone = DispatchSemaphore(value: 0)
        let errDone = DispatchSemaphore(value: 0)
        let outHandle = outPipe.fileHandleForReading
        let errHandle = errPipe.fileHandleForReading
        Thread {
            while true {
                let chunk = outHandle.availableData
                if chunk.isEmpty { break }
                box.addStdout(chunk)
            }
            outDone.signal()
        }.start()
        Thread {
            while true {
                let chunk = errHandle.availableData
                if chunk.isEmpty { break }
                box.addStderr(chunk)
            }
            errDone.signal()
        }.start()

        do {
            try process.run()
        } catch {
            try? outPipe.fileHandleForWriting.close()
            try? errPipe.fileHandleForWriting.close()
            throw CadenceError.io("cannot run \(request.executable): \(error.localizedDescription)")
        }
        // The child holds its own copies of the write ends.
        try? outPipe.fileHandleForWriting.close()
        try? errPipe.fileHandleForWriting.close()
        if let inPipe, let bytes = request.stdin {
            Thread {
                try? inPipe.fileHandleForWriting.write(contentsOf: bytes)
                try? inPipe.fileHandleForWriting.close()
            }.start()
        }

        let timeout = Self.seconds(request.timeout)
        let start = Date()
        var timedOut = false
        while process.isRunning {
            if !timedOut, Date().timeIntervalSince(start) >= timeout {
                timedOut = true
                Self.killTree(pid: process.processIdentifier)
                process.terminate()
            }
            Thread.sleep(forTimeInterval: 0.02)
        }
        process.waitUntilExit()
        // A grandchild holding the pipes open cannot stretch a run past the limit.
        let deadline = DispatchTime.now() + Self.drainLimit
        _ = outDone.wait(timeout: deadline)
        _ = errDone.wait(timeout: deadline)

        let code = process.terminationStatus
        try? nullInput?.close()
        let termination: ProcessResult.Termination = timedOut ? .signalled(1) : .exited(code)
        let snapshot = box.snapshot()
        return ProcessResult(
            termination: termination, timedOut: timedOut, stdout: snapshot.stdout,
            stdoutTruncated: snapshot.truncated, stderrTail: snapshot.tail)
    }

    private static func killTree(pid: Int32) {
        let kill = Process()
        kill.executableURL = URL(fileURLWithPath: "C:\\Windows\\System32\\taskkill.exe")
        kill.arguments = ["/T", "/F", "/PID", String(pid)]
        kill.standardOutput = FileHandle.nullDevice
        kill.standardError = FileHandle.nullDevice
        try? kill.run()
        kill.waitUntilExit()
    }

    private static func seconds(_ duration: Duration) -> Double {
        let parts = duration.components
        return Double(parts.seconds) + Double(parts.attoseconds) / 1e18
    }
}

private final class Collected: @unchecked Sendable {
    private let lock = NSLock()
    private var stdout = Data()
    private var tail = Data()
    private var truncated = false
    private let stdoutLimit: Int
    private let tailLimit: Int

    init(stdoutLimit: Int, tailLimit: Int) {
        self.stdoutLimit = stdoutLimit
        self.tailLimit = tailLimit
    }

    func addStdout(_ chunk: Data) {
        lock.lock()
        defer { lock.unlock() }
        let room = max(0, stdoutLimit - stdout.count)
        if chunk.count > room { truncated = true }
        stdout.append(chunk.prefix(room))
    }

    func addStderr(_ chunk: Data) {
        lock.lock()
        defer { lock.unlock() }
        tail.append(chunk)
        if tail.count > tailLimit { tail = tail.suffix(tailLimit) }
    }

    func snapshot() -> (stdout: Data, truncated: Bool, tail: Data) {
        lock.lock()
        defer { lock.unlock() }
        return (stdout, truncated, tail)
    }
}
#endif
