// Ported from Sources/CadenceUI/Charts/ChartSupport.swift (no SwiftUI): the figures every chart shares and the words for dates.
import CadenceCore
import Foundation

/// What a chart carries besides its picture: one sentence for VoiceOver and the same figures as a table.
public protocol ChartFigures: Sendable, Equatable {
    /// The chart read as a sentence (section 6.7).
    var summary: String { get }
    /// The table twin. Every figure the picture prints is in it.
    var table: ChartTable { get }
}

/// A chart's table twin: column heads and one row of cells per mark.
public struct ChartTable: Sendable, Equatable {
    public var columns: [String]
    public var rows: [[String]]

    public init(columns: [String], rows: [[String]]) {
        self.columns = columns
        self.rows = rows
    }
}

/// Formatting shared by the charts and the chapters.
enum ChartText {
    static let unknown = "-"

    static func value(_ value: Int?) -> String { value.map(String.init) ?? unknown }

    /// A share as a whole percentage, by the rule every share in Cadence follows. Nil when there is nothing to share.
    static func percent(_ done: Int?, of total: Int?) -> Int? {
        guard let done, let total, total > 0 else { return nil }
        return GenAIMetrics.percent(Int64(done), of: Int64(total))
    }

    /// "a", "a and b", "a, b and c".
    static func list(_ items: [String]) -> String {
        switch items.count {
        case 0: ""
        case 1: items[0]
        default: items.dropLast().joined(separator: ", ") + " and " + items[items.count - 1]
        }
    }

    /// "1 PR", "4 PRs".
    static func count(_ n: Int, _ singular: String, _ plural: String? = nil) -> String {
        "\(n) \(n == 1 ? singular : plural ?? singular + "s")"
    }
}

/// Dates as the system locale writes them (section 6.6): "5 Oct", "26 to 29 Oct" in sentences, "26 - 29 Oct" in
/// compact labels. Weeks start Monday.
public struct ChartDates: Sendable {
    public let locale: Locale

    public init(locale: Locale) {
        self.locale = locale
    }

    private static let utc = TimeZone(identifier: "UTC") ?? .gmt

    static func date(_ day: LocalDate) -> Date {
        var calendar = Calendar(identifier: .gregorian)
        calendar.timeZone = utc
        return calendar.date(from: DateComponents(year: day.year, month: day.month, day: day.day, hour: 12)) ?? .distantPast
    }

    private func format(_ day: LocalDate, _ template: String) -> String { format(Self.date(day), template) }

    /// "5 Oct".
    public func short(_ day: LocalDate) -> String { format(day, "dMMM") }
    /// "Mon".
    public func weekday(_ day: LocalDate) -> String { format(day, "EEE") }
    /// "Mon 5 Oct".
    public func weekdayShort(_ day: LocalDate) -> String { format(day, "EEEdMMM") }
    /// "October".
    public func month(_ day: LocalDate) -> String { format(day, "MMMM") }
    /// The day of the month as printed in a calendar cell.
    public func dayNumber(_ day: LocalDate) -> String { format(day, "d") }

    /// "26 to 29 Oct", or "28 Sep to 4 Oct" across months. One day reads as itself.
    public func range(_ from: LocalDate, _ to: LocalDate) -> String { joined(from, to, " to ") }

    /// "26 - 29 Oct", for compact labels.
    public func compactRange(_ from: LocalDate, _ to: LocalDate) -> String { joined(from, to, " - ") }

    private func joined(_ from: LocalDate, _ to: LocalDate, _ separator: String) -> String {
        guard from != to else { return short(from) }
        let start = from.year == to.year && from.month == to.month ? dayNumber(from) : short(from)
        return start + separator + short(to)
    }

    /// The ISO week number of the week holding `day`: weeks start Monday.
    public static func isoWeek(_ day: LocalDate) -> Int {
        var calendar = Calendar(identifier: .iso8601)
        calendar.timeZone = utc
        return calendar.component(.weekOfYear, from: date(day))
    }

    /// The full weekday name, for sentences: "Monday".
    public func weekdayName(_ weekday: Weekday) -> String { format(Self.sample(weekday), "EEEE") }

    /// The short weekday name: "Mon".
    public func weekdayShortName(_ weekday: Weekday) -> String { format(Self.sample(weekday), "EEE") }

    /// Noon UTC on a day that falls on `weekday`: 5 January 1970 was a Monday, and Monday is index 0.
    private static func sample(_ weekday: Weekday) -> Date {
        let day: TimeInterval = 86_400
        return Date(timeIntervalSince1970: (4 + Double(Weekday.allCases.firstIndex(of: weekday) ?? 0)) * day + day / 2)
    }

    private func format(_ date: Date, _ template: String) -> String {
        let formatter = DateFormatter()
        formatter.locale = locale
        formatter.timeZone = Self.utc
        formatter.setLocalizedDateFormatFromTemplate(template)
        return formatter.string(from: date)
    }
}

