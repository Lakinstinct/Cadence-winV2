import ArgumentParser
import CadenceCore
import Foundation

/// `cadence setup <integration>`: one-time wiring of Cadence into another tool (docs/SPEC.md sections 9.1 and 14.5).
struct SetupCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "setup", abstract: "Set up Cadence for another tool.", subcommands: [ClaudeCodeSetupCommand.self, StartupTaskSetupCommand.self])
}

/// `cadence setup claude-code --print|--apply`: merge the hooks into `~/.claude/settings.json`, register
/// `cadence mcp` and copy the skill. `--print` shows exactly what `--apply` would do and changes nothing.
/// Neither touches the network; the registration is `claude mcp add --scope user`, which edits Claude Code's own
/// configuration.
struct ClaudeCodeSetupCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "claude-code",
        abstract: "Merge the hooks, register the MCP server and copy the skill for Claude Code.",
        discussion: """
            Choose one of --print and --apply. --apply saves ~/.claude/settings.json as \
            ~/.claude/settings.json.cadence-backup (mode 0600) before it changes it, keeps your other settings and \
            hooks, and does nothing a second time. The MCP registration runs claude mcp add and is skipped, with a \
            message, when claude is not on your PATH. When CLAUDE_CONFIG_DIR is set to an absolute path, that folder \
            is used in place of ~/.claude, and the registration is read from its .claude.json.
            """)

    @Flag(name: .customLong("print"), help: "Show what --apply would change and change nothing.") var printOnly = false
    @Flag(name: .customLong("apply"), help: "Make the changes.") var apply = false
    @OptionGroup var output: OutputOptions

    func run() throws {
        try output.run { context in
            guard printOnly != apply else {
                throw CadenceError.usage("choose one of --print and --apply; --print changes nothing")
            }
            let setup = ClaudeCodeSetup(
                userHome: context.userHome, environment: context.environment, runner: SystemProcessRunner())
            if apply {
                let result = try setup.apply()
                return Rendered(human: result.human, json: result.json)
            }
            let plan = try setup.plan()
            return Rendered(human: plan.human, json: plan.json)
        }
    }
}

/// `cadence setup startup-task --print|--apply|--remove`: Windows only. Registers two Task Scheduler tasks: `collect run --due` at
/// sign-in and every 15 minutes, and `collect watch` at sign-in (the folder watcher).
struct StartupTaskSetupCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "startup-task",
        abstract: "Windows: run collectors when you sign in, through Task Scheduler.",
        discussion: "Choose one of --print, --apply and --remove. --print changes nothing.")

    @Flag(name: .customLong("print"), help: "Show what --apply would do and change nothing.") var printOnly = false
    @Flag(name: .customLong("apply"), help: "Register the task.") var apply = false
    @Flag(name: .customLong("remove"), help: "Remove the task.") var remove = false
    @Option(name: .customLong("interval-minutes"), help: "Minutes between collector runs (default 15, like the macOS agent).") var interval = WindowsStartupTask.defaultIntervalMinutes
    @OptionGroup var output: OutputOptions

    func run() throws {
        try output.run { context in
            guard (1...1440).contains(interval) else { throw CadenceError.usage("--interval-minutes must be between 1 and 1440") }
            guard [printOnly, apply, remove].filter({ $0 }).count == 1 else {
                throw CadenceError.usage("choose one of --print, --apply and --remove; --print changes nothing")
            }
            guard HostPlatform.current == .windows else {
                throw CadenceError.usage("startup-task is for Windows; on macOS Cadence.app registers its launch agent")
            }
            var path = CommandLine.arguments[0]
            if !PlatformInfo.isAbsolutePath(path) {
                path = URL(fileURLWithPath: path, relativeTo: URL(fileURLWithPath: FileManager.default.currentDirectoryPath)).standardized.path
            }
            let label = AgentChecks.label(environment: context.environment)
            let task = WindowsStartupTask(
                label: label, executable: path.replacingOccurrences(of: "/", with: "\\"),
                environment: context.environment, workingDirectory: context.userHome, runner: SystemProcessRunner(),
                intervalMinutes: interval, scratchFolder: context.roots.state)
            let text: String
            if printOnly { text = task.plan } else if apply { text = try task.create() } else { text = try task.remove() }
            return Rendered(human: text, json: ["label": .string(label), "watch_label": .string(task.watchLabel), "command": .string(task.command), "interval_minutes": .int(Int64(interval)), "changed": .bool(!printOnly)])
        }
    }
}
