import Foundation
// Copy of Tests/CadenceCoreTests/Support/FileModes.swift: the two test targets cannot share a file, so keep them in step.

@testable import CadenceCore

/// The one seam the mode tests use to give a test file a mode. POSIX: `chmod`. Windows: the same meaning written as
/// an ACL with `icacls`, which `PlatformFS.facts` reads back as mode bits (see `AccessControl`).
///
/// Meaning on Windows: the owner always keeps full control and inheritance is cut. The group digit (0o070) is granted
/// to BUILTIN\Users (S-1-5-32-545); the other digit (0o007) is granted to Everyone (S-1-1-0). Read means the 4 bit,
/// write the 2 bit. Owner bits other than 6 (such as 0o400) cannot be expressed; they map to 0o600.
///
/// STATUS: the POSIX path is covered by the Linux run. The Windows path is WRITTEN, not run on Windows.
@discardableResult
func setTestMode(_ url: URL, _ mode: Int) -> Bool {
    #if !os(Windows)
        return chmod(url.path, mode_t(mode)) == 0
    #else
        return setWindowsTestMode(url, mode)
    #endif
}

/// The Windows half of `setTestMode`, compiled everywhere (it only runs `icacls`) so Linux checks that it builds.
func setWindowsTestMode(_ url: URL, _ mode: Int) -> Bool {
    let environment = ProcessInfo.processInfo.environment
    let user = environment["USERNAME"] ?? ""
    let domain = environment["USERDOMAIN"] ?? ""
    let account = domain.isEmpty ? user : "\(domain)\\\(user)"
    var steps: [[String]] = [["/reset"], ["/inheritance:r"], ["/grant:r", "\(account):F"]]
    for (sid, shift) in [("*S-1-5-32-545", 3), ("*S-1-1-0", 0)] {
        let digit = (mode >> shift) & 0o7
        if digit & 0o4 != 0 { steps.append(["/grant", "\(sid):R"]) }
        if digit & 0o2 != 0 { steps.append(["/grant", "\(sid):W"]) }
    }
    let root = PlatformInfo.environmentValue("SystemRoot", in: environment) ?? "C:\\Windows"
    for step in steps {
        let process = Process()
        process.executableURL = URL(fileURLWithPath: root + "\\System32\\icacls.exe")
        process.arguments = [url.path.replacingOccurrences(of: "/", with: "\\")] + step
        process.standardOutput = FileHandle.nullDevice
        process.standardError = FileHandle.nullDevice
        guard (try? process.run()) != nil else { return false }
        process.waitUntilExit()
        if process.terminationStatus != 0 { return false }
    }
    return true
}
