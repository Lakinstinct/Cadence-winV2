import CadenceCore
import Foundation
#if canImport(Glibc)
import Glibc
#endif

// Runs the doctor's integration checks against a throwaway home, first with nothing set up and then with the MCP server
// registered, so the checks are shown to read what is there rather than print ok. This is the same `AgentChecks` the
// `cadence doctor` command calls (Sources/cadence/AdminCommands.swift, integrationChecks).

let environment = ProcessInfo.processInfo.environment
let home = URL(fileURLWithPath: environment["HOME"] ?? NSTemporaryDirectory())
let roots = FileRoots.resolve(environment: environment, userHome: home)
for folder in roots.folders { try PlatformInfo.preparePrivateFolder(folder, repair: true) }

let clock = SystemClock()
let uid = UInt32(geteuid())

func checks(_ label: String) {
    let paths = ClaudeCodePaths(userHome: home, environment: environment)
    let results = AgentChecks(
        paths: paths, roots: roots, clock: clock, environment: environment, runner: SystemProcessRunner(),
        platform: .current, uid: uid
    ).run()
    print("== \(label)")
    for result in results { print("\(result.level.rawValue)  \(result.name): \(result.detail)") }
}

checks("nothing set up")

// Register the MCP server the way `cadence setup claude-code --apply` does, against a program that exists.
let bin = home.appendingPathComponent("bin")
try FileManager.default.createDirectory(at: bin, withIntermediateDirectories: true)
let program = bin.appendingPathComponent("cadence")
FileManager.default.createFile(atPath: program.path, contents: Data("#!/bin/sh\nexit 0\n".utf8))
try FileManager.default.setAttributes([.posixPermissions: 0o755], ofItemAtPath: program.path)
let config = home.appendingPathComponent(".claude.json")
let registered: [String: Any] = ["mcpServers": ["cadence": ["command": program.path, "args": ["mcp"]]]]
try JSONSerialization.data(withJSONObject: registered).write(to: config)

checks("mcp server registered")
