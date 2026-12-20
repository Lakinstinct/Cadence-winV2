// Ported from Sources/CadenceUI/Insights/InsightsModel.swift (no SwiftUI, no Observation): Week, Month or Cycle as
// chapters, each with a label, a big number, a claim, a comparison and a picture that means it, with its table twin. The
// figures come from the summary, the weekly series, the day shape and the streak. Each window draws its own picture from
// the same figures; the words and the numbers are here so both windows say the same thing.
import CadenceCore
import Foundation

// MARK: - The figures

public enum InsightsRange: String, CaseIterable, Sendable {
    case week, month, cycle

    public var summaryRange: SummaryRange {
        switch self {
        case .week: .week
        case .month: .month
        case .cycle: .cycle
        }
    }

    /// The segment's word.
    public var title: String {
        switch self {
        case .week: String(localized: "Week")
        case .month: String(localized: "Month")
        case .cycle: String(localized: "Cycle")
        }
    }

    /// "this week", inside a sentence.
    var phrase: String { String(localized: "this \(rawValue)") }

    /// The range a request names, or nil when the word is none of the three.
    public init?(word: String) {
        guard let range = InsightsRange(rawValue: word) else { return nil }
        self = range
    }
}

/// Everything one range of Insights shows, read in one snapshot.
public struct InsightsFigures: Sendable, Equatable {
    public var range: InsightsRange
    public var today: LocalDate
    public var summary: Summary
    /// The same stretch of the period before ("same point last week"), or nil when there is none to compare with.
    public var previous: Summary?
    public var weeks: [WeekPoint]
    public var shape: [WeekdayShape]
    public var days: [ConsistencyFigures.Day]
    public var streak: Streak
    /// Counted workdays over the last year, for "Your patterns are still forming."
    public var workdaysSoFar: Int

    public init(
        range: InsightsRange, today: LocalDate, summary: Summary, previous: Summary?, weeks: [WeekPoint],
        shape: [WeekdayShape], days: [ConsistencyFigures.Day], streak: Streak, workdaysSoFar: Int
    ) {
        self.range = range
        self.today = today
        self.summary = summary
        self.previous = previous
        self.weeks = weeks
        self.shape = shape
        self.days = days
        self.streak = streak
        self.workdaysSoFar = workdaysSoFar
    }
}

/// Reads one range of Insights off a journal, in the order the Mac reads it. Read-only.
public enum InsightsLoader {
    /// Under this many counted workdays Insights says "Your patterns are still forming." (section 5.4).
    public static let formingWorkdays = 15
    /// How far back the counted workdays are read for that check.
    static let historyDays = 365

    /// Reads the range the request names, or the range the word resolves to today when it names none.
    public static func load(
        _ journal: Journal, range: InsightsRange, from: LocalDate? = nil, to: LocalDate? = nil, now: Date
    ) throws(CadenceError) -> InsightsFigures {
        let today = journal.today()
        let summary: Summary
        if let from, let to {
            summary = try journal.summary(from: from, to: to, label: range.rawValue)
        } else {
            summary = try journal.summary(range.summaryRange)
        }
        var previous: Summary?
        if let before = self.previous(range, from: summary.from, to: summary.to) {
            let read = try journal.summary(from: before.from, to: before.to)
            previous = read.countedWorkdays > 0 ? read : nil
        }
        return InsightsFigures(
            range: range, today: today, summary: summary, previous: previous,
            weeks: try journal.weeklySeries(from: summary.from, to: summary.to),
            shape: try journal.dayShape(from: summary.from, to: summary.to),
            days: try days(journal, from: summary.from, to: summary.to, beforeLedger: summary.beforeLedger, now: now),
            streak: try journal.streak(),
            workdaysSoFar: try journal.summary(from: today.adding(days: -historyDays), to: today).countedWorkdays)
    }

