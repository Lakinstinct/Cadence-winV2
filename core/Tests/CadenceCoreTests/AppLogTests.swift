import Foundation
import Testing

@testable import CadenceCore

/// The app's log (docs/SPEC.md section 13): an operation, an outcome and a time. Nothing else fits.
@Suite struct AppLogTests {
    static func isShapedLikeALogLine(_ message: String) -> Bool {
        message.range(
            of: #"^[a-z]+\.[A-Za-z]+ (ok|failed code=[a-z_]+|retry code=[a-z_]+ attempt=\d+|gave up code=[a-z_]+ attempt=\d+) \d+ms$"#,
            options: .regularExpression) != nil
    }

    @Test func everyOperationAndOutcomeIsShapedLikeALogLine() {
        for op in LogOperation.allCases {
            for code in LogCode.allCases {
                let outcomes: [LogRecord.Outcome] = [.ok, .failed(code), .retry(code, attempt: 2), .gaveUp(code, attempt: 3)]
                for outcome in outcomes {
                    let record = LogRecord(.store, op, outcome, millis: 12)
                    #expect(Self.isShapedLikeALogLine(record.message), "\(record.message)")
                }
            }
        }
    }

    @Test func levelsFollowTheOutcome() {
        #expect(LogRecord(.store, .storeOpen, .failed(.missing), millis: 1).level == .info)
        #expect(LogRecord(.store, .storeOpen, .failed(.busy), millis: 1).level == .error)
        #expect(LogRecord(.writer, .writeLog, .retry(.busy, attempt: 1), millis: 1).level == .notice)
        #expect(LogRecord(.writer, .writeLog, .ok, millis: LogRecord.slowMillis).level == .notice)
        #expect(LogRecord(.presence, .presenceSample, .ok, millis: 1).level == .debug)
    }

    @Test func theFileSinkWritesOneShapedLinePerRecordAndKeepsNoFreeText() throws {
        let dir = FileManager.default.temporaryDirectory.appendingPathComponent("applog-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: dir) }
        let file = dir.appendingPathComponent("logs").appendingPathComponent("app.log")
        let sink = FileLogSink(file: file)
        sink.log(LogRecord(.writer, .writeLog, .ok, millis: 12))
        sink.log(LogRecord(.store, .dayLoad, .failed(.busy), millis: 3))
        sink.log(LogRecord(.presence, .presenceSample, .ok, millis: 1))  // debug: not written
        let lines = try String(contentsOf: file, encoding: .utf8).split(separator: "\n").map(String.init)
        #expect(lines.count == 2)
        for line in lines {
            let parts = line.split(separator: " ", maxSplits: 2).map(String.init)
            #expect(parts.count == 3)
            #expect(Self.isShapedLikeALogLine(parts[2]), "\(line)")
        }
    }

    @Test func theFileRollsOverAtItsLimit() throws {
        let dir = FileManager.default.temporaryDirectory.appendingPathComponent("applog-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: dir) }
        let file = dir.appendingPathComponent("app.log")
        let sink = FileLogSink(file: file, maxBytes: 200)
        for _ in 0..<20 { sink.log(LogRecord(.writer, .writeLog, .ok, millis: 5)) }
        #expect(FileManager.default.fileExists(atPath: file.appendingPathExtension("1").path))
        let size = (try FileManager.default.attributesOfItem(atPath: file.path))[.size] as? Int ?? 0
        #expect(size < 400)
    }
}
