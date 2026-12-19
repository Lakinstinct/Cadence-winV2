import Foundation

/// The `cadence doctor` line for FileVault (docs/SPEC.md section 13.1: "`cadence doctor` reports whether FileVault is
/// on"). The store sits in a 0700 folder with 0600 files, which keeps other accounts out but not someone holding the
/// disk, so on a Mac this asks `fdesetup status` and reports what it says.
///
/// It is advice, never a failure: Off and an answer that cannot be read are `warn`, so doctor's exit code does not
/// depend on it. An answer is read only from a clean exit; anything else is "unknown", which is not the same as off.
/// Off macOS there is no `fdesetup`, so the line says it does not apply and nothing runs.
public struct FileVaultCheck: Sendable {
    public static let name = "filevault"
    /// Absolute, so a `PATH` entry can never stand in for it.
    public static let executable = "/usr/bin/fdesetup"

    let runner: any ProcessRunner
    let platform: HostPlatform
    let workingDirectory: URL

    public init(runner: any ProcessRunner, platform: HostPlatform, workingDirectory: URL) {
        self.runner = runner
        self.platform = platform
        self.workingDirectory = workingDirectory
    }

    /// What `fdesetup status` said.
    enum Status: Equatable {
        case on, off, unknown
    }

    public func run() -> AgentChecks.Result {
        let name = Self.name
        if platform == .windows { return runBitLocker() }
        guard platform == .macOS else {
            return AgentChecks.Result(name: name, level: .ok, detail: "not applicable on this system")
        }
        let request = ProcessRequest(
            executable: Self.executable, arguments: ["status"],
            environment: ["PATH": "/usr/bin:/bin", "LANG": "en_US.UTF-8"], workingDirectory: workingDirectory,
            timeout: .seconds(5))
        let result: ProcessResult
        do {
            result = try runner.run(request)
        } catch {
            return AgentChecks.Result(name: name, level: .warn, detail: "unknown, fdesetup could not be run")
        }
        if result.timedOut {
            return AgentChecks.Result(name: name, level: .warn, detail: "unknown, fdesetup did not answer in time")
        }
        // stderr is not copied into the report: it can hold anything.
        guard result.succeeded, !result.stdoutTruncated else {
            return AgentChecks.Result(name: name, level: .warn, detail: "unknown, fdesetup status did not give an answer")
        }
        switch Self.parse(result.stdout) {
        case .on:
            return AgentChecks.Result(name: name, level: .ok, detail: "FileVault is on, so the work log is encrypted at rest")
        case .off:
            return AgentChecks.Result(
                name: name, level: .warn,
                detail:
                    "FileVault is off, so the work log is not encrypted at rest; turn it on in System Settings, Privacy & Security, FileVault"
            )
        case .unknown:
            return AgentChecks.Result(
                name: name, level: .warn, detail: "unknown, fdesetup status gave an answer this cadence does not recognise")
        }
    }

    /// The first line that holds anything must be `FileVault is On.` or `FileVault is Off.` (the full stop is optional).
    /// Lines after it, such as progress or deferred enablement, do not change the answer. Anything else is unknown.
    static func parse(_ output: Data) -> Status {
        let text = String(decoding: output, as: UTF8.self)
        guard let first = text.split(whereSeparator: \.isNewline)
            .map({ $0.trimmingCharacters(in: .whitespaces) }).first(where: { !$0.isEmpty })
        else { return .unknown }
        switch first {
        case "FileVault is On.", "FileVault is On": return .on
        case "FileVault is Off.", "FileVault is Off": return .off
        default: return .unknown
        }
    }

    // MARK: - Windows: BitLocker on the system drive

    /// The Windows counterpart of the FileVault line. It reads the shell property System.Volume.BitLockerProtection of the
    /// system drive, which works without administrator rights (the WMI route needs them). The values come from the
    /// property's schema: 1 on, 2 off, 3 encrypting, 4 decrypting, 5 suspended, 6 locked, 7 off and cannot be turned
    /// on, 8 waiting for activation. Like FileVault it is advice: only "on" is ok, anything else warns.
    public static let powershell = "C:\\Windows\\System32\\WindowsPowerShell\\v1.0\\powershell.exe"

    func runBitLocker() -> AgentChecks.Result {
        let name = Self.name
        let script = "(New-Object -ComObject Shell.Application).NameSpace($env:SystemDrive + '\\').Self.ExtendedProperty('System.Volume.BitLockerProtection')"
        let request = ProcessRequest(
            executable: Self.powershell, arguments: ["-NoProfile", "-NonInteractive", "-Command", script],
            environment: ["SystemRoot": "C:\\Windows", "SystemDrive": "C:"], workingDirectory: workingDirectory,
            timeout: .seconds(25))
        let result: ProcessResult
        do { result = try runner.run(request) } catch {
            return AgentChecks.Result(name: name, level: .warn, detail: "unknown, PowerShell could not be run")
        }
        var text = String(decoding: result.stdout, as: UTF8.self).trimmingCharacters(in: .whitespacesAndNewlines)
        var state = Self.parseBitLocker(text)
        if result.timedOut || !result.succeeded || result.stdoutTruncated || state == .unknown {
            // The shell property did not give a clear answer (it can hang without a desktop). manage-bde answers
            // only to an administrator and in the display language, so its text is read for the English words only.
            if let fallback = manageBde() { state = fallback; text = "manage-bde" }
            else if result.timedOut { return AgentChecks.Result(name: name, level: .warn, detail: "unknown, BitLocker did not answer in time") }
            else if !result.succeeded || result.stdoutTruncated {
                return AgentChecks.Result(name: name, level: .warn, detail: "unknown, the BitLocker status could not be read")
            }
        }
        switch state {
        case .on:
            return AgentChecks.Result(name: name, level: .ok, detail: "BitLocker is on for the system drive, so the work log is encrypted at rest")
        case .off:
            return AgentChecks.Result(
                name: name, level: .warn,
                detail: "BitLocker is off for the system drive, so the work log is not encrypted at rest; turn it on in Settings, Privacy and security, Device encryption or BitLocker")
        case .unknown:
            return AgentChecks.Result(name: name, level: .warn, detail: "unknown, BitLocker is in a state this cadence does not call on or off (\(text))")
        }
    }

    func manageBde() -> Status? {
        let request = ProcessRequest(
            executable: "C:\\Windows\\System32\\manage-bde.exe", arguments: ["-status", "C:"],
            environment: ["SystemRoot": "C:\\Windows"], workingDirectory: workingDirectory, timeout: .seconds(20))
        guard let result = try? runner.run(request), result.succeeded, !result.timedOut, !result.stdoutTruncated else { return nil }
        let text = String(decoding: result.stdout, as: UTF8.self)
        if text.contains("Protection On") { return .on }
        if text.contains("Protection Off") { return .off }
        return nil
    }

    static func parseBitLocker(_ text: String) -> Status {
        switch Int(text) {
        case 1, 8: return .on
        case 2, 7: return .off
        default: return .unknown
        }
    }
}