    /// The same stretch of the period before: last week to the same weekday, last month to the same day of the month.
    /// A cycle has no earlier cycle to read.
    public static func previous(_ range: InsightsRange, from: LocalDate, to: LocalDate) -> (from: LocalDate, to: LocalDate)? {
        switch range {
        case .week:
            return (from.adding(days: -7), to.adding(days: -7))
        case .month:
            let last = from.adding(days: -1)
            guard let start = LocalDate(year: last.year, month: last.month, day: 1) else { return nil }
            var end = LocalDate(year: last.year, month: last.month, day: to.day)
            var day = to.day
            while end == nil, day > 1 {
                day -= 1
                end = LocalDate(year: last.year, month: last.month, day: day)
            }
            return end.map { (start, $0) }
        case .cycle:
            return nil
        }
    }

    /// Each day of the range as the calendar shows it, by the rules the summary counts with: a workday that is sealed,
    /// whenever the seal was made, is sealed; one whose window closed without a seal is not; one still inside it is open.
    public static func days(
        _ journal: Journal, from: LocalDate, to: LocalDate, beforeLedger: Int, now: Date
    ) throws(CadenceError) -> [ConsistencyFigures.Day] {
        let rules = DayRules(config: journal.config)
        var workdays = 0
        var days: [ConsistencyFigures.Day] = []
        for date in LocalDate.range(from, through: to) {
            let view = try journal.dayView(date).day
            guard view.kind == .workday else {
                days.append(.init(date: date, state: .off(view.kind)))
                continue
            }
            workdays += 1
            // The summary counts the workdays before the ledger began; they are the earliest ones.
            if workdays <= beforeLedger {
                days.append(.init(date: date, state: .beforeLedger))
                continue
            }
            let zone = TimeZone(identifier: view.tz) ?? journal.zone
            if view.sealedAt != nil {
                days.append(.init(date: date, state: .sealed))
            } else if rules.graceClosed(for: date, at: now, in: zone) {
                days.append(.init(date: date, state: .notSealed))
            } else {
                days.append(.init(date: date, state: .open))
            }
        }
        return days
    }
}

// MARK: - The chapters

/// One chapter (section 6.5): label, number, claim, comparison, picture and table.
public struct InsightsChapter: Sendable, Equatable {
    /// The chapter's name in the contract, which is also the word the shell switches on. It is snake_case because that is
    /// how the contract spells every enum.
    public enum ID: String, Sendable, CaseIterable {
        case plan, streak, consistency, delivery, reviews, beyond, slipped, ai
        case dayShape = "day_shape"
    }

    public enum Chart: Sendable, Equatable {
        case weekBars(WeekBarsFigures)
        case streak(StreakRoadFigures)
        case calendar(ConsistencyFigures)
        case split(SplitFigures)
        case strata(StrataFigures)
        case slips(SlipFigures)
        case dayShape(DayShapeFigures)
        case tiles(CountTileFigures)

        public var figures: any ChartFigures {
            switch self {
            case .weekBars(let f): f
            case .streak(let f): f
            case .calendar(let f): f
            case .split(let f): f
            case .strata(let f): f
            case .slips(let f): f
            case .dayShape(let f): f
            case .tiles(let f): f
            }
        }

        /// The picture's name in the contract, which is also the shape the window draws.
        public var kind: String {
            switch self {
            case .weekBars(let f): f.scale == 100 ? "plan_weeks" : "week_bars"
            case .streak: "streak_road"
            case .calendar: "consistency_calendar"
            case .split: "split_bar"
            case .strata: "strata"
            case .slips: "slip_reasons"
            case .dayShape: "day_shape"
            case .tiles: "count_tiles"
            }
        }
    }

    public var id: ID
    public var label: String
    /// The big number, "-" when unknown.
    public var number: String
    /// A small unit after it: "%", "of 20".
    public var unit: String?
    public var claim: String
    public var comparison: String?
    /// Only from three points or more, and it follows the number.
    public var trend: TrendDirection?
    /// Nil when there is nothing to draw.
    public var chart: Chart?
    /// Said in place of the picture when there is none.
    public var note: String?

    public var table: ChartTable? { chart?.figures.table }
}

