// Ported from Sources/CadenceUI/Charts/SlipReasons.swift: the figures only. One bar per reason, largest first, the count
// printed inside and the reason under it. Only the fixed chips are named; a typed reason reads "For another reason", so
// free text never reaches the chart.
import CadenceCore
import Foundation

public struct SlipFigures: ChartFigures {
    public struct Reason: Sendable, Equatable {
        public var label: String
        public var count: Int
    }

    /// Reasons with at least one slip, largest first, then by label.
    public var reasons: [Reason]

    /// Nil when the range has no plan, so slips are unknown.
    public init?(slipsByReason: [String: Int]?) {
        guard let slipsByReason else { return nil }
        var counts: [String: Int] = [:]
        for (stored, n) in slipsByReason where n > 0 {
            counts[Self.label(stored), default: 0] += n
        }
        reasons = counts.map { Reason(label: $0.key, count: $0.value) }
            .sorted { $0.count != $1.count ? $0.count > $1.count : $0.label < $1.label }
    }

    /// A stored reason as the chart names it.
    static func label(_ stored: String) -> String {
        if stored == "unspecified" { return String(localized: "No reason given") }
        return SlipReason(rawValue: stored)?.label ?? String(localized: "For another reason")
    }

    /// A reason as it reads after its count: "2 blocked", "1 with no reason".
    static func phrase(_ label: String) -> String { label == String(localized: "No reason given") ? String(localized: "with no reason") : label.lowercased() }

    public var total: Int { reasons.map(\.count).reduce(0, +) }

    public var summary: String {
        guard total > 0 else { return String(localized: "None slipped.") }
        return String(localized: "\(total) slipped: ") + ChartText.list(reasons.map { "\($0.count) \(Self.phrase($0.label))" }) + "."
    }

    public var table: ChartTable {
        ChartTable(columns: [String(localized: "Reason"), String(localized: "Slips")], rows: reasons.map { [$0.label, String($0.count)] })
    }
}
