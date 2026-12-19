import CadenceCore
import Foundation

extension PanelInput {
    /// The panel's input from the shared model. Its story is nil before the first read.
    @MainActor public static func from(_ app: AppState, pausedUntil: Date?) -> PanelInput {
        let context = app.context
        let zone = context.flatMap { TimeZone(identifier: $0.zone) } ?? .current
        var input = PanelInput(story: app.story, date: app.today)
        input.plan = (context?.plan ?? []).enumerated().map { index, task in
            var shown = task
            shown.title = app.title(task.title, index: index, word: String(localized: "Task"))
            return shown
        }
        input.carried = (context?.carried ?? []).enumerated().map { index, task in
            var shown = task
            shown.title = app.title(task.title, index: index, word: String(localized: "Task"))
            return shown
        }
        input.held = app.pendingTick?.task
        input.items = context?.rhythm.today ?? 0
        input.startedAt = app.state?.startedAt.map { Timestamp.clockTime($0, in: zone) }
        input.sealedAt = app.state?.sealedAt.map { Timestamp.clockTime($0, in: zone) }
        input.pausedUntil = pausedUntil.map { Timestamp.clockTime($0, in: .current) }
        input.behind = app.signals.behind
        input.reminderPassed = context?.passedReminder(at: app.now) != nil
        input.issue = app.issue?.summary
        input.showsTempo = app.showsTempo
        return input
    }
}
