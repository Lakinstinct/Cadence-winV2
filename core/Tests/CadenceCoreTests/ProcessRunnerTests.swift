import Foundation
import Testing

@testable import CadenceCore

@Suite struct ProcessRunnerTests {
    let directory = FileManager.default.temporaryDirectory

    @Test(.disabled(if: isWindowsPlatform, "drives POSIX tools; Windows version not written yet (issue #21)")) func stdinReachesTheChildAndStdoutComesBack() throws {
        let request = ProcessRequest(
            executable: "/bin/cat", workingDirectory: directory, stdin: Data("Done\nNothing logged\n".utf8))
        #expect(request.stdin == Data("Done\nNothing logged\n".utf8))
        let result = try SystemProcessRunner().run(request)
        #expect(result.succeeded)
        #expect(String(decoding: result.stdout, as: UTF8.self) == "Done\nNothing logged\n")
    }

    @Test(.disabled(if: isWindowsPlatform, "drives POSIX tools; Windows version not written yet (issue #21)")) func noStdinMeansNoInput() throws {
        #expect(ProcessRequest(executable: "/bin/cat", workingDirectory: directory).stdin == nil)
        let result = try SystemProcessRunner().run(ProcessRequest(executable: "/bin/cat", workingDirectory: directory))
        #expect(result.succeeded && result.stdout.isEmpty)
    }

    @Test(.disabled(if: isWindowsPlatform, "drives POSIX tools; Windows version not written yet (issue #21)")) func limitsAndExitStatusAreReported() throws {
        let big = Data(repeating: 0x61, count: 100_000)
        let capped = try SystemProcessRunner().run(
            ProcessRequest(executable: "/bin/cat", workingDirectory: directory, stdin: big, stdoutLimit: 1000))
        #expect(capped.stdout.count == 1000 && capped.stdoutTruncated)
        let failed = try SystemProcessRunner().run(
            ProcessRequest(executable: "/bin/sh", arguments: ["-c", "exit 3"], workingDirectory: directory))
        #expect(failed.termination == .exited(3) && !failed.succeeded)
    }

    @Test(.disabled(if: isWindowsPlatform, "drives POSIX tools; Windows version not written yet (issue #21)")) func aSlowChildIsStoppedAtTheTimeout() throws {
        let result = try SystemProcessRunner().run(
            ProcessRequest(
                executable: "/bin/sleep", arguments: ["30"], workingDirectory: directory, timeout: .milliseconds(200),
                killGrace: .milliseconds(200)))
        #expect(result.timedOut && !result.succeeded)
    }

