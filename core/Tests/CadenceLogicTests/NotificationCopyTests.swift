import CadenceCore
import Foundation
import Testing

@testable import CadenceLogic

/// UI-NOTIF-03: the words the core puts in a notification carry counts and never an entry title.
///
/// The claim cannot be carried by a picture. The body is a string the core sends, so a picture of a toast proves what
/// the core answered on the day the picture was taken, not what it will say tomorrow. It is proved here instead, in
/// two halves: the words a person would read carry counts and none of the day's titles, and the facts those words are
/// written from have no field that could carry an entry title in the first place. The second half is the one that
/// keeps holding after somebody adds a field in a hurry.
@Suite struct NotificationCopyTests {
    static let kolkata = TimeZone(identifier: "Asia/Kolkata")!
    static func at(_ text: String) -> Date { Timestamp.parse(text)! }
    static func day(_ text: String) -> LocalDate { LocalDate(text)! }

    /// Titles long enough that a body which leaked one is unmistakable, and short enough not to be clipped.
    static let titles = ["Write the ADR for the ingest pipeline", "Review the RFC"]

    static func facts(items: Int? = 7) -> NotificationFacts {
        NotificationFacts(
            day: Self.day("2026-09-24"), committed: false, sealed: false, carried: Self.titles, open: Self.titles,
            items: items, reviewsWaiting: 1)
    }

    static func input(showTitles: Bool, facts: NotificationFacts? = nil) -> NotificationInput {
        NotificationInput(
            now: Self.at("2026-09-24T09:02:00+05:30"), zone: Self.kolkata,
            rules: DayRules(workdays: [.mon, .tue, .wed, .thu, .fri], boundary: .standard), declared: [:],
            reminders: [Config.Reminder(kind: .plan, after: "dayStart+2m"), Config.Reminder(kind: .wrap, at: "17:30")],
            showTitles: showTitles, facts: facts ?? Self.facts(), snoozed: [], skippedPlanDays: [])
    }

    @Test func thePlanPromptSaysWhatIsCarriedAndNoTitle() throws {
        let prompt = try #require(NotificationPlan.planPrompt(Self.input(showTitles: false)))
        #expect(prompt.body.contains("2 carried"))
        #expect(prompt.body.contains("1 review waiting on you"))
        for title in Self.titles {
            #expect(!prompt.body.contains(title), "the plan prompt carries an entry title")
        }
    }

    @Test func theWrapUpSaysTheCountsAndNoTitle() throws {
        let input = Self.input(showTitles: false)
        let today = try #require(NotificationPlan.wrapReminders(input).first { $0.day == Self.day("2026-09-24") })
        #expect(today.body.contains("2 tasks open"))
        #expect(today.body.contains("7 items logged"))
        for title in Self.titles {
            #expect(!today.body.contains(title), "the wrap-up carries an entry title")
        }
    }

    /// Titles on is the one setting that lets a task title into a body, and even then nothing of the day's own entries
    /// can appear: there is nowhere for one to come from.
    @Test func titlesOnShowsTheTasksAndStillNoEntryTitle() throws {
        let input = Self.input(showTitles: true)
        let today = try #require(NotificationPlan.wrapReminders(input).first { $0.day == Self.day("2026-09-24") })
        #expect(today.body.contains("2 tasks open"))
        #expect(today.body.contains("7 items logged"))
        #expect(today.body.contains(Self.titles[0]))
    }

    /// The guard that outlives this file: the facts a body is written from hold counts and task titles, and no field
    /// that could carry an entry title. Adding one fails here before it can reach a lock screen.
    @Test func theFactsHaveNoFieldThatCouldCarryAnEntryTitle() {
        let fields = Set(Mirror(reflecting: Self.facts()).children.compactMap(\.label))
        #expect(
            fields == ["day", "committed", "sealed", "carried", "open", "items", "reviewsWaiting"],
            "NotificationFacts gained or lost a field. If one of them can hold an entry title, the copy rule of section 4.7 is broken and this test is where it is caught.")
    }

    /// What could not be read is left out rather than written as a zero, which is the other way a count can lie.
    @Test func anUnreadCountIsLeftOutRatherThanWrittenAsZero() throws {
        let facts = NotificationFacts(day: Self.day("2026-09-24"), committed: false, sealed: false, items: nil)
        let input = Self.input(showTitles: false, facts: facts)
        let today = try #require(NotificationPlan.wrapReminders(input).first { $0.day == Self.day("2026-09-24") })
        #expect(!today.body.contains("0 items"))
        #expect(!today.body.contains("0 tasks"))
    }
}
