import ArgumentParser
import CadenceCore
import Foundation

struct ParseCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "parse", abstract: "Show how a capture line is read, without saving it.")

    @OptionGroup var output: OutputOptions
    @Argument(help: "The line you would type in the capture bar.") var text: String

    func run() throws {
        try output.run { context in
            let view = try context.openJournal().previewCapture(text)
            return Rendered(human: "Parsed. Use --json for the title, kind, time, duration, tags and tokens.", json: view)
        }
    }
}
