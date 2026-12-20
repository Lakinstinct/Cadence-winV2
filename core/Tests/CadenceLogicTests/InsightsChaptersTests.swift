import Foundation
import Testing

@testable import CadenceCore
import CadenceLogic

/// The nine chapters of Insights (docs/SPEC.md section 5.4): their order, their pictures and what a chapter says when it
/// has nothing to draw. The figures are built here rather than read from a store, so the test is about the builder alone.
@Suite struct InsightsChaptersTests {
    static let locale = Locale(identifier: "en_GB")

    static func spread(_ median: String) -> ClockSpread {
        ClockSpread(median: median, earliest: median, latest: median, days: 8)
    }

    static func day(_ text: String, _ state: ConsistencyFigures.State) -> ConsistencyFigures.Day {
        ConsistencyFigures.Day(date: LocalDate(text)!, state: state)
    }

    /// A month with something in every chapter: a plan, a calendar, PRs, slips, a day shape and AI.
    static func figures() -> InsightsFigures {
        let summary = Summary(
            label: "month", from: LocalDate("2026-10-01")!, to: LocalDate("2026-10-31")!, zone: "Asia/Kolkata", workdays: 20,
            sealedWorkdays: 18, countedWorkdays: 18, beforeLedger: 0, planDone: 30, planTotal: 40,
            slipsByReason: ["blocked": 3, "too_big": 1],
            mergedPRs: 10, assignedPRs: 6, selfInitiatedPRs: 4, reviews: 12, entries: 40,
            entriesByFamily: ["delivery": 20, "review": 12, "leadership": 8],
            firstActivity: spread("09:40"), lastActivity: spread("18:10"),
            aiDays: 5, aiCountedDays: 18, aiSessions: 12, outputTokens: 40_000, tokenSources: ["endpoint": 5],
            streak: Streak(current: 7, best: 11, pausedBy: [], atRisk: false),
            kindCounts: ["meeting.led": 4, "decision.challenged": 2])
        let weeks = (0..<4).map { week in
            WeekPoint(
                monday: LocalDate("2026-10-05")!.adding(days: 7 * week), planDone: 7, planTotal: 10, mergedPRs: 2,
                reviews: 3, partial: week == 3)
        }
        let shape = [Weekday.mon, .tue, .wed, .thu, .fri].map { weekday in
            WeekdayShape(weekday: weekday, firstActivity: spread("09:40"), lastActivity: spread("18:10"))
        }
        let days = (0..<20).map { offset in
            day(LocalDate("2026-10-01")!.adding(days: offset).description, offset == 4 ? .notSealed : .sealed)
        }
        return InsightsFigures(
            range: .month, today: LocalDate("2026-10-31")!, summary: summary, previous: nil, weeks: weeks, shape: shape,
            days: days, streak: summary.streak, workdaysSoFar: 60)
    }

    @Test func theNineChaptersComeInTheMacsOrderWithTheirOwnPictures() {
        let page = InsightsPage(Self.figures(), showsStreak: true, locale: Self.locale)
        #expect(page.forming == nil)
        #expect(page.chapters.map(\.id) == [.plan, .streak, .consistency, .delivery, .reviews, .beyond, .slipped, .dayShape, .ai])
        #expect(page.chapters.map { $0.chart?.kind ?? "-" } == [
            "plan_weeks", "streak_road", "consistency_calendar", "split_bar", "week_bars", "strata", "slip_reasons",
            "day_shape", "count_tiles",
        ])
        // The numbers the Mac puts on each chapter, from the same summary.
        #expect(page.chapters.map(\.number) == ["75", "7", "18", "10", "12", "6", "4", "09:40", "12"])
        #expect(page.chapters[0].unit == "%")
        #expect(page.chapters[2].unit == "of 18")
        // A chapter with a picture has the table twin the picture was drawn from.
        #expect(page.chapters.allSatisfy { $0.table?.rows.isEmpty == false })
    }

    @Test func aChapterWithNothingToDrawSaysWhyInstead() {
        let blank = Summary(
            label: "week", from: LocalDate("2026-10-26")!, to: LocalDate("2026-10-31")!, zone: "Asia/Kolkata", workdays: 0,
            sealedWorkdays: nil, countedWorkdays: 0, beforeLedger: 0, planDone: nil, planTotal: nil, slipsByReason: nil,
            mergedPRs: nil, assignedPRs: nil, selfInitiatedPRs: nil, reviews: nil, entries: nil, entriesByFamily: nil,
            firstActivity: nil, lastActivity: nil, aiDays: nil, aiCountedDays: 0, aiSessions: nil, outputTokens: nil,
            tokenSources: [:], streak: Streak())
        let figures = InsightsFigures(
            range: .week, today: LocalDate("2026-10-31")!, summary: blank, previous: nil, weeks: [], shape: [], days: [],
            streak: blank.streak, workdaysSoFar: 60)
        let page = InsightsPage(figures, showsStreak: true, locale: Self.locale)
        #expect(page.chapters.count == 9)
        // The streak draws at zero too: a road with nothing on it yet is still a road. Every other chapter has no picture.
        #expect(page.chapters.filter { $0.id != .streak }.allSatisfy { $0.chart == nil })
        #expect(page.chapters.first { $0.id == .plan }?.note == "Not recorded this week.")
        #expect(page.chapters[0].number == "-", "unknown prints as -, and is never drawn as zero")
    }

    @Test func theFormingPageKeepsTheStreakAndSaysHowFarAlongItIs() {
        var figures = Self.figures()
        figures.workdaysSoFar = 3
        let page = InsightsPage(figures, showsStreak: true, locale: Self.locale)
        #expect(page.title == InsightsPage.formingTitle)
        #expect(page.forming?.workdays == 3 && page.forming?.of == InsightsLoader.formingWorkdays)
        #expect(page.chapters.map(\.id) == [.streak])
    }
}
