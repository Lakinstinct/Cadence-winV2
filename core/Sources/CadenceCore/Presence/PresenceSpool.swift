import Foundation

/// What a read of a presence-win spool found.
public struct PresenceSpoolResult: Sendable, Equatable {
    /// Awake spans from `presence.span` lines, in file order.
    public var spans: [PowerLogSpan]
    /// `day.started` lines seen.
    public var dayStarts: Int
    /// Lines that could not be read. Skipped.
    public var malformed: Int

    public init(spans: [PowerLogSpan], dayStarts: Int, malformed: Int) {
        self.spans = spans
        self.dayStarts = dayStarts
        self.malformed = malformed
    }
}

/// Reads the presence-win spool: one NDJSON file per workday, `presence-YYYY-MM-DD.ndjson`, each line a
/// `presence.span` (day, start, end) or a `day.started`. Timestamps carry their own UTC offset, so each one
/// is a real instant. Unreadable lines are skipped, never fatal.
public enum PresenceSpoolParser {
    /// Parses NDJSON text. The workday comes from each line's own `day` field, not the file name.
    public static func parse(_ text: String) -> PresenceSpoolResult {
        var spans: [PowerLogSpan] = []
        var dayStarts = 0
        var malformed = 0
        for raw in text.split(whereSeparator: \.isNewline) {
            let line = String(raw).trimmingCharacters(in: .whitespaces)
            guard !line.isEmpty else { continue }
            guard let root = try? JSONParser.parse(line), let object = root.objectValue,
                let type = object["type"]?.stringValue
            else {
                malformed += 1
                continue
            }
            switch type {
            case "day.started":
                dayStarts += 1
            case "presence.span":
                guard let dayText = object["day"]?.stringValue, let day = LocalDate(dayText),
                    let startText = object["start"]?.stringValue, let start = Timestamp.parse(startText),
                    let endText = object["end"]?.stringValue, let end = Timestamp.parse(endText), end > start
                else {
                    malformed += 1
                    continue
                }
                spans.append(PowerLogSpan(day: day, start: start, end: end))
            default:
                malformed += 1
            }
        }
        return PresenceSpoolResult(spans: spans, dayStarts: dayStarts, malformed: malformed)
    }
}
