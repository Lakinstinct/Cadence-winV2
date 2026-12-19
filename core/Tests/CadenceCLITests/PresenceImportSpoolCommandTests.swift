import CadenceCore
import Foundation
import Testing

@Suite struct PresenceImportSpoolCommandTests {
    let cli = CLIHome()

    /// A spool with two past days, written with a +05:30 offset so the test does not depend on the runner's zone.
    func writeSpool() throws -> String {
        let dir = cli.home.appendingPathComponent("spool-in")
        try FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        let day1 = """
            {"type":"day.started","day":"2025-03-04","tz":"Asia/Kolkata","at":"2025-03-04T09:00:00+05:30","source":"powerlog"}
            {"type":"presence.span","day":"2025-03-04","tz":"Asia/Kolkata","start":"2025-03-04T09:00:00+05:30","end":"2025-03-04T11:00:00+05:30","source":"powerlog"}
            {"type":"presence.span","day":"2025-03-04","tz":"Asia/Kolkata","start":"2025-03-04T12:00:00+05:30","end":"2025-03-04T14:30:00+05:30","source":"powerlog"}

            """
        let day2 = """
            {"type":"presence.span","day":"2025-03-05","tz":"Asia/Kolkata","start":"2025-03-05T10:00:00+05:30","end":"2025-03-05T10:20:00+05:30","source":"powerlog"}
            not a line
            """
        try day1.write(to: dir.appendingPathComponent("presence-2025-03-04.ndjson"), atomically: false, encoding: .utf8)
        try day2.write(to: dir.appendingPathComponent("presence-2025-03-05.ndjson"), atomically: false, encoding: .utf8)
        try "noise".write(to: dir.appendingPathComponent("notes.txt"), atomically: false, encoding: .utf8)
        return dir.path
    }

    func config() throws {
        try cli.run(["config", "set", "profile.timezone", "Asia/Kolkata"])
    }

    @Test func dryRunPrintsTheTableAndWritesNothing() throws {
        defer { cli.remove() }
        try config()
        let spool = try writeSpool()
        let run = try cli.run(["presence", "import-spool", "--spool", spool, "--dry-run"])
        #expect(run.status == 0)
        #expect(run.stdout.contains("2025-03-04"))
        #expect(run.stdout.contains("09:00"))
        #expect(run.stdout.contains("14:30"))
        #expect(!run.stdout.contains("\u{2013}") && !run.stdout.contains("\u{2014}"))
        #expect(!FileManager.default.fileExists(atPath: cli.database))
        let json = try cli.json(["presence", "import-spool", "--spool", spool, "--dry-run"])
        #expect(json["dry_run"]?.boolValue == true)
        #expect(json["written"]?.intValue == 0)
        #expect(json["days"]?.arrayValue?.count == 2)
        #expect(json["malformed"]?.intValue == 1)
        #expect(json["day_starts"]?.intValue == 1)
        #expect(json["files"]?.intValue == 2)
        #expect(!FileManager.default.fileExists(atPath: cli.database))
    }

    @Test func writesThenSecondRunSkips() throws {
        defer { cli.remove() }
        try config()
        let spool = try writeSpool()
        let first = try cli.json(["presence", "import-spool", "--spool", spool])
        #expect(first["written"]?.intValue == 3)
        #expect(first["skipped"]?.intValue == 0)
        let second = try cli.json(["presence", "import-spool", "--spool", spool])
        #expect(second["written"]?.intValue == 0)
        #expect(second["skipped"]?.intValue == 3)
        let day = try cli.json(["day", "show", "--date", "2025-03-04"])
        #expect(day["day"]?["first_activity"]?.stringValue == "2025-03-04T09:00:00+05:30")
        #expect(day["day"]?["last_activity"]?.stringValue == "2025-03-04T14:30:00+05:30")
    }

    @Test func sinceLimitsTheDays() throws {
        defer { cli.remove() }
        try config()
        let spool = try writeSpool()
        let run = try cli.json(["presence", "import-spool", "--spool", spool, "--since", "2025-03-05"])
        #expect(run["written"]?.intValue == 1)
    }

    @Test func emptySpoolIsNotAnError() throws {
        defer { cli.remove() }
        try config()
        let run = try cli.run(["presence", "import-spool", "--spool", cli.home.appendingPathComponent("none").path])
        #expect(run.status == 0)
        #expect(run.stdout.contains("No presence spool files"))
    }

    @Test func badArguments() throws {
        defer { cli.remove() }
        try config()
        let spool = try writeSpool()
        #expect(try cli.run(["presence", "import-spool", "--spool", spool, "--since", "yesterday"]).status == 2)
        #expect(try cli.run(["presence", "import-spool", "--spool", spool, "--since", "2999-01-01"]).status == 2)
    }
}
