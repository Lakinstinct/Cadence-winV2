import Foundation

#if os(Windows)
    import WinSDK
#elseif canImport(Darwin)
    import Darwin
#elseif canImport(Glibc)
    import Glibc
#endif

/// Small platform differences the command line needs, kept here so the rest of the code has no `#if`.
///
/// STATUS: POSIX branches are upstream code moved here (Linux-tested). Windows branches are compiled and tested only
/// by the Windows CI job (docs/PORTING.md).
public enum PlatformInfo {
    /// The effective user id. Windows has none; 0 is used and nothing compares it to a file owner there.
    public static var userID: UInt32 {
        #if os(Windows)
            return 0
        #else
            return UInt32(geteuid())
        #endif
    }

    /// True when standard input is a terminal.
    public static var stdinIsTerminal: Bool {
        #if os(Windows)
            return _isatty(_fileno(stdin)) != 0
        #else
            return isatty(STDIN_FILENO) != 0
        #endif
    }

    /// A reader that goes away must end a write with an error, not kill the process.
    public static func ignoreBrokenPipe() {
        #if !os(Windows)
            signal(SIGPIPE, SIG_IGN)
        #endif
    }

    /// The user's home folder: `HOME` when it is an absolute path (an explicit override, used by tests and by
    /// `HOME=... cadence setup claude-code`), otherwise `USERPROFILE` on Windows, otherwise the system's answer.
    public static func userHomeFolder(_ environment: [String: String]) -> URL {
        if let explicit = environmentValue("HOME", in: environment), isAbsolutePath(explicit) {
            return URL(fileURLWithPath: explicit, isDirectory: true)
        }
        #if os(Windows)
            if let explicit = environmentValue("USERPROFILE", in: environment), !explicit.isEmpty {
                return URL(fileURLWithPath: explicit, isDirectory: true)
            }
        #endif
        return URL(fileURLWithPath: NSHomeDirectory(), isDirectory: true)
    }

    /// Creates `folder` for the current user only. POSIX: mode 0700, and with `repair` a folder you own that is looser
    /// is tightened. Windows: the folder ACL is limited to the current user.
    public static func preparePrivateFolder(_ folder: URL, repair: Bool) throws {
        #if os(Windows)
            try PlatformFS.createPrivateFolder(folder)
        #else
            let manager = FileManager.default
            try manager.createDirectory(at: folder, withIntermediateDirectories: true, attributes: [.posixPermissions: 0o700])
            guard repair, let attributes = try? manager.attributesOfItem(atPath: folder.path),
                let owner = attributes[.ownerAccountID] as? NSNumber, owner.uint32Value == geteuid(),
                let mode = attributes[.posixPermissions] as? NSNumber, mode.intValue & 0o7777 != 0o700
            else { return }
            try manager.setAttributes([.posixPermissions: 0o700], ofItemAtPath: folder.path)
        #endif
    }

    /// Copies text to the system clipboard through a program shipped with the OS. Returns the executable and the
    /// bytes to send on its standard input.
    public static func clipboardCommand(for text: String) -> (executable: String, input: Data, name: String) {
        #if os(Windows)
            // clip.exe reads UTF-16 little endian when the input starts with a byte order mark.
            var bytes = Data([0xFF, 0xFE])
            bytes.append(text.data(using: .utf16LittleEndian) ?? Data())
            return ("C:\\Windows\\System32\\clip.exe", bytes, "clip")
        #else
            return ("/usr/bin/pbcopy", Data(text.utf8), "pbcopy")
        #endif
    }

    /// The separator between PATH entries.
    public static var pathListSeparator: Character {
        #if os(Windows)
            return ";"
        #else
            return ":"
        #endif
    }

    /// True for an absolute path: `/x` on POSIX, `C:\x`, `C:/x` or `\\server\share` on Windows.
    public static func isAbsolutePath(_ path: String) -> Bool {
        #if os(Windows)
            let chars = Array(path.unicodeScalars)
            if chars.count >= 3, chars[1] == ":", chars[2] == "\\" || chars[2] == "/" { return true }
            return path.hasPrefix("\\\\")
        #else
            return path.hasPrefix("/")
        #endif
    }

