import ArgumentParser
import CadenceCore
import Foundation

/// The menu-bar mark's state for right now, chosen by the same pure function the Mac app uses (`DayStory`, docs/SPEC.md
/// sections 4.1 and 5.2), from what the store and the state folder say. The Windows tray reads this, so it follows the
/// day instead of guessing from task counts.
///
/// A store that cannot be opened is a problem; no store yet is a first run. A history import in progress and a source
/// that is behind are not read here yet, so those two states are never chosen by this command.
struct MarkCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "mark", abstract: "Which of the 24 menu-bar mark states applies now.")

    @OptionGroup var output: OutputOptions

    @Option(name: .customLong("for"), help: "Read the mark for a day as YYYY-MM-DD instead of today; the clock stays now.")
    var forDay: String?

    func run() throws {
        try output.run { context in
            let now = context.clock.now()
            let forDay = try Args.date(self.forDay, option: "for")
            let placeholder = LocalDate(year: 1970, month: 1, day: 1)!
            var input = DayStory.Input(date: forDay ?? placeholder)
            if !FileManager.default.fileExists(atPath: context.roots.database.path) {
                input.firstRun = true
            } else {
                do {
                    let journal = try context.openReadJournal()
                    let day = try journal.dayContext(on: forDay, at: now)
                    input = day.storyInput(at: now)
                } catch {
                    input.storeProblem = true
                }
            }
            if CapturePauseFile.pausedUntil(roots: context.roots, now: now) != nil { input.paused = true }
            let story = DayStory(input)
            let words = "\(story.headline) \(story.sentence)"
            return Rendered(
                human: "\(story.state.rawValue): \(words)",
                json: [
                    "state": .string(story.state.rawValue), "headline": .string(story.headline),
                    "sentence": .string(story.sentence), "voice": .string(story.voice),
                    "planned": .int(Int64(input.planned)), "resolved": .int(Int64(input.resolved)),
                    "items": .int(Int64(input.items)),
                    "counted_workdays": .int(Int64(input.countedWorkdays)),
                    "usual_low": input.usualByNow.map { .int(Int64($0.lowerBound)) } ?? .null,
                    "usual_high": input.usualByNow.map { .int(Int64($0.upperBound)) } ?? .null,
                ])
        }
    }
}
