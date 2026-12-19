import CadenceCore
import Foundation
import Testing

@testable import CadenceLogic

/// `←` and `→` in Today (docs/SPEC.md section 4.8): earlier days only, read only, and back to the live day on leaving.
@MainActor @Suite struct DayBrowserTests {
    typealias Home = DayStoreLoaderTests.Home
    static let today = LocalDate(year: 2026, month: 9, day: 21)!

    /// Counts the reads it is asked for; every read fails, which is enough for the stepping rules.
    final class Counter: @unchecked Sendable {
        private let lock = NSLock()
        private var asked: [LocalDate] = []
        var days: [LocalDate] { lock.withLock { asked } }
        func read(_ day: LocalDate) { lock.withLock { asked.append(day) } }
    }

    static func browser(_ counter: Counter = Counter()) -> DayBrowser {
        DayBrowser(read: { day in
            counter.read(day)
            return nil
        })
    }

    func until(timeout: Duration = .seconds(15), _ condition: () -> Bool) async -> Bool {
        let deadline = ContinuousClock.now.advanced(by: timeout)
        while ContinuousClock.now < deadline {
            if condition() { return true }
            try? await Task.sleep(for: .milliseconds(5))
        }
        return condition()
    }

    @Test func stepsBackAndForwardAndNeverPastToday() {
        let days = Self.browser()
        #expect(days.shown == nil)
        days.step(by: 1, today: Self.today)
        #expect(days.shown == nil, "there is nothing after today")
        days.step(by: -1, today: Self.today)
        #expect(days.shown == Self.today.adding(days: -1))
        days.step(by: -1, today: Self.today)
        #expect(days.shown == Self.today.adding(days: -2))
        days.step(by: 1, today: Self.today)
        #expect(days.shown == Self.today.adding(days: -1))
        days.step(by: 1, today: Self.today)
        #expect(days.shown == nil, "stepping onto today is the live day")
        #expect(days.load == .loading)
        days.step(by: 1, today: Self.today)
        #expect(days.shown == nil)
    }

    @Test func withoutAReaderTodayStaysLive() {
        let days = DayBrowser()
        #expect(!days.canStep)
        days.step(by: -1, today: Self.today)
        #expect(days.shown == nil)
    }

    @Test func readsOnArrivalAndAgainOnRefreshOnlyWhileShown() async {
        let counter = Counter()
        let days = Self.browser(counter)
        days.refresh()
        days.step(by: -1, today: Self.today)
        #expect(await until { days.reads == 1 })
        #expect(counter.days == [Self.today.adding(days: -1)])
        if case .failed = days.load {} else { Issue.record("a read that fails is the error state, not old numbers") }
        days.refresh()
        #expect(await until { days.reads == 2 })
        #expect(counter.days.count == 2)
        days.backToToday()
        days.refresh()
        try? await Task.sleep(for: .milliseconds(50))
        #expect(counter.days.count == 2, "the live day is read by the day model, not here")
    }

    @Test func escapeAndBackToTodayReturnToTheLiveDay() {
        let days = Self.browser()
        days.step(by: -3, today: Self.today)
        #expect(days.shown(today: Self.today) == Self.today.adding(days: -3))
        days.backToToday()
        #expect(days.shown == nil)
        #expect(days.shown(today: Self.today) == nil)
    }

    @Test func theDayBoundaryReturnsToTheLiveDay() {
        let days = Self.browser()
        days.step(by: -1, today: Self.today)
        let tomorrow = Self.today.adding(days: 1)
        // Before anyone is told, the day picked under yesterday's live day is not shown under today's.
        #expect(days.shown(today: tomorrow) == nil)
        days.follow(today: Self.today)
        #expect(days.shown == Self.today.adding(days: -1), "the same live day keeps the earlier day")
        days.follow(today: tomorrow)
        #expect(days.shown == nil)
    }

    @Test func leavingTodayReturnsToTheLiveDay() {
        let navigation = WindowNavigation(days: Self.browser())
        navigation.days.step(by: -1, today: Self.today)
        navigation.open(.today)
        #expect(navigation.days.shown != nil, "opening Today again keeps the day")
        navigation.open(.log)
        #expect(navigation.days.shown == nil)
        navigation.open(.today)
        navigation.days.step(by: -1, today: Self.today)
        navigation.openSettings(pane: nil)
        #expect(navigation.days.shown == nil)
    }

    // MARK: Read only

}