/// The page for one read: its head, and either the chapters or "Your patterns are still forming."
public struct InsightsPage: Sendable, Equatable {
    public struct Forming: Sendable, Equatable {
        public var workdays: Int
        public var of: Int
    }

    /// "October, 1 - 29 Oct".
    public var label: String
    /// The page's one plain sentence.
    public var title: String
    public var forming: Forming?
    public var chapters: [InsightsChapter]

    public static let formingTitle = String(localized: "Your patterns are still forming.")
    public static let formingClaim = String(localized: "Trends appear after three weeks, because two points are not a pattern.")
    public static let formingComparison = String(localized: "Until then, here is what is already true.")

    /// The page for `data`, or the forming page when there is no store yet.
    public init(_ data: InsightsFigures?, showsStreak: Bool, locale: Locale) {
        let dates = ChartDates(locale: locale)
        guard let data else {
            label = String(localized: "Insights")
            title = Self.formingTitle
            forming = Forming(workdays: 0, of: InsightsLoader.formingWorkdays)
            chapters = []
            return
        }
        let s = data.summary
        switch data.range {
        case .week: label = String(localized: "Week \(ChartDates.isoWeek(s.from)), \(dates.compactRange(s.from, s.to))")
        case .month: label = "\(dates.month(s.from)), \(dates.compactRange(s.from, s.to))"
        case .cycle: label = String(localized: "Cycle, \(dates.compactRange(s.from, s.to))")
        }
        let streak = Self.streak(data)
        if data.workdaysSoFar < InsightsLoader.formingWorkdays {
            title = Self.formingTitle
            forming = Forming(workdays: data.workdaysSoFar, of: InsightsLoader.formingWorkdays)
            chapters = showsStreak ? [streak] : []
            return
        }
        forming = nil
        title = Self.title(s, range: data.range)
        let builder = ChapterBuilder(data: data, dates: dates)
        chapters = [
            builder.plan(), showsStreak ? streak : nil, builder.consistency(), builder.delivery(), builder.reviews(), builder.beyond(),
            builder.slipped(), builder.dayShape(), builder.ai(),
        ].compactMap { $0 }
    }

    static func streak(_ data: InsightsFigures) -> InsightsChapter {
        InsightsChapter(
            id: .streak, label: String(localized: "Streak"), number: String(data.streak.current), claim: String(localized: "Workdays sealed in a row."),
            comparison: String(localized: "Days off never break it."), chart: .streak(StreakRoadFigures(data.streak)))
    }

    /// The plan finding's first sentence, else the first finding's, else a plain statement that nothing is recorded.
    static func title(_ s: Summary, range: InsightsRange) -> String {
        let findings = s.findings
        guard let finding = findings.first(where: { $0.kind == .plan }) ?? findings.first else {
            return String(localized: "Nothing recorded \(range.phrase) yet.")
        }
        return firstSentence(finding.text)
    }

    static func firstSentence(_ text: String) -> String {
        guard let end = text.range(of: ". ") else { return text }
        return String(text[..<end.lowerBound]) + "."
    }
}

/// The chapters of section 5.4, in order, from one read. A claim comes from the findings engine where it states the
/// chapter's point; otherwise it is the chapter's own sentence with the figures filled in. Unknown is "-" and is never
/// drawn as zero.
struct ChapterBuilder {
    let data: InsightsFigures
    let dates: ChartDates

    private var s: Summary { data.summary }
    private var phrase: String { data.range.phrase }

    private func finding(_ kind: FindingKind) -> Finding? { s.findings.first { $0.kind == kind } }

    /// "Same point last week: 12", or nil when there is no earlier stretch to compare with.
    private func compared(_ figure: (Summary) -> String?) -> String? {
        guard let previous = data.previous, let text = figure(previous) else { return nil }
        switch data.range {
        case .week: return String(localized: "Same point last week: \(text)")
        case .month: return String(localized: "Same point in \(dates.month(previous.from)): \(text)")
        case .cycle: return nil
        }
    }

