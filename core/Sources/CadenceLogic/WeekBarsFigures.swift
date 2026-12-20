// Ported from Sources/CadenceUI/Charts/WeekBars.swift: the figures only, the drawing stays in each window's own view.
// Plan weeks prints the share of plan on each bar, Reviews the count. Partial weeks are hatched. A week whose figure is
// unknown has no bar and prints "-".
import CadenceCore
import Foundation

public struct WeekBarsFigures: ChartFigures {
    public struct Bar: Sendable, Equatable {
        /// The Monday that starts the week.
        public var monday: LocalDate
        /// "W43", under the bar.
        public var label: String
        /// "Week 43", in the table and the sentence.
        public var name: String
        /// The height, nil when unknown.
        public var value: Int?
        /// What is printed over the bar: "86%", "12" or "-".
        public var text: String
        /// A second figure for the table, such as "14 of 16".
        public var detail: String?
        /// Hatched: the range cut the week short, it holds today, or it began before the ledger.
        public var partial: Bool
    }

    /// "Share of plan done by week".
    public var title: String
    /// The table's value column: "Share" or "Reviews".
    public var valueColumn: String
    /// The table's detail column, when the bars carry one: "Done".
    public var detailColumn: String?
    public var bars: [Bar]
    /// The value that fills the plot: 100 for shares, the largest count otherwise, so every bar shares one baseline.
    public var scale: Int
    /// The work colour the bars take, or nil for the brand.
    public var family: Family?

    public var hasPartial: Bool { bars.contains(where: \.partial) }

    public var summary: String {
        let parts = bars.map { bar in
            "\(bar.name), \(bar.value == nil ? String(localized: "unknown") : bar.text)\(bar.partial ? String(localized: ", partial") : "")"
        }
        return "\(title). " + parts.joined(separator: "; ") + "."
    }

    public var table: ChartTable {
        ChartTable(
            columns: [String(localized: "Week")] + (detailColumn.map { [$0] } ?? []) + [valueColumn],
            rows: bars.map { bar in
                [bar.partial ? String(localized: "\(bar.name), partial") : bar.name] + (detailColumn == nil ? [] : [bar.detail ?? ChartText.unknown])
                    + [bar.text]
            })
    }

    /// Plan weeks: planned tasks done over planned, as a share, per week.
    public static func plan(_ weeks: [WeekPoint]) -> WeekBarsFigures {
        WeekBarsFigures(
            title: String(localized: "Share of plan done by week"), valueColumn: String(localized: "Share"), detailColumn: String(localized: "Done"),
            bars: weeks.map { week in
                let percent = ChartText.percent(week.planDone, of: week.planTotal)
                let detail = week.planDone.flatMap { done in week.planTotal.map { String(localized: "\(done) of \($0)") } }
                return bar(week, value: percent, text: percent.map { "\($0)%" } ?? ChartText.unknown, detail: detail)
            },
            scale: 100, family: nil)
    }

    /// Reviews given per week.
    public static func reviews(_ weeks: [WeekPoint]) -> WeekBarsFigures {
        WeekBarsFigures(
            title: String(localized: "Reviews given by week"), valueColumn: String(localized: "Reviews"), detailColumn: nil,
            bars: weeks.map { bar($0, value: $0.reviews, text: ChartText.value($0.reviews), detail: nil) },
            scale: max(1, weeks.compactMap(\.reviews).max() ?? 1), family: .review)
    }

    private static func bar(_ week: WeekPoint, value: Int?, text: String, detail: String?) -> Bar {
        let number = ChartDates.isoWeek(week.monday)
        return Bar(monday: week.monday, label: String(localized: "W\(number)"), name: String(localized: "Week \(number)"), value: value, text: text, detail: detail, partial: week.partial)
    }
}
