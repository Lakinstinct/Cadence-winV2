// Ported from Sources/CadenceUI/Charts/StreakRoad.swift: the figures only. The drawing stays in the SwiftUI view on macOS.
import CadenceCore
import Foundation

public struct StreakRoadFigures: ChartFigures {
    /// Streak milestones (sections 5.4 and 5.6).
    public static let milestones = [5, 10, 20, 50, 100, 200]

    /// Workdays sealed in a row.
    public var current: Int
    /// Days off inside the run: they paused it.
    public var paused: Int

    public init(current: Int, paused: Int = 0) {
        self.current = max(0, current)
        self.paused = max(0, paused)
    }

    public init(_ streak: Streak) {
        self.init(current: streak.current, paused: streak.pausedBy.count)
    }

    public var passed: [Int] { Self.milestones.filter { $0 <= current } }
    /// The next milestone, or nil past the last.
    public var next: Int? { Self.milestones.first { $0 > current } }
    /// How many workdays the road spans: to the next milestone, or the run itself past the last.
    public var length: Int { next ?? max(current, Self.milestones.last ?? current) }
    /// The stops on the road.
    public var stops: [Int] { Self.milestones.filter { $0 <= length } }

    public var summary: String {
        var text = String(localized: "\(ChartText.count(current, String(localized: "workday"))) sealed in a row.")
        if !passed.isEmpty { text += String(localized: " Milestones passed: \(ChartText.list(passed.map(String.init))).") }
        if let next { text += passed.isEmpty ? String(localized: " The first milestone is \(next).") : String(localized: " The next is \(next).") }
        if paused > 0 { text += String(localized: " Days off paused it \(paused == 1 ? String(localized: "once") : String(localized: "\(paused) times")) and never broke it.") }
        return text
    }

    public var table: ChartTable {
        ChartTable(
            columns: [String(localized: "Streak"), String(localized: "Workdays")],
            rows: [
                [String(localized: "Sealed in a row"), String(current)],
                [String(localized: "Milestones passed"), passed.isEmpty ? ChartText.unknown : passed.map(String.init).joined(separator: ", ")],
                [String(localized: "Next milestone"), next.map(String.init) ?? ChartText.unknown],
                [String(localized: "Days off inside the run"), String(paused)],
            ])
    }
}