    private var unrecorded: String { String(localized: "Not recorded \(phrase).") }

    func plan() -> InsightsChapter {
        let percent = ChartText.percent(s.planDone, of: s.planTotal)
        let weeks = WeekBarsFigures.plan(data.weeks)
        let claim: String
        if let done = s.planDone, let total = s.planTotal, total > 0 {
            claim = String(localized: "You finished \(done) of the \(ChartText.count(total, String(localized: "task"))) you planned.")
        } else {
            claim = String(localized: "Nothing was planned \(phrase).")
        }
        var comparison = compared { p in ChartText.percent(p.planDone, of: p.planTotal).map { "\($0)%" } }
        var trend: TrendDirection?
        if let rising = finding(.planTrend) {
            comparison = rising.text
            trend = rising.figures.objectValue?["direction"]?.stringValue.flatMap(TrendDirection.init(rawValue:))
        }
        let drawn = weeks.bars.contains { $0.value != nil }
        return InsightsChapter(
            id: .plan, label: String(localized: "Plan"), number: percent.map(String.init) ?? ChartText.unknown, unit: percent == nil ? nil : "%",
            claim: claim, comparison: comparison, trend: trend, chart: drawn ? .weekBars(weeks) : nil,
            note: drawn ? nil : unrecorded)
    }

    func consistency() -> InsightsChapter {
        let calendar = ConsistencyFigures(days: data.days, locale: dates.locale)
        var claim = String(localized: "Days closed \(phrase).")
        let gaps = calendar.notSealed
        if s.sealedWorkdays == nil {
            claim = String(localized: "No workday has closed \(phrase) yet.")
        } else if gaps.isEmpty {
            claim += String(localized: " Every one is sealed.")
        } else if gaps.count == 1, let gap = gaps.first {
            claim += String(localized: " Only \(dates.short(gap)) is not sealed.")
        } else {
            claim += String(localized: " \(gaps.count) are not sealed.")
        }
        return InsightsChapter(
            id: .consistency, label: String(localized: "Consistency"), number: ChartText.value(s.sealedWorkdays),
            unit: s.sealedWorkdays == nil ? nil : String(localized: "of \(s.countedWorkdays)"), claim: claim,
            comparison: compared { p in p.sealedWorkdays.map { String(localized: "\($0) of \(p.countedWorkdays)") } },
            chart: calendar.days.isEmpty ? nil : .calendar(calendar))
    }

    func delivery() -> InsightsChapter {
        let split = SplitFigures(merged: s.mergedPRs, assigned: s.assignedPRs, selfStarted: s.selfInitiatedPRs)
        let claim: String
        if let own = finding(.selfInitiated) {
            claim = own.text
        } else if s.mergedPRs == 0 {
            claim = String(localized: "No PRs merged \(phrase).")
        } else {
            claim = String(localized: "PRs merged, and how many were your own idea.")
        }
        let drawn = (split?.merged ?? 0) > 0
        return InsightsChapter(
            id: .delivery, label: String(localized: "Delivery"), number: ChartText.value(s.mergedPRs), claim: claim,
            comparison: compared { p in p.mergedPRs.map(String.init) }, chart: drawn ? split.map { .split($0) } : nil,
            note: s.mergedPRs == nil ? unrecorded : nil)
    }

    func reviews() -> InsightsChapter {
        let weeks = WeekBarsFigures.reviews(data.weeks)
        let claim = finding(.reviewCadence)?.text ?? (s.reviews == nil ? String(localized: "Reviews given.") : String(localized: "Reviews given \(phrase)."))
        let drawn = weeks.bars.contains { $0.value != nil }
        return InsightsChapter(
            id: .reviews, label: String(localized: "Reviews"), number: ChartText.value(s.reviews), claim: claim,
            comparison: compared { p in p.reviews.map(String.init) }, chart: drawn ? .weekBars(weeks) : nil,
            note: drawn ? nil : unrecorded)
    }

