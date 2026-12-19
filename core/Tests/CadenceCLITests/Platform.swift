/// True when the tests run on Windows. A few tests drive POSIX tools (/bin/sh, symbolic links); they are skipped there
/// with a stated reason, listed in docs/PORTING.md and the open `tests` issues, until a Windows version exists.
let isWindowsPlatform: Bool = {
    #if os(Windows)
        return true
    #else
        return false
    #endif
}()
import Foundation
@testable import CadenceCore
func pythonLauncher() -> (executable: URL, leading: [String]) {
    if !isWindowsPlatform { return (URL(fileURLWithPath: "/usr/bin/env"), ["python3"]) }
    let entries = (PlatformInfo.environmentValue("PATH", in: ProcessInfo.processInfo.environment) ?? "").split(separator: ";").map(String.init)
    for name in ["python3.exe", "python.exe"] {
        for entry in entries {
            let candidate = URL(fileURLWithPath: entry, isDirectory: true).appendingPathComponent(name)
            if FileManager.default.fileExists(atPath: candidate.path) { return (candidate, []) }
        }
    }
    return (URL(fileURLWithPath: "python.exe"), [])
}

/// Creates a file for a test. Foundation's atomic create-with-attributes left a temporary `.dat.nosync...` file
/// behind on Windows instead of the real file, so Windows writes the bytes directly (modes do not apply there).
@discardableResult
func testCreateFile(atPath path: String, contents: Data?, attributes: [FileAttributeKey: Any]? = nil) -> Bool {
    if !isWindowsPlatform { return FileManager.default.createFile(atPath: path, contents: contents, attributes: attributes) }
    do {
        try (contents ?? Data()).write(to: URL(fileURLWithPath: path), options: [])
        return true
    } catch {
        return false
    }
}

/// The file name of the pretend `claude` the CLI tests start for real.
let cliFakeClaudeName = isWindowsPlatform ? "claude.cmd" : "claude"

/// True when this process can create a symbolic link. Windows needs a privilege or Developer Mode for it; the GitHub
/// runner's account has it, an ordinary user usually does not. Tests that need links skip when it is false, and
/// `aCiRunnerCanCreateSymbolicLinks` fails on CI so a missing right is never read as a pass.
let symlinksAvailable: Bool = {
    let folder = FileManager.default.temporaryDirectory.appendingPathComponent("cadence-linkprobe-\(UUID().uuidString)")
    try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
    defer { try? FileManager.default.removeItem(at: folder) }
    let target = folder.appendingPathComponent("t.txt")
    try? Data("x".utf8).write(to: target)
    do {
        try FileManager.default.createSymbolicLink(at: folder.appendingPathComponent("l.txt"), withDestinationURL: target)
        return true
    } catch {
        return false
    }
}()
