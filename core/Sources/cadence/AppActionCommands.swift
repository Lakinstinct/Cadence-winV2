import ArgumentParser
import CadenceCore
import Foundation

// Commands the original macOS app reaches through its writer (WriteAction) but the original CLI never exposed:
// edit an entry's title, edit an open task, move a task to the next workday. They call the same Journal
// functions the original app and MCP server call. Added for the Windows app, which drives cadence.exe.

struct PlanEdit: ParsableCommand {
    static let configuration = CommandConfiguration(commandName: "edit", abstract: "Change an open task's title or estimate.")
    @OptionGroup var output: OutputOptions
    @Argument(help: "The task id.") var taskID: String
    @Option(help: "The new title.") var title: String?
    @Option(help: "The new estimate in minutes.") var estimate: Int64?

    func run() throws {
        try output.run { context in
            let task = try context.openJournal().planEdit(taskID: taskID, title: title, estimateMin: estimate, actor: .cli)
            return Rendered(human: "Task updated: \(task.title)", json: ["task": task.json])
        }
    }
}

struct PlanMove: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "move", abstract: "Move an open task to the next workday. It slips here with the reason and is carried over.")
    @OptionGroup var output: OutputOptions
    @Argument(help: "The task id.") var taskID: String
    @Option(help: "Why it moves, for example reprioritised.") var reason: String

    func run() throws {
        try output.run { context in
            let carried = try context.openJournal().planMove(taskID: taskID, reason: reason, actor: .cli)
            return Rendered(human: "Moved: \(carried.task.title)", json: ["from": .string(carried.from), "task": carried.task.json])
        }
    }
}

struct EntryCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "entry", abstract: "Change an entry that is already in the log.", subcommands: [EntryEdit.self])
}

struct EntryEdit: ParsableCommand {
    static let configuration = CommandConfiguration(commandName: "edit", abstract: "Give an entry a new title. The history keeps the old one.")
    @OptionGroup var output: OutputOptions
    @Argument(help: "The entry id.") var entryID: String
    @Option(help: "The new title.") var title: String

    func run() throws {
        try output.run { context in
            let entry = try context.openJournal().entryEdit(entryID: entryID, title: title, kind: nil, actor: .cli)
            return Rendered(human: "Entry updated: \(entry.title)", json: ["entry": entry.json])
        }
    }
}