    func beyond() -> InsightsChapter {
        let strata = StrataFigures(kindCounts: s.kindCounts)
        let claim = finding(.presence)?.text ?? String(localized: "Things you did that were never on the plan.")
        return InsightsChapter(
            id: .beyond, label: String(localized: "Beyond the plan"), number: ChartText.value(strata?.total), claim: claim,
            comparison: compared { p in StrataFigures(kindCounts: p.kindCounts).map { String($0.total) } },
            chart: (strata?.total ?? 0) > 0 ? strata.map { .strata($0) } : nil, note: strata == nil ? unrecorded : nil)
    }

    func slipped() -> InsightsChapter {
        let slips = SlipFigures(slipsByReason: s.slipsByReason)
        let claim: String
        if let slips, let top = slips.reasons.first {
            let total = slips.total
            let lead = total == 1 ? String(localized: "The 1 slip") : top.count == total ? String(localized: "All \(total) slips") : String(localized: "\(top.count) of \(total) slips")
            let verb = top.label == String(localized: "No reason given") ? String(localized: "had no reason given") : "\(top.count == 1 ? String(localized: "was") : String(localized: "were")) \(top.label.lowercased())"
            claim = "\(lead) \(verb)."
        } else if slips != nil {
            claim = String(localized: "None slipped.")
        } else {
            claim = String(localized: "Nothing was planned \(phrase).")
        }
        return InsightsChapter(
            id: .slipped, label: String(localized: "Slipped"), number: ChartText.value(slips?.total), claim: claim,
            comparison: compared { p in SlipFigures(slipsByReason: p.slipsByReason).map { String($0.total) } },
            chart: (slips?.total ?? 0) > 0 ? slips.map { .slips($0) } : nil)
    }

    func dayShape() -> InsightsChapter {
        let shape = DayShapeFigures(shape: data.shape, locale: dates.locale)
        return InsightsChapter(
            id: .dayShape, label: String(localized: "Day shape"), number: s.firstActivity?.median ?? ChartText.unknown,
            claim: finding(.dayShape)?.text ?? String(localized: "Your usual start and end."),
            comparison: String(localized: "From workdays only, so days off never move it."), chart: shape.isEmpty ? nil : .dayShape(shape),
            note: shape.isEmpty ? unrecorded : nil)
    }

    func ai() -> InsightsChapter {
        var claim = String(localized: "Claude Code sessions.")
        if let days = s.aiDays, s.aiCountedDays > 0 {
            claim = String(localized: "Claude Code sessions, on \(days) of \(ChartText.count(s.aiCountedDays, String(localized: "workday"))).")
        }
        var comparison: String?
        var assisted: CountTileFigures.Tile?
        if let merges = s.assistedMerges, merges.share.of > 0 {
            let of = merges.share.of
            let marker = merges.unrecorded > 0 ? String(localized: " with a recorded marker") : ""
            let verb = merges.share.value == 1 ? String(localized: "was") : String(localized: "were")
            comparison = String(localized: "\(merges.share.value) of your \(of) merged \(of == 1 ? String(localized: "PR") : String(localized: "PRs"))\(marker) \(verb) AI-assisted.")
            assisted = .init(value: String(localized: "\(merges.share.value) of \(of)"), label: String(localized: "Merged PRs AI-assisted"), family: .ai)
        }
        let tiles = CountTileFigures([
            s.aiSessions.map { .init(value: String($0), label: String(localized: "Claude Code sessions"), family: .ai) },
            s.aiDays.flatMap { days in s.aiCountedDays > 0 ? .init(value: String(localized: "\(days) of \(s.aiCountedDays)"), label: String(localized: "Workdays with AI"), family: .ai) : nil },
            assisted,
        ])
        return InsightsChapter(
            id: .ai, label: String(localized: "AI"), number: ChartText.value(s.aiSessions), claim: claim, comparison: comparison,
            chart: tiles.tiles.isEmpty ? nil : .tiles(tiles), note: tiles.tiles.isEmpty ? unrecorded : nil)
    }
}
