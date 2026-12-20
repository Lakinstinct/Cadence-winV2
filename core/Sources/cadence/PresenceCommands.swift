import ArgumentParser
import CadenceCore
import Foundation

struct PresenceCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "presence", abstract: "Presence spans: backfill from the power log (macOS) or the System event log (Windows).",
        subcommands: [PresenceBackfill.self, PresenceImportSpool.self])
}

struct PresenceBackfill: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "backfill",
        abstract: "Add presence spans from the power log (pmset -g log), labelled power log.",
        discussion: "Wake and display on start a span; sleep and display off end it. Safe to run again: spans already recorded are skipped.")

    @OptionGroup var output: OutputOptions
    @Option(help: "First day to backfill, as YYYY-MM-DD.") var since: String
    @Flag(name: .customLong("dry-run"), help: "Show the days and spans without writing anything.") var dryRun = false
    @Option(help: "Read this saved pmset log instead of running pmset.") var file: String?

    func run() throws {
        try output.run { context in
            let first = try Args.required(since, option: "since")
            let config = try context.loadConfig().config
            guard let zone = TimeZone(identifier: config.profile.timezone) else {
                throw CadenceError.validation("config: profile.timezone '\(config.profile.timezone)' is not a time zone")
            }
            let now = context.clock.now()
            let today = config.dayBoundary.day(of: now, in: zone)
            guard first <= today else { throw CadenceError.validation("--since: \(first) is in the future") }

            let text = try Self.logText(file: file, home: context.roots.home)
            let parsed = PowerLogParser(zone: zone, boundary: config.dayBoundary).parse(text, now: now)
            let spans = parsed.spans.filter { $0.day >= first && $0.day <= today }
            let table = PowerLogDay.summarize(spans, in: zone)

            var written = 0
            var skipped = 0
            if !dryRun, !spans.isEmpty {
                let result = try context.openJournal().backfillPresence(spans: spans, actor: .cli)
                written = result.written
                skipped = result.skipped
            }

            var json: [String: JSONValue] = [
                "since": .string(first.description), "dry_run": .bool(dryRun), "spans": .int(Int64(spans.count)),
                "written": .int(Int64(written)), "skipped": .int(Int64(skipped)),
                "malformed": .int(Int64(parsed.malformed)),
                "days": .array(
                    table.map {
                        [
                            "date": .string($0.day.description), "first": .string($0.first), "last": .string($0.last),
                            "spans": .int(Int64($0.spans)),
                        ]
                    }),
            ]
            json["source"] = .string("powerlog")
            return Rendered(human: Self.human(table, spans: spans.count, written: written, skipped: skipped, parsed: parsed, since: first, dryRun: dryRun), json: .object(json))
        }
    }

    static func human(
        _ table: [PowerLogDay], spans: Int, written: Int, skipped: Int, parsed: PowerLogResult, since: LocalDate,
        dryRun: Bool
    ) -> String {
        var lines: [String] = []
        if table.isEmpty {
            lines.append("No power log spans since \(since). The log may no longer hold them.")
        } else {
            if dryRun {
                lines.append("Found \(spans) span\(spans == 1 ? "" : "s") on \(table.count) day\(table.count == 1 ? "" : "s"). Nothing written.")
            } else {
                var line = "Wrote \(written) span\(written == 1 ? "" : "s") on \(table.count) day\(table.count == 1 ? "" : "s")"
                if skipped > 0 { line += ", \(skipped) already recorded" }
                lines.append(line + ".")
            }
            lines.append("")
            lines.append("Date        First  Last   Spans")
            for row in table {
                lines.append("\(row.day)  \(Format.clock(row.first))  \(Format.clock(row.last))  \(row.spans)")
            }
        }
        if parsed.malformed > 0 {
            lines.append("")
            lines.append("Skipped \(parsed.malformed) line\(parsed.malformed == 1 ? "" : "s") that could not be read.")
        }
        return lines.joined(separator: "\n")
    }

    /// The saved log from `--file`, or the output of `pmset -g log` on a Mac.
    static func logText(file: String?, home: URL) throws(CadenceError) -> String {
        if let file {
            guard let data = FileManager.default.contents(atPath: file) else {
                throw .io("cannot read \(file)")
            }
            return String(decoding: data, as: UTF8.self)
        }
        #if os(macOS)
        let request = ProcessRequest(
            executable: "/usr/bin/pmset", arguments: ["-g", "log"], environment: ["LANG": "en_US.UTF-8"],
            workingDirectory: home, timeout: .seconds(30), stdoutLimit: 64 * 1024 * 1024)
        let result: ProcessResult
        do {
            result = try SystemProcessRunner().run(request)
        } catch let error as CadenceError {
            throw error
        } catch {
            throw .io("cannot run pmset: \(error.localizedDescription)")
        }
        if result.timedOut { throw .io("pmset took longer than 30 seconds") }
        guard result.succeeded else { throw .io("pmset failed: \(String(decoding: result.stderrTail, as: UTF8.self))") }
        if result.stdoutTruncated { throw .io("the power log is larger than 64 MB; use --file with a trimmed copy") }
        return String(decoding: result.stdout, as: UTF8.self)
        #elseif os(Windows)
        return try windowsPowerLog(home: home)
        #else
        throw .io("presence backfill needs macOS, or Windows for the System event log; use --file with a log from either")
        #endif
    }

    #if os(Windows)
    /// Windows has no `pmset`. The System event log records the same facts at coarser grain: boot and shutdown
    /// (Kernel-General 12 and 13), sleep (Kernel-Power 42) and wake (Power-Troubleshooter 1). They are written in the
    /// pmset line shape so the one parser reads both. There are no display on or off events here, and the lock and
    /// unlock events live in the Security log, which needs administrator rights, so spans run from wake or boot to
    /// sleep or shutdown, not to the display going dark.
    static let windowsScript = #"""
        $ErrorActionPreference = 'Stop'
        $since = (Get-Date).AddDays(-90)
        # One query, not four: each Get-WinEvent call walks the log again, which was the slow part on a busy machine.
        $rows = Get-WinEvent -FilterHashtable @{ LogName = 'System'; StartTime = $since;
            ProviderName = @('Microsoft-Windows-Power-Troubleshooter', 'Microsoft-Windows-Kernel-Power', 'Microsoft-Windows-Kernel-General');
            Id = @(1, 42, 12, 13) } -ErrorAction SilentlyContinue |
            ForEach-Object {
                $t = $null
                if ($_.ProviderName -eq 'Microsoft-Windows-Power-Troubleshooter' -and $_.Id -eq 1) { $t = 'Wake' }
                elseif ($_.ProviderName -eq 'Microsoft-Windows-Kernel-Power' -and $_.Id -eq 42) { $t = 'Sleep' }
                elseif ($_.ProviderName -eq 'Microsoft-Windows-Kernel-General' -and $_.Id -eq 12) { $t = 'Wake' }
                elseif ($_.ProviderName -eq 'Microsoft-Windows-Kernel-General' -and $_.Id -eq 13) { $t = 'Sleep' }
                if ($t) { [pscustomobject]@{ At = $_.TimeCreated; Type = $t; Id = $_.Id } }
            }
        foreach ($r in ($rows | Sort-Object At)) {
            $stamp = $r.At.ToString('yyyy-MM-dd HH:mm:ss ', [Globalization.CultureInfo]::InvariantCulture) + $r.At.ToString('zzz', [Globalization.CultureInfo]::InvariantCulture).Replace(':', '')
            if ($r.Id -eq 12) { $stamp + ' Sleep' + [char]9 + 'previous session ended at boot' }
            $stamp + ' ' + $r.Type + [char]9 + 'event ' + $r.Id
        }
        """#

    static func windowsPowerLog(home: URL) throws(CadenceError) -> String {
        let request = ProcessRequest(
            executable: "C:\\Windows\\System32\\WindowsPowerShell\\v1.0\\powershell.exe",
            arguments: ["-NoProfile", "-NonInteractive", "-Command", windowsScript],
            environment: ["SystemRoot": "C:\\Windows"], workingDirectory: home, timeout: .seconds(150), stdoutLimit: 16 * 1024 * 1024)
        let result: ProcessResult
        do {
            result = try SystemProcessRunner().run(request)
        } catch let error as CadenceError {
            throw error
        } catch {
            throw .io("cannot run PowerShell: \(error.localizedDescription)")
        }
        if result.timedOut { throw .io("reading the System event log took longer than 150 seconds") }
        guard result.succeeded else { throw .io("reading the System event log failed: \(String(decoding: result.stderrTail, as: UTF8.self))") }
        return String(decoding: result.stdout, as: UTF8.self)
    }
    #endif
}

struct PresenceImportSpool: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "import-spool",
        abstract: "Import presence spans from the presence-win spool (presence-YYYY-MM-DD.ndjson files).",
        discussion: "Each line is a span presence-win already cut at the day boundary. Safe to run again: spans already recorded are skipped.")

    @OptionGroup var output: OutputOptions
    @Option(help: "The spool directory. Defaults to the spool folder in the Cadence home.") var spool: String?
    @Option(help: "First day to import, as YYYY-MM-DD.") var since: String?
    @Flag(name: .customLong("dry-run"), help: "Show the days and spans without writing anything.") var dryRun = false

    func run() throws {
        try output.run { context in
            let first = try Args.date(since, option: "since")
            let config = try context.loadConfig().config
            guard let zone = TimeZone(identifier: config.profile.timezone) else {
                throw CadenceError.validation("config: profile.timezone '\(config.profile.timezone)' is not a time zone")
            }
            let now = context.clock.now()
            let today = config.dayBoundary.day(of: now, in: zone)
            if let first, first > today { throw CadenceError.validation("--since: \(first) is in the future") }

            let dir = spool.map { URL(fileURLWithPath: $0) } ?? context.roots.spool
            let names = ((try? FileManager.default.contentsOfDirectory(atPath: dir.path)) ?? [])
                .filter { $0.hasPrefix("presence-") && $0.hasSuffix(".ndjson") }.sorted()
            guard !names.isEmpty else {
                return Rendered(
                    human: "No presence spool files in \(dir.path).",
                    json: .object([
                        "spool": .string(dir.path), "dry_run": .bool(dryRun), "spans": .int(0),
                        "written": .int(0), "skipped": .int(0),
                    ]))
            }

            var parsed = PresenceSpoolResult(spans: [], dayStarts: 0, malformed: 0)
            for name in names {
                guard let data = FileManager.default.contents(atPath: dir.appendingPathComponent(name).path) else { continue }
                let part = PresenceSpoolParser.parse(String(decoding: data, as: UTF8.self))
                parsed.spans += part.spans
                parsed.dayStarts += part.dayStarts
                parsed.malformed += part.malformed
            }
            let spans = parsed.spans.filter { (first == nil || $0.day >= first!) && $0.day <= today && $0.end <= now }
            let table = PowerLogDay.summarize(spans, in: zone)

            var written = 0
            var skipped = 0
            if !dryRun, !spans.isEmpty {
                let result = try context.openJournal().backfillPresence(spans: spans, actor: .cli)
                written = result.written
                skipped = result.skipped
            }

            let json: [String: JSONValue] = [
                "spool": .string(dir.path), "since": first.map { .string($0.description) } ?? .null,
                "dry_run": .bool(dryRun), "spans": .int(Int64(spans.count)),
                "written": .int(Int64(written)), "skipped": .int(Int64(skipped)),
                "malformed": .int(Int64(parsed.malformed)), "day_starts": .int(Int64(parsed.dayStarts)),
                "files": .int(Int64(names.count)),
                "days": .array(
                    table.map {
                        [
                            "date": .string($0.day.description), "first": .string($0.first), "last": .string($0.last),
                            "spans": .int(Int64($0.spans)),
                        ]
                    }),
                "source": .string("spool"),
            ]
            return Rendered(
                human: Self.human(
                    table, spans: spans.count, written: written, skipped: skipped, malformed: parsed.malformed,
                    since: first, dryRun: dryRun),
                json: .object(json))
        }
    }

    static func human(
        _ table: [PowerLogDay], spans: Int, written: Int, skipped: Int, malformed: Int, since: LocalDate?,
        dryRun: Bool
    ) -> String {
        var lines: [String] = []
        if table.isEmpty {
            var line = "No spool spans to import"
            if let since { line += " since \(since)" }
            lines.append(line + ".")
        } else {
            if dryRun {
                lines.append("Found \(spans) span\(spans == 1 ? "" : "s") on \(table.count) day\(table.count == 1 ? "" : "s"). Nothing written.")
            } else {
                var line = "Wrote \(written) span\(written == 1 ? "" : "s") on \(table.count) day\(table.count == 1 ? "" : "s")"
                if skipped > 0 { line += ", \(skipped) already recorded" }
                lines.append(line + ".")
            }
            lines.append("")
            lines.append("Date        First  Last   Spans")
            for row in table {
                lines.append("\(row.day)  \(Format.clock(row.first))  \(Format.clock(row.last))  \(row.spans)")
            }
        }
        if malformed > 0 {
            lines.append("")
            lines.append("Skipped \(malformed) line\(malformed == 1 ? "" : "s") that could not be read.")
        }
        return lines.joined(separator: "\n")
    }
}
