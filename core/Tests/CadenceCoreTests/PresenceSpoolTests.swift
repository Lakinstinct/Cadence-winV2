import Foundation
import Testing

@testable import CadenceCore

@Suite struct PresenceSpoolTests {
    static let kolkata = TimeZone(identifier: "Asia/Kolkata")!

    /// "day start-end" in local time, for readable expectations.
    static func shown(_ result: PresenceSpoolResult, zone: TimeZone = kolkata) -> [String] {
        result.spans.map {
            "\($0.day) \(Timestamp.local($0.start, in: zone).dropFirst(11))-\(Timestamp.local($0.end, in: zone).dropFirst(11))"
        }
    }

    @Test func spansAndDayStarts() {
        let text = """
            {"type":"day.started","day":"2025-03-04","tz":"Asia/Kolkata","at":"2025-03-04T09:00:00+05:30","source":"powerlog"}
            {"type":"presence.span","day":"2025-03-04","tz":"Asia/Kolkata","start":"2025-03-04T09:00:00+05:30","end":"2025-03-04T11:00:00+05:30","source":"powerlog"}
            {"type":"presence.span","day":"2025-03-04","tz":"Asia/Kolkata","start":"2025-03-04T12:00:00+05:30","end":"2025-03-04T14:30:00+05:30","source":"powerlog"}

            """
        let result = PresenceSpoolParser.parse(text)
        #expect(
            Self.shown(result) == [
                "2025-03-04 09:00:00+05:30-11:00:00+05:30",
                "2025-03-04 12:00:00+05:30-14:30:00+05:30",
            ])
        #expect(result.dayStarts == 1)
        #expect(result.malformed == 0)
    }

    @Test func badLinesAreSkipped() {
        let text = """
            not json
            {"type":"presence.span","day":"2025-03-04","start":"2025-03-04T09:00:00+05:30"}
            {"type":"presence.span","day":"2025-03-04","start":"2025-03-04T14:30:00+05:30","end":"2025-03-04T12:00:00+05:30"}
            {"type":"presence.span","day":"not a day","start":"2025-03-04T09:00:00+05:30","end":"2025-03-04T11:00:00+05:30"}
            {"type":"something.else","day":"2025-03-04"}
            {"type":"presence.span","day":"2025-03-04","start":"2025-03-04T09:00:00+05:30","end":"2025-03-04T11:00:00+05:30"}
            """
        let result = PresenceSpoolParser.parse(text)
        #expect(result.spans.count == 1)
        #expect(result.dayStarts == 0)
        #expect(result.malformed == 5)
    }

    @Test func offsetsCarryTheInstant() {
        // Each timestamp has its own UTC offset, so a line means the same instant in any zone.
        let text = """
            {"type":"presence.span","day":"2025-03-04","start":"2025-03-04T09:00:00+05:30","end":"2025-03-04T04:30:00+00:00"}
            """
        let result = PresenceSpoolParser.parse(text)
        #expect(result.spans.count == 1)
        #expect(result.malformed == 0)
        #expect(result.spans[0].end.timeIntervalSince(result.spans[0].start) == 3600)
    }
}
