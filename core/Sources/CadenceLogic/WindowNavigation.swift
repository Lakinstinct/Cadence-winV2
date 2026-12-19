import CadenceCore
import Foundation
import Observation

public enum WindowSection: String, CaseIterable, Sendable {
    case today, log, insights, recap, proof, inbox, settings

    /// The segmented control, in order. Inbox and Settings are buttons beside it.
    public static let tabs: [WindowSection] = [.today, .log, .insights, .recap, .proof]

    public var title: String {
        switch self {
        case .today: String(localized: "Today")
        case .log: String(localized: "Log")
        case .insights: String(localized: "Insights")
        case .recap: String(localized: "Recap")
        case .proof: String(localized: "Proof")
        case .inbox: String(localized: "Inbox")
        case .settings: String(localized: "Settings")
        }
    }
}


/// Where the window is. The panel and notifications open it to a section through this.
@MainActor @Observable
public final class WindowNavigation {
    public var section: WindowSection {
        didSet {
            // Today shows the live day again once you leave it.
            if section != .today { days.backToToday() }
            // A search nobody took does not wait for a later visit to the Log.
            if section != .log { searchPending = false }
        }
    }
    /// ⌘F was pressed outside the Log: the Log puts the cursor in its search field when it shows, and takes this.
    public private(set) var searchPending = false
    /// The Settings pane to show, such as "Sources". Nil is the first pane.
    public var settingsPane: String?
    /// The earlier day Today shows, when you step back with `←`.
    public let days: DayBrowser

    public init(section: WindowSection = .today, days: DayBrowser = DayBrowser()) {
        self.section = section
        self.days = days
    }

    public func open(_ section: WindowSection) {
        self.section = section
    }

    public func openSettings(pane: String?) {
        settingsPane = pane
        section = .settings
    }

    /// ⌘F from any section (section 4.8): the Log, with its search field to take the cursor.
    public func openSearch() {
        section = .log
        searchPending = true
    }

    /// Whether a search was waiting, which is then no longer.
    @discardableResult
    public func takeSearch() -> Bool {
        defer { searchPending = false }
        return searchPending
    }
}
