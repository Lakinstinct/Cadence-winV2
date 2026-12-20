// Ported from Sources/CadenceUI/Charts/SplitBar.swift: the figures only. Merged PRs as assigned, self-started and no
// ticket, each part as wide as its count. A part with no PRs is left out, so no empty box stands for a target.
import CadenceCore
import Foundation

public struct SplitFigures: ChartFigures {
    public struct Part: Sendable, Equatable {
        public var label: String
        public var count: Int
        /// The work colour, or nil for the neutral fill.
        public var family: Family?
    }

    public var assigned: Int
    public var selfStarted: Int
    public var noTicket: Int

    /// Nil when the merged count or its split is unknown: there is nothing to draw.
    public init?(merged: Int?, assigned: Int?, selfStarted: Int?) {
        guard let merged, let assigned, let selfStarted, merged >= assigned + selfStarted else { return nil }
        self.assigned = assigned
        self.selfStarted = selfStarted
        self.noTicket = merged - assigned - selfStarted
    }

    public var merged: Int { assigned + selfStarted + noTicket }

    /// Every part, in the fixed order, with its count.
    public var all: [Part] {
        [
            Part(label: String(localized: "Assigned"), count: assigned, family: .delivery),
            Part(label: String(localized: "Self-started"), count: selfStarted, family: .initiative),
            Part(label: String(localized: "No ticket"), count: noTicket, family: nil),
        ]
    }

    /// The parts drawn: those with at least one PR.
    public var parts: [Part] { all.filter { $0.count > 0 } }

    public var summary: String {
        guard merged > 0 else { return String(localized: "No PRs merged.") }
        return String(localized: "\(ChartText.count(merged, String(localized: "PR"))) merged: \(assigned) assigned, \(selfStarted) self-started, \(noTicket) with no ticket.")
    }

    public var table: ChartTable {
        ChartTable(columns: [String(localized: "Ticket"), String(localized: "Merged PRs")], rows: all.map { [$0.label, String($0.count)] })
    }
}