    @Test func aRelativeExecutableIsRefused() {
        #expect(throws: CadenceError.self) {
            try SystemProcessRunner().run(ProcessRequest(executable: "cat", workingDirectory: directory))
        }
    }

    func timed(_ script: String, timeout: Duration = .seconds(1)) throws -> (ProcessResult, Double) {
        let start = Date()
        let result = try SystemProcessRunner().run(
            ProcessRequest(executable: "/bin/sh", arguments: ["-c", script], workingDirectory: directory, timeout: timeout,
                           killGrace: .milliseconds(300)))
        return (result, Date().timeIntervalSince(start))
    }

    @Test(.disabled(if: isWindowsPlatform, "needs a POSIX shell that starts child processes; whether the runner stops a whole process tree on Windows is not checked (issue #21)")) func theTimeoutReachesEverythingTheCommandStarted() throws {
        let (result, elapsed) = try timed("sleep 8; echo late")
        #expect(result.timedOut && elapsed < 4, "took \(elapsed) s")
        #expect(result.stdout.isEmpty)
    }

    @Test(.disabled(if: isWindowsPlatform, "drives POSIX tools; Windows version not written yet (issue #21)")) func aCommandThatIgnoresSIGTERMIsKilled() throws {
        let (result, elapsed) = try timed("trap '' TERM; sleep 8")
        #expect(result.timedOut && elapsed < 4, "took \(elapsed) s")
    }

    @Test(.disabled(if: isWindowsPlatform, "needs a POSIX shell that starts child processes; whether the runner stops a whole process tree on Windows is not checked (issue #21)")) func aBackgroundChildCannotHoldTheRunOpen() throws {
        let (result, elapsed) = try timed("sleep 8 & echo hi", timeout: .seconds(30))
        #expect(!result.timedOut && result.termination == .exited(0) && elapsed < 4, "took \(elapsed) s")
        #expect(String(decoding: result.stdout, as: UTF8.self) == "hi\n")
    }

    @Test(.disabled(if: isWindowsPlatform, "drives POSIX tools; Windows version not written yet (issue #21)")) func theEnvironmentAndFolderAreExactlyAsGiven() throws {
        let result = try SystemProcessRunner().run(
            ProcessRequest(executable: "/bin/sh", arguments: ["-c", "env | sort; pwd -P"], environment: ["A_KEY": "one two", "PATH": "/usr/bin:/bin"],
                           workingDirectory: URL(fileURLWithPath: "/")))
        let lines = String(decoding: result.stdout, as: UTF8.self).split(separator: "\n").map(String.init)
        #expect(lines.contains("A_KEY=one two") && lines.contains("PATH=/usr/bin:/bin") && lines.last == "/")
        #expect(!lines.contains { $0.hasPrefix("HOME=") })
    }

    @Test(.disabled(if: isWindowsPlatform, "drives POSIX tools; Windows version not written yet (issue #21)")) func theStderrTailKeepsTheLastBytes() throws {
        let result = try SystemProcessRunner().run(
            ProcessRequest(executable: "/bin/sh", arguments: ["-c", "head -c 100000 /dev/zero | tr '\\0' e >&2; printf END >&2"],
                           workingDirectory: directory, stderrTailLimit: 64 * 1024))
        #expect(result.stderrTail.count == 64 * 1024)
        #expect(String(decoding: result.stderrTail.suffix(3), as: UTF8.self) == "END")
    }

    // MARK: Windows versions. The child program is the runner's Python, because Windows has no cat, sleep or sh.

    /// The Windows launcher's folder variables, which Python needs to start when the environment is given exactly.
    static var windowsBase: [String: String] {
        var env: [String: String] = [:]
        for name in ["SystemRoot", "windir"] {
            if let value = PlatformInfo.environmentValue(name, in: ProcessInfo.processInfo.environment) { env[name] = value }
        }
        return env
    }

    func python(_ code: String, stdin: Data? = nil, environment: [String: String]? = nil, timeout: Duration = .seconds(60),
                killGrace: Duration = .seconds(5), stdoutLimit: Int = 10 * 1024 * 1024, stderrTailLimit: Int = 64 * 1024,
                workingDirectory: URL? = nil) throws -> ProcessResult {
        let launcher = pythonLauncher()
        return try SystemProcessRunner().run(
            ProcessRequest(
                executable: launcher.executable.path, arguments: launcher.leading + ["-c", code],
                environment: environment ?? Self.windowsBase, workingDirectory: workingDirectory ?? directory, stdin: stdin,
                timeout: timeout, killGrace: killGrace, stdoutLimit: stdoutLimit, stderrTailLimit: stderrTailLimit))
    }

    static let cat = "import sys;sys.stdout.buffer.write(sys.stdin.buffer.read())"

    @Test(.enabled(if: isWindowsPlatform)) func windowsStdinReachesTheChildAndStdoutComesBack() throws {
        let result = try python(Self.cat, stdin: Data("Done\nNothing logged\n".utf8))
        #expect(result.succeeded)
        #expect(String(decoding: result.stdout, as: UTF8.self) == "Done\nNothing logged\n")
    }

    @Test(.enabled(if: isWindowsPlatform)) func windowsNoStdinMeansNoInput() throws {
        let result = try python(Self.cat)
        #expect(result.succeeded && result.stdout.isEmpty)
    }

    @Test(.enabled(if: isWindowsPlatform)) func windowsLimitsAndExitStatusAreReported() throws {
        let capped = try python(Self.cat, stdin: Data(repeating: 0x61, count: 100_000), stdoutLimit: 1000)
        #expect(capped.stdout.count == 1000 && capped.stdoutTruncated)
        let failed = try python("import sys;sys.exit(3)")
        #expect(failed.termination == .exited(3) && !failed.succeeded)
    }

    @Test(.enabled(if: isWindowsPlatform)) func windowsASlowChildIsStoppedAtTheTimeout() throws {
        let start = Date()
        let result = try python("import time;time.sleep(30)", timeout: .milliseconds(500), killGrace: .milliseconds(300))
        let elapsed = Date().timeIntervalSince(start)
        #expect(result.timedOut && !result.succeeded && elapsed < 10, "took \(elapsed) s")
    }

    /// Windows twin of aCommandThatIgnoresSIGTERMIsKilled: the child ignores Ctrl+C and Ctrl+Break, then sleeps. The
    /// runner must still end it at the timeout (Windows ends a process with TerminateProcess, which cannot be ignored).
    @Test(.enabled(if: isWindowsPlatform)) func windowsACommandThatIgnoresInterruptsIsKilled() throws {
        let code = "import signal,time;signal.signal(signal.SIGINT,signal.SIG_IGN);signal.signal(signal.SIGBREAK,signal.SIG_IGN);time.sleep(30)"
        let start = Date()
        let result = try python(code, timeout: .milliseconds(500), killGrace: .milliseconds(300))
        let elapsed = Date().timeIntervalSince(start)
        #expect(result.timedOut && !result.succeeded && elapsed < 10, "took \(elapsed) s")
    }

    /// Windows twin of theTimeoutReachesEverythingTheCommandStarted: the child starts a grandchild that shares its
    /// output pipe. If the runner stops only the child, the grandchild keeps the pipe open and the run does not return.
    @Test(.enabled(if: isWindowsPlatform)) func windowsTheTimeoutReachesTheGrandchildToo() throws {
        let start = Date()
        let code = "import subprocess,sys,time;subprocess.Popen([sys.executable,'-c','import time;time.sleep(30)']);time.sleep(30)"
        let result = try python(code, timeout: .milliseconds(800), killGrace: .milliseconds(300))
        let elapsed = Date().timeIntervalSince(start)
        #expect(result.timedOut && elapsed < 10, "took \(elapsed) s (process-tree kill: a Job Object is needed if this fails)")
    }

    /// Windows twin of aBackgroundChildCannotHoldTheRunOpen: the command prints and exits while a grandchild lives on.
    @Test(.enabled(if: isWindowsPlatform)) func windowsABackgroundChildCannotHoldTheRunOpen() throws {
        let start = Date()
        let code = "import subprocess,sys;subprocess.Popen([sys.executable,'-c','import time;time.sleep(30)']);print('hi')"
        let result = try python(code, timeout: .seconds(30))
        let elapsed = Date().timeIntervalSince(start)
        #expect(!result.timedOut && result.termination == .exited(0) && elapsed < 10, "took \(elapsed) s")
        #expect(String(decoding: result.stdout, as: UTF8.self).trimmingCharacters(in: .whitespacesAndNewlines) == "hi")
    }

    @Test(.enabled(if: isWindowsPlatform)) func windowsTheEnvironmentAndFolderAreExactlyAsGiven() throws {
        var env = Self.windowsBase
        env["A_KEY"] = "one two"
        let result = try python(
            "import os;[print(k+'='+v) for k,v in sorted(os.environ.items())];print(os.getcwd())", environment: env)
        let lines = String(decoding: result.stdout, as: UTF8.self).split(whereSeparator: { $0 == "\n" || $0 == "\r\n" }).map(String.init)
        #expect(lines.contains("A_KEY=one two"), "\(lines)")
        #expect(!lines.contains { $0.uppercased().hasPrefix("HOME=") })
        #expect((lines.last ?? "").lowercased().hasSuffix(directory.lastPathComponent.lowercased()), "\(lines.last ?? "")")
    }

    @Test(.enabled(if: isWindowsPlatform)) func windowsTheStderrTailKeepsTheLastBytes() throws {
        let result = try python("import sys;sys.stderr.write('e'*100000);sys.stderr.write('END')", stderrTailLimit: 64 * 1024)
        #expect(result.stderrTail.count == 64 * 1024)
        #expect(String(decoding: result.stderrTail.suffix(3), as: UTF8.self) == "END")
    }

    @Test func aMissingExecutableIsAReadableError() {
        #expect(throws: CadenceError.self) {
            try SystemProcessRunner().run(ProcessRequest(executable: "/nonexistent/collector", workingDirectory: directory))
        }
    }
}
