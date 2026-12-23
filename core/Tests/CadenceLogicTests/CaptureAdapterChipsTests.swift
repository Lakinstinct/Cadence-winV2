import CadenceCore
import Foundation
import Testing

@testable import CadenceLogic

/// The chips the bar draws for the line the capture-bar sheets use, through the same function the bridge answers with.
///
/// The harness gives its sheets a stub parse so a sheet can prove the drawing without a dependency, and a stub is only
/// worth having if it agrees with the real answer. These two tests are what hold the two together: if the adapter's chips
/// for that line ever change, the sheet's expectations and the stub have to change with them or the sheet is proving a
/// picture the app does not draw.
@Suite struct CaptureAdapterChipsTests {
    static let zone = TimeZone(identifier: "Asia/Kolkata") ?? .gmt

    /// Thursday 2026-10-29 15:42 in Asia/Kolkata, the same instant CaptureParserTests uses.
    func context() throws -> CaptureContext {
        let now = try #require(ISO8601DateFormatter().date(from: "2026-10-29T15:42:00+05:30"))
        return CaptureContext(now: now, zone: Self.zone, classifier: try TicketClassifier(rules: .standard))
    }

    /// A chip as a person reads it: the small word, the value, and the quiet note after it.
    func names(_ chips: [CaptureChip]) -> [String] {
        chips.map { [$0.label, $0.value, $0.detail].compactMap { $0 }.joined(separator: " ") }
    }

    static let line = "shipped the parser ACME-482913 for 45m"

    @Test func theSheetLineDrawsTheChipsTheSheetExpects() throws {
        let chips = CaptureAdapter.chips(for: CaptureDraft(text: Self.line), context: try context())
        #expect(names(chips) == ["kind Shipped", "ticket ACME-482913 assigned", "duration 45m", "time now"])
    }

    /// The quick-note shortcut: the kind is the one the person picked, not the one the words would have given.
    @Test func theQuickNoteKeepsTheKindItStartedWith() throws {
        let chips = CaptureAdapter.chips(for: CaptureDraft(text: Self.line, kind: .note), context: try context())
        #expect(names(chips) == ["kind Note", "ticket ACME-482913 assigned", "duration 45m", "time now"])
    }
}
