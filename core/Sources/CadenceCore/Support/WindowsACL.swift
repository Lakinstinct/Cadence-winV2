import Foundation

/// Reads who can open a file or folder on Windows, from `icacls <path>` (read-only). The Windows counterpart of the
/// POSIX mode check. Account names are the English ones icacls prints; other languages are not handled yet.
public enum WindowsACL {
    /// The accounts that may hold access without it counting as exposure: the owner, the system and administrators.
    static let expected: Set<String> = ["nt authority\\system", "builtin\\administrators", "creator owner"]
    /// Accounts that make a folder open to people other than its owner.
    static let broad: Set<String> = ["everyone", "builtin\\users", "nt authority\\authenticated users", "nt authority\\interactive"]

    /// The accounts in `icacls` output that have any access and are broad groups. `user` is the current account name
    /// (with or without its domain); it never counts. Deny entries `(DENY)` are ignored.
    public static func broadAccounts(icaclsOutput: String, user: String) -> [String] {
        var found: [String] = []
        let me = user.lowercased()
        for rawLine in icaclsOutput.split(whereSeparator: { $0 == "\n" || $0 == "\r\n" }) {
            var line = String(rawLine).trimmingCharacters(in: .whitespaces)
            if line.hasPrefix("Successfully processed") || line.hasPrefix("Failed processing") || line.isEmpty { continue }
            // The first line starts with the path; keep only what follows the last space before an account name.
            guard let colon = line.range(of: ":(") else { continue }
            line = String(line[line.startIndex..<colon.lowerBound])
            let upper = line.lowercased()
            // Find the account inside "<path> <ACCOUNT>" on the first line.
            let account = Self.account(in: upper)
            if account.isEmpty || expected.contains(account) || account == me || account.hasSuffix("\\" + me) { continue }
            let rest = String(rawLine)
            if rest.contains("(DENY)") { continue }
            if broad.contains(account) { found.append(account) }
        }
        return found
    }

    /// The account name at the end of a line's text before `:(`. On the first line the path comes first, so the
    /// account is the longest known suffix; otherwise the whole text is the account.
    static func account(in text: String) -> String {
        for known in expected.union(broad) where text == known || text.hasSuffix(" " + known) { return known }
        // An unknown account such as DOMAIN\someone: take from the last space before a backslash.
        if let slash = text.lastIndex(of: "\\") {
            let start = text[..<slash].lastIndex(of: " ").map { text.index(after: $0) } ?? text.startIndex
            return String(text[start...])
        }
        return text.trimmingCharacters(in: .whitespaces)
    }

    /// Broad accounts that can open `path`, or nil when icacls could not be run or failed.
    /// Why the last `broadAccounts(of:)` returned nil, for the doctor's warning (the caller runs one check at a time).
    nonisolated(unsafe) public static var lastFailure = ""

    public static func broadAccounts(of path: String, user: String, runner: any ProcessRunner, workingDirectory: URL, environment: [String: String]) -> [String]? {
        // Resolve icacls under the real Windows folder, and run it from there: the caller's working folder (a test's
        // home, locked down by the very test that reads it) is not a safe place to start a child from.
        let root = PlatformInfo.environmentValue("SystemRoot", in: environment)
            ?? PlatformInfo.environmentValue("SystemRoot", in: ProcessInfo.processInfo.environment) ?? "C:\\Windows"
        let system32 = root + "\\System32"
        let env = ["PATH": system32, "SystemRoot": root]
        let request = ProcessRequest(
            executable: system32 + "\\icacls.exe", arguments: [path.replacingOccurrences(of: "/", with: "\\")], environment: env,
            workingDirectory: URL(fileURLWithPath: system32), timeout: .seconds(10))
        let result: ProcessResult
        do { result = try runner.run(request) } catch {
            lastFailure = "icacls could not start: \(error)"
            return nil
        }
        guard result.succeeded, !result.timedOut else {
            let said = String(decoding: (result.stderrTail.isEmpty ? result.stdout : result.stderrTail).suffix(160), as: UTF8.self)
                .replacingOccurrences(of: "\n", with: " ")
            lastFailure = "icacls ended \(result.termination), timed out \(result.timedOut): \(said)"
            return nil
        }
        return broadAccounts(icaclsOutput: String(decoding: result.stdout, as: UTF8.self), user: user)
    }
}

