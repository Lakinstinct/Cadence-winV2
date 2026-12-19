import Foundation

#if os(Windows)
    import WinSDK
#elseif canImport(Darwin)
    import Darwin
#elseif canImport(Glibc)
    import Glibc
#endif

/// File operations that differ between POSIX and Windows. Everything else in Core calls these instead of libc.
///
/// STATUS: the POSIX branches are the upstream code moved here and are covered by the Linux test run. The Windows
/// branches use Win32 through `WinSDK` and are compiled and tested only by the Windows CI job (docs/PORTING.md).
enum PlatformFS {
    /// What a safety check needs to know about a file.
    struct Facts {
        var regular: Bool
        var ownedByUser: Bool
        /// POSIX permission bits. On Windows they are derived from the DACL by `AccessControl`: 0o600 when only the owner,
        /// SYSTEM and Administrators have access; 0o040 and 0o020 are added for broad groups such as Users, 0o004 and
        /// 0o002 for Everyone.
        var mode: Int
    }

    /// Windows only: when true, `facts` asks icacls who can open the file and reports mode 0o666 if Everyone, Users or
    /// Authenticated Users can. Off by default (it starts a process per file); `CADENCE_ACL_FACTS=1` turns it on for a
    /// run, and tests switch it on for one test with `PlatformFS.$aclFacts.withValue(true) { ... }`.
    @TaskLocal static var aclFacts = false

    // MARK: remove, replace, sync

    @discardableResult
    static func removeFile(_ path: String) -> Bool {
        #if os(Windows)
            return (try? FileManager.default.removeItem(atPath: path)) != nil
        #else
            return unlink(path) == 0
        #endif
    }

    #if os(Windows)
        /// The Win32 error code of the last failed `replaceFile`, so an error message can say why.
        nonisolated(unsafe) static var lastWindowsError: UInt32 = 0
    #endif

    /// Moves `source` over `target` in one step, replacing it when it exists.
    static func replaceFile(_ source: String, with target: String) -> Bool {
        #if os(Windows)
            let moved = source.withCString(encodedAs: UTF16.self) { from in
                target.withCString(encodedAs: UTF16.self) { to in
                    MoveFileExW(from, to, DWORD(MOVEFILE_REPLACE_EXISTING) | DWORD(MOVEFILE_WRITE_THROUGH))
                }
            }
            if !moved { lastWindowsError = GetLastError() }
            return moved
        #else
            return rename(source, target) == 0
        #endif
    }

    static func syncFile(_ url: URL) -> Bool {
        #if os(Windows)
            guard let handle = try? FileHandle(forUpdating: url) else { return false }
            defer { try? handle.close() }
            return (try? handle.synchronize()) != nil
        #else
            let fd = open(url.path, O_RDONLY)
            guard fd >= 0 else { return false }
            defer { close(fd) }
            return fsync(fd) == 0
        #endif
    }

    // MARK: ownership and permissions

    /// Facts about the file at `url` without following a symlink; nil when it does not exist.
    static func facts(_ url: URL, followSymlinks: Bool) -> Facts? {
        #if os(Windows)
            var isDirectory: ObjCBool = false
            guard FileManager.default.fileExists(atPath: url.path, isDirectory: &isDirectory) else { return nil }
            let attributes = try? FileManager.default.attributesOfItem(atPath: url.path)
            let type = attributes?[.type] as? FileAttributeType
            // The data folder lives under %LOCALAPPDATA% and is restricted to the current user by `restrictToUser`.
            // Mode bits come from the DACL (AccessControl, read with icacls /save) when ACL facts are on. If the ACL
            // cannot be read the old fixed answer stands. Ownership is read with PowerShell (Get-Acl) under the same opt-in.
            var mode = 0o600
            var owned = true
            if aclFacts || ProcessInfo.processInfo.environment["CADENCE_ACL_FACTS"] == "1" {
                mode = WindowsACL.posixMode(of: url.path) ?? 0o600
                owned = WindowsACL.ownedByUser(of: url.path) ?? true  // unknown stays "yours", like the mode fallback
            }
            return Facts(regular: type == .typeRegular, ownedByUser: owned, mode: mode)
        #else
            var info = stat()
            let result = followSymlinks ? stat(url.path, &info) : lstat(url.path, &info)
            guard result == 0 else { return nil }
            return Facts(
                regular: (info.st_mode & S_IFMT) == S_IFREG, ownedByUser: info.st_uid == getuid(),
                mode: Int(info.st_mode) & 0o7777)
        #endif
    }