    /// Absolute on this platform, or written POSIX style (`/x`). Configuration files are shared between machines, so a
    /// leading `/` is accepted in them on every platform; whether the program exists is decided when it is started.
    public static func isAbsoluteOrPosixStyle(_ path: String) -> Bool {
        isAbsolutePath(path) || path.hasPrefix("/")
    }

    /// An environment variable by name. Windows names are case-insensitive (`Path` and `PATH` are one variable).
    public static func environmentValue(_ name: String, in environment: [String: String]) -> String? {
        if let exact = environment[name] { return exact }
        #if os(Windows)
            return environment.first { $0.key.caseInsensitiveCompare(name) == .orderedSame }?.value
        #else
            return nil
        #endif
    }

    /// The computer's time zone as an IANA name (`Asia/Kolkata`, `UTC`). Windows reports its own names
    /// (`India Standard Time`, `Coordinated Universal Time`), which Cadence does not accept, so those are mapped;
    /// a Windows name that is not in the table falls back to `UTC`.
    public static func systemZoneIdentifier() -> String {
        let id = TimeZone.current.identifier
        if id == "UTC" || (id.contains("/") && TimeZone(identifier: id) != nil) { return id }
        let windowsNames: [String: String] = [
            "Coordinated Universal Time": "UTC", "UTC": "UTC", "GMT": "UTC", "GMT Standard Time": "Europe/London",
            "India Standard Time": "Asia/Kolkata", "Pacific Standard Time": "America/Los_Angeles",
            "Mountain Standard Time": "America/Denver", "Central Standard Time": "America/Chicago",
            "Eastern Standard Time": "America/New_York", "W. Europe Standard Time": "Europe/Berlin",
            "Central Europe Standard Time": "Europe/Budapest", "Tokyo Standard Time": "Asia/Tokyo",
            "China Standard Time": "Asia/Shanghai", "AUS Eastern Standard Time": "Australia/Sydney",
        ]
        return windowsNames[id] ?? "UTC"
    }

    /// File names to try for the `claude` program in each PATH folder.
    public static var claudeFileNames: [String] {
        #if os(Windows)
            return ["claude.exe", "claude.cmd", "claude.bat"]
        #else
            return ["claude"]
        #endif
    }

    /// PATH handed to a child when the user's has no absolute entry.
    public static var defaultChildPath: String {
        #if os(Windows)
            return "C:\\Windows\\System32"
        #else
            return "/usr/bin:/bin"
        #endif
    }
}


/// Public view of a file's permission bits for the CLI's doctor. POSIX: the real mode (same value as `stat`). Windows:
/// derived from the DACL with `icacls /save` (see `AccessControl`), so Users and Everyone show up as group and other bits.
/// STATUS: POSIX VERIFIED by the Linux suite; the Windows path is WRITTEN, proven by CI only through the doctor twins.
public enum FileSafety {
    /// Mode bits of the file at `url`, following links; nil when it does not exist. On Windows an unreadable ACL gives 0o600
    /// (the old fixed answer); use `windowsAclMode` when "unknown" must be told apart.
    public static func mode(of url: URL) -> Int? {
        PlatformFS.$aclFacts.withValue(true) { PlatformFS.facts(url, followSymlinks: true)?.mode }
    }

    /// Windows: the DACL-derived mode of a file or folder, or nil with `WindowsACL.lastFailure` text when it could not
    /// be read. Elsewhere always nil.
    public static func windowsAclMode(of path: String) -> (mode: Int?, failure: String) {
        #if os(Windows)
            let mode = WindowsACL.posixMode(of: path)
            return (mode, mode == nil ? WindowsACL.lastFailure : "")
        #else
            return (nil, "not Windows")
        #endif
    }
}
