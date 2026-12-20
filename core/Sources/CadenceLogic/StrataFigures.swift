// Ported from Sources/CadenceUI/Charts/Strata.swift: the figures only. Kinds of one thing stacked as layers, each as
// thick as its count, with the count and the kind printed inside. A kind with nothing logged has no layer.
import CadenceCore
import Foundation

public struct StrataFigures: ChartFigures {
    public struct Layer: Sendable, Equatable {
        public var kind: EntryKind
        public var label: String
        public var count: Int
        public var family: Family { kind.defaultFamily }
    }

    /// The kinds that are never on a plan, in the order the layers stack, with the words each layer prints.
    public static let kinds: [(EntryKind, String)] = [
        (.meetingLed, String(localized: "Led meetings")), (.decisionChallenged, String(localized: "Challenged decisions")), (.mentoring, String(localized: "Mentored")),
        (.discussionRaised, String(localized: "Raised discussions")), (.docWritten, String(localized: "Wrote docs")), (.incidentHandled, String(localized: "Handled incidents")),
        (.initiativeStarted, String(localized: "Started initiatives")), (.initiativeProgress, String(localized: "Moved initiatives on")),
    ]

    /// Every kind, with its count; a kind with none is 0.
    public var all: [Layer]

    /// Nil when entries are unknown in the range.
    public init?(kindCounts: [String: Int]?) {
        guard let kindCounts else { return nil }
        all = Self.kinds.map { kind, label in Layer(kind: kind, label: label, count: kindCounts[kind.rawValue] ?? 0) }
    }

    public var total: Int { all.map(\.count).reduce(0, +) }

    /// The layers drawn.
    public var layers: [Layer] { all.filter { $0.count > 0 } }

    public var summary: String {
        guard total > 0 else { return String(localized: "Nothing beyond the plan was logged.") }
        return String(localized: "\(total) beyond the plan: ") + ChartText.list(layers.map { "\($0.count) \($0.label.lowercased())" }) + "."
    }

    public var table: ChartTable {
        ChartTable(columns: [String(localized: "Kind"), String(localized: "Count")], rows: layers.map { [$0.label, String($0.count)] })
    }
}
