import CadenceCore
import Foundation

/// The words the Log and the Inbox share, ported from the Mac's `Sources/CadenceUI/Log/LogContent.swift` (`EntryWords`)
/// and `Sources/CadenceUI/Inbox/InboxContent.swift` (`why`).
///
/// They are pure copy: no view, no state, nothing that needs SwiftUI. They are here rather than in the shell because the
/// contract asks the core for these sentences (`InboxItemDto.Why`), and the shell has no business inventing a second set
/// of words for the same fact. Moved from `CadenceUI` with the sentences unchanged.
public enum EntryCopy {
    /// A source's name as a sentence says it: "GitHub", "Claude Code", "you", "an agent", or the name in title case.
    public static func source(_ name: String) -> String {
        switch name {
        case "github": String(localized: "GitHub")
        case "claude-code": String(localized: "Claude Code")
        case "app", "cli": String(localized: "you")
        case "mcp": String(localized: "an agent")
        default:
            name.split(separator: "-").enumerated()
                .map { $0.offset == 0 ? $0.element.prefix(1).uppercased() + $0.element.dropFirst() : String($0.element) }
                .joined(separator: " ")
        }
    }

    /// Why a proposal is here: dictation first, then an agent, then backfill, then its origin.
    public static func why(_ entry: Entry, month: (LocalDate) -> String = monthName) -> String {
        if case .bool(true)? = entry.attrs["dictated"] { return String(localized: "From your dictation") }
        if entry.origin == .agent {
            if let name = entry.source, !name.isEmpty { return String(localized: "Proposed by \(source(name))") }
            return String(localized: "Proposed by an agent")
        }
        if entry.backfilled, let day = LocalDate(entry.day) { return String(localized: "From the \(month(day)) backfill") }
        switch entry.origin {
        case .collected:
            return String(localized: "Collected from \(entry.source.map(source) ?? String(localized: "a source"))")
        case .observed: return String(localized: "Observed on this Mac")
        case .agent, .selfReported: return String(localized: "Saved for your review")
        }
    }

    /// The month a day falls in, in the reader's own words ("March").
    public static func monthName(_ day: LocalDate) -> String {
        var calendar = Calendar(identifier: .gregorian)
        calendar.timeZone = TimeZone(secondsFromGMT: 0)!
        guard let date = calendar.date(from: DateComponents(year: day.year, month: day.month, day: day.day))
        else { return "" }
        let months = DateFormatter()
        months.locale = .current
        months.timeZone = TimeZone(secondsFromGMT: 0)
        months.setLocalizedDateFormatFromTemplate("MMMM")
        return months.string(from: date)
    }
}