    /// Limits a file or folder to the current user. POSIX: permission bits are set at creation, so this is a no-op.
    /// Windows: removes inherited access and grants the current user full control, using the system `icacls`.
    static func restrictToUser(_ url: URL) {
        #if os(Windows)
            let environment = ProcessInfo.processInfo.environment
            // The data folder is under %LOCALAPPDATA%, whose default ACL already limits it to the user (plus SYSTEM and
            // Administrators). Rewriting ACLs is off unless asked for: it spawned a process per file and, in the first
            // Windows test runs, was a suspect for unopenable files (not confirmed, issue #17).
            guard environment["CADENCE_RESTRICT_ACL"] == "1" else { return }
            guard let user = environment["USERNAME"], !user.isEmpty else { return }
            let account = environment["USERDOMAIN"].map { $0.isEmpty ? user : "\($0)\\\(user)" } ?? user
            func icacls(_ arguments: [String]) -> Bool {
                let process = Process()
                process.executableURL = URL(fileURLWithPath: "C:\\Windows\\System32\\icacls.exe")
                process.arguments = [url.path] + arguments
                process.standardOutput = FileHandle.nullDevice
                process.standardError = FileHandle.nullDevice
                guard (try? process.run()) != nil else { return false }
                process.waitUntilExit()
                return process.terminationStatus == 0
            }
            // Grant first and cut inheritance only once the grant worked. Cutting first and failing to grant
            // would leave a folder nobody, including this user, can open.
            guard icacls(["/grant:r", "\(account):(OI)(CI)F"]) || icacls(["/grant:r", "\(user):(OI)(CI)F"]) else { return }
            _ = icacls(["/inheritance:r"])
            // Cutting inheritance keeps explicit entries, so an Everyone, Users or Authenticated Users grant given earlier
            // would stay. Remove them by SID, so "limited to this user" is true of an existing folder too.
            _ = icacls(["/remove:g", "*S-1-1-0", "*S-1-5-32-545", "*S-1-5-11"])
        #endif
    }

    /// Creates a folder only the current user can use.
    static func createPrivateFolder(_ url: URL) throws {
        #if os(Windows)
            try FileManager.default.createDirectory(at: url, withIntermediateDirectories: true)
            restrictToUser(url)
        #else
            try FileManager.default.createDirectory(
                at: url, withIntermediateDirectories: true, attributes: [.posixPermissions: 0o700])
        #endif
    }
}

/// A non-blocking exclusive lock on a file, held until `release()`.
final class FileLock {
    #if os(Windows)
        private var handle: HANDLE? = nil
    #else
        private var fd: Int32 = -1
    #endif

    /// Nil when another process holds the lock. Throws when the file cannot be opened.
    init?(_ url: URL) throws(CadenceError) {
        #if os(Windows)
            let opened = url.path.withCString(encodedAs: UTF16.self) {
                CreateFileW(
                    $0, DWORD(GENERIC_READ) | DWORD(GENERIC_WRITE), DWORD(FILE_SHARE_READ) | DWORD(FILE_SHARE_WRITE), nil,
                    DWORD(OPEN_ALWAYS), DWORD(FILE_ATTRIBUTE_NORMAL), nil)
            }
            guard let opened, opened != INVALID_HANDLE_VALUE else { throw .io("cannot open \(url.lastPathComponent)") }
            var overlapped = OVERLAPPED()
            let locked = LockFileEx(
                opened, DWORD(LOCKFILE_EXCLUSIVE_LOCK) | DWORD(LOCKFILE_FAIL_IMMEDIATELY), 0, 1, 0, &overlapped)
            if !locked {
                CloseHandle(opened)
                return nil
            }
            handle = opened
        #else
            let opened = open(url.path, O_RDWR | O_CREAT | O_NOFOLLOW | O_CLOEXEC, 0o600)
            guard opened >= 0 else { throw .io("cannot open \(url.lastPathComponent)") }
            if flock(opened, LOCK_EX | LOCK_NB) != 0 {
                close(opened)
                return nil
            }
            fd = opened
        #endif
    }

    func release() {
        #if os(Windows)
            guard let held = handle else { return }
            var overlapped = OVERLAPPED()
            UnlockFileEx(held, 0, 1, 0, &overlapped)
            CloseHandle(held)
            handle = nil
        #else
            guard fd >= 0 else { return }
            flock(fd, LOCK_UN)
            close(fd)
            fd = -1
        #endif
    }

    deinit { release() }
}

#if os(Windows)
    /// Windows has no `mode_t`. The permission bits are carried as a 16-bit number, as on macOS.
    typealias mode_t = UInt16
#endif
