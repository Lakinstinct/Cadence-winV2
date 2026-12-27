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

    /// UI-CAP-13 and the inline half of UI-CAP-05: where a chip's words are, in the unit a Windows text field slices with. The
    /// span has to cut the line to the chip's own text, and a chip that is not words in the line has to have none - a zero
    /// standing in for "no span" would slice the wrong end of the line, which is worse than a key that does nothing.
    @Test func aChipsSpanSlicesTheLineToItsOwnWords() throws {
        let chips = CaptureAdapter.chips(for: CaptureDraft(text: Self.line), context: try context())
        let ticket = try #require(chips.first { $0.role == .ticket })
        let span = try #require(CaptureAdapter.span(of: ticket.range, in: Self.line))
        let units = Array(Self.line.utf16)
        let slice = String(decoding: units[span.start..<(span.start + span.length)], as: UTF16.self)
        #expect(slice == "ACME-482913")
        #expect(span.length == ticket.value.utf16.count)
        let kind = try #require(chips.first { $0.role == .kind })
        #expect(CaptureAdapter.span(of: kind.range, in: Self.line) == nil)
    }

    /// The quick-note shortcut: the kind is the one the person picked, not the one the words would have given.
    @Test func theQuickNoteKeepsTheKindItStartedWith() throws {
        let chips = CaptureAdapter.chips(for: CaptureDraft(text: Self.line, kind: .note), context: try context())
        #expect(names(chips) == ["kind Note", "ticket ACME-482913 assigned", "duration 45m", "time now"])
    }
}