extension WindowsACL {
    /// POSIX-style mode bits for `path`, read from its DACL with `icacls <path> /save <file>` (read-only: it writes
    /// only the scratch file). Nil when icacls could not run or its output had no DACL; `lastFailure` says why.
    /// Set `CADENCE_ACL_FACTS=0` to turn this off and get the old fixed answer back.
    ///
    /// STATUS: WRITTEN, not run on Windows. The text parsing is tested on Linux; the process call and the exact
    /// layout of the saved file are proven only by a Windows CI run.
    static func posixMode(of path: String) -> Int? {
        let environment = ProcessInfo.processInfo.environment
        if environment["CADENCE_ACL_FACTS"] == "0" { return nil }
        let root = PlatformInfo.environmentValue("SystemRoot", in: environment) ?? "C:\\Windows"
        let scratch = FileManager.default.temporaryDirectory.appendingPathComponent("cadence-acl-\(UUID().uuidString).txt")
        defer { try? FileManager.default.removeItem(at: scratch) }
        let process = Process()
        process.executableURL = URL(fileURLWithPath: root + "\\System32\\icacls.exe")
        process.arguments = [path.replacingOccurrences(of: "/", with: "\\"), "/save", scratch.path.replacingOccurrences(of: "/", with: "\\")]
        process.standardOutput = FileHandle.nullDevice
        process.standardError = FileHandle.nullDevice
        do { try process.run() } catch {
            lastFailure = "icacls could not start: \(error)"
            return nil
        }
        process.waitUntilExit()
        guard process.terminationStatus == 0, let data = try? Data(contentsOf: scratch) else {
            lastFailure = "icacls /save ended with status \(process.terminationStatus)"
            return nil
        }
        guard let entries = AccessControl.entries(sddl: AccessControl.decodeSaved(data)) else {
            lastFailure = "icacls /save wrote no DACL (\(AccessControl.describeSaved(data)))"
            return nil
        }
        return AccessControl.posixMode(entries)
    }

    /// A path as `cmd` needs it. A Foundation file URL on Windows reports its path as `/C:/Users/...`, and a leading
    /// backslash in front of a drive letter makes `cmd` fail with "The system cannot find the path specified" — which
    /// then reads as "owner unknown" for a file that is plainly there. The `\\?\` prefix is dropped for the same reason:
    /// `dir` takes it, but the owner column is not printed for it.
    static func nativePath(_ path: String) -> String {
        var native = path.replacingOccurrences(of: "/", with: "\\")
        if native.hasPrefix("\\\\?\\") { native = String(native.dropFirst(4)) }
        if native.count >= 3, native.hasPrefix("\\") {
            let drive = native.index(native.startIndex, offsetBy: 2)
            let letter = native.index(native.startIndex, offsetBy: 1)
            if native[drive] == ":", native[letter].isLetter { native.removeFirst() }
        }
        return native
    }

    /// Whether `path` is owned by the current account (or by Administrators), read from `cmd /c dir /q` (the owner
    /// column), which is much faster than starting PowerShell (about 2 minutes per read on the CI runner, run
    /// 47534115162). Nil when the file's line cannot be found; `lastFailure` says why.
    ///
    /// Limit: "Administrators" is matched by its English group name (BUILTIN\Administrators), so on a non-English
    /// Windows an Administrators-owned file reads as not yours. STATUS: WRITTEN, not run on Windows; the line parsing
    /// is tested on Linux, the `dir` call is proven only by CI.
    static func ownedByUser(of path: String) -> Bool? {
        lastFailure = ""
        let environment = ProcessInfo.processInfo.environment
        let root = PlatformInfo.environmentValue("SystemRoot", in: environment) ?? "C:\\Windows"
        let native = Self.nativePath(path)
        let user = PlatformInfo.environmentValue("USERNAME", in: environment) ?? ""
        let domain = PlatformInfo.environmentValue("USERDOMAIN", in: environment) ?? ""
        let name = (native as NSString).lastPathComponent
        // Two forms of the same question. A directory listing always carries the owner column, so it is asked first;
        // asking `dir /q` for the file itself is the second try, because what cmd prints for a single file depends on the
        // build of cmd. Whichever answers first wins, and the failure records both, with the raw output of each.
        let parent = (native as NSString).deletingLastPathComponent
        let targets = parent.isEmpty ? [native] : [parent, native]
        var notes: [String] = []
        for target in targets {
            let (status, data, text) = Self.dirOutput(root: root, target: target)
            if status == nil {
                notes.append("cmd could not start for \(target)")
                continue
            }
            if let answer = status == 0
                ? AccessControl.ownerFromDirLine(text, fileName: name, domain: domain, user: user)
                : nil
            {
                return answer
            }
            notes.append(
                "dir /q /a \(target) ended with status \(status!), \(data.count) bytes, "
                    + "looking for a line ending in \" \(name)\", text \(text.debugDescription)")
        }
        lastFailure = "USERDOMAIN=\(domain) USERNAME=\(user); " + notes.joined(separator: " | ")
        return nil
    }

    /// Runs `dir /q /a <target>` and returns its status, its byte count and its text. Nil status when cmd could not start.
    private static func dirOutput(root: String, target: String) -> (Int32?, Data, String) {
        let process = Process()
        process.executableURL = URL(fileURLWithPath: root + "\\System32\\cmd.exe")
        process.arguments = ["/c", "dir", "/q", "/a", target]
        let out = Pipe()
        process.standardOutput = out
        process.standardError = FileHandle.nullDevice
        do { try process.run() } catch {
            return (nil, Data(), "cmd could not start: \(error)")
        }
        let data = out.fileHandleForReading.readDataToEndOfFile()
        process.waitUntilExit()
        return (process.terminationStatus, data, String(decoding: data, as: UTF8.self))
    }
}
