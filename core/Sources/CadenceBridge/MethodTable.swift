import CadenceCore
import CadenceLogic
import Foundation

/// Answers the contract's calls by calling the Mac's own code. Every case names the type it delegates to; nothing here
/// computes a result of its own, and a method that is not in the table yet answers `-32601` rather than pretending.
///
/// The store is opened per call, the way the Mac's MCP server does it: a busy or newer store becomes a readable failure
/// on the call instead of a process that cannot serve the next one.
public struct CoreMethods: BridgeMethods {
    private let open: @Sendable () throws -> Journal

    public init(open: @escaping @Sendable () throws -> Journal) {
        self.open = open
    }

    public func answer(method: String, params: JSONValue, id: String) async -> RPCAnswer {
        do {
            switch method {
            // MARK: day

            case "day.get", "day.state":
                let journal = try open()
                let day = try date(params, "date") ?? journal.today()
                return .result(try dayStateJSON(journal, day))

            case "day.story":
                let journal = try open()
                let day = try date(params, "date") ?? journal.today()
                return .result(Contract.dayStory(try state(journal, day), now: Date()))

            case "day.declare":
                let journal = try open()
                let day = try date(params, "date") ?? journal.today()
                guard let text = params["kind"]?.stringValue, let kind = DayKind(rawValue: text) else {
                    throw CadenceError.validation("day.declare needs a kind")
                }
                try journal.declare(day, kind: kind, label: params["label"]?.stringValue, actor: .app)
                return .result(try dayStateJSON(journal, day))

            case "day.oncall.set":
                let journal = try open()
                let day = try date(params, "date") ?? journal.today()
                try journal.note(day, onCall: params["range"]?.objectValue != nil, actor: .app)
                return .result(try dayStateJSON(journal, day))

            case "day.note.set":
                let journal = try open()
                let day = try date(params, "date") ?? journal.today()
                try journal.note(
                    day, focus: params["focus"]?.stringValue, note: params["note"]?.stringValue,
                    onCall: params["on_call"]?.boolValue, actor: .app)
                return .result(try dayStateJSON(journal, day))

            case "day.seal":
                let journal = try open()
                let day = try date(params, "date") ?? journal.today()
                let copy = params["copy_standup"]?.boolValue ?? false
                _ = try journal.seal(day, actor: .app)
                let standup = try journal.standup(day, actor: .app)
                let state = try state(journal, day)
                return .result(
                    Contract.sealResult(
                        state, standup: standup, copyStandup: copy, now: Date(),
                        weekSealed: try weekSealed(journal, day), lastSealed: try lastSealed(journal, day)))

            case "day.reopen":
                let journal = try open()
                let day = try date(params, "date") ?? journal.today()
                _ = try journal.reopen(day: day, actor: .app)
                return .result(try dayStateJSON(journal, day))

            case "day.history":
                let journal = try open()
                let day = try date(params, "date") ?? journal.today()
                let zone = TimeZone(identifier: try journal.dayView(day).day.tz) ?? .current
                return .result(Contract.dayHistory(try journal.dayHistory(day), zone: zone))

            case "day.streak":
                let journal = try open()
                let day = try date(params, "date") ?? journal.today()
                return .result(Contract.streak(try journal.streak(asOf: day), lastSealed: try lastSealed(journal, day)))

            // MARK: entry

            case "entry.log":
                let journal = try open()
                let entry = try journal.log(try logRequest(params), actor: .app, origin: .selfReported)
                return .result(Contract.entry(entry))

            // MARK: proof

            case "proof.export":
                let journal = try open()
                guard let from = try date(params, "from"), let to = try date(params, "to") else {
                    throw CadenceError.validation("proof.export needs from and to")
                }
                let profile = journal.config.profile
                let request = ProofRequest(
                    from: from, to: to, zone: profile.timezone, name: profile.name, role: profile.role,
                    rules: DayRules(config: journal.config), generatedAt: Date())
                let proof = try ProofExporter.export(journal.store, request)
                return .result([
                    "from": .string(from.description), "to": .string(to.description),
                    "events": .int(Int64(proof.events)), "items": .int(Int64(proof.items)),
                    "private_events": .int(Int64(proof.privateEvents)), "witnesses": .int(Int64(proof.witnesses)),
                    "export_digest": .string(proof.exportDigest),
                    "bytes_base64": .string(Data(proof.bytes).base64EncodedString()),
                ])

            case "proof.verify":
                guard let text = params["bytes_base64"]?.stringValue, let bytes = Data(base64Encoded: text) else {
                    throw CadenceError.validation("proof.verify needs bytes_base64")
                }
                let report = ProofVerifier.verify(bytes: [UInt8](bytes))
                return .result([
                    "passed": .bool(report.passed),
                    "fails": .array(report.fails.map { .string($0) }),
                    "warns": .array(report.warns.map { .string($0) }),
                    "lines": .array(report.lines.map { .string($0) }),
                ])

            default:
                return .unknownMethod
            }
        } catch let failure as CadenceError {
            return .failure(RPCFailure(kind: Self.kind(of: failure), message: failure.message, detail: method))
        } catch {
            return .failure(.other("The core failed to answer \(method).", "\(error)"))
        }
    }

    /// The contract's eight kinds, from the Mac's own error cases (`Sources/CadenceCore/Support/CadenceError.swift`).
    static func kind(of failure: CadenceError) -> String {
        switch failure {
        case .usage, .validation: "invalid"
        case .storeBusy: "busy"
        case .notFound: "missing"
        case .schemaTooNew: "newer_schema"
        case .integrity: "corrupt"
        case .io: "other"
        }
    }

    // MARK: parameters

    private func date(_ params: JSONValue, _ key: String) throws -> LocalDate? {
        guard let text = params[key]?.stringValue, !text.isEmpty else { return nil }
        guard let day = LocalDate(text) else { throw CadenceError.validation("\(key): \(text) is not a date") }
        return day
    }

    private func logRequest(_ params: JSONValue) throws -> LogRequest {
        guard let text = params["text"]?.stringValue, !text.isEmpty else {
            throw CadenceError.validation("entry.log needs text")
        }
        let kind = params["kind"]?.stringValue.flatMap { EntryKind(rawValue: $0) }
        if params["kind"]?.stringValue != nil, kind == nil {
            throw CadenceError.validation("entry.log: \(params["kind"]!.stringValue!) is not an entry kind")
        }
        return LogRequest(
            text: text, kind: kind, date: try date(params, "date"), occurredAt: params["occurred_at"]?.stringValue,
            ticket: params["ticket"]?.stringValue, quantity: params["quantity"]?.intValue,
            durationMin: params["duration_min"]?.intValue, note: params["note"]?.stringValue)
    }

    // MARK: results

    /// The day as the shell's `DayStateDto` wants it: the app's own read (`DayState(context:)`) and its own assembly
    /// (`TodayInput`), then the contract's field names.
    private func dayStateJSON(_ journal: Journal, _ day: LocalDate) throws -> JSONValue {
        Contract.dayState(
            try state(journal, day), now: Date(), weekSealed: try weekSealed(journal, day),
            lastSealed: try lastSealed(journal, day))
    }

    private func state(_ journal: Journal, _ day: LocalDate) throws -> DayState {
        DayState(context: try journal.dayContext(on: day, at: nil))
    }

    /// This week's sealed days, Monday first, from the Mac's own day reads. The contract shows the dates; the core keeps
    /// the counts, so the dates are read rather than counted twice.
    private func weekSealed(_ journal: Journal, _ day: LocalDate) throws -> [LocalDate] {
        var dates: [LocalDate] = []
        var date = Contract.mondayOf(day)
        while date <= day {
            if try journal.dayView(date).day.sealedAt != nil { dates.append(date) }
            date = date.adding(days: 1)
        }
        return dates
    }

    /// The most recent sealed day at or before this one. The core records seals as events, not as a last-sealed fact, so
    /// this walks the ledger's own day reads back until it finds one, and gives up rather than scanning for ever.
    private func lastSealed(_ journal: Journal, _ day: LocalDate) throws -> LocalDate? {
        for offset in 0..<60 {
            let date = day.adding(days: -offset)
            if try journal.dayView(date).day.sealedAt != nil { return date }
        }
        return nil
    }

    private func dayViewJSON(_ view: DayView) -> JSONValue {
        [
            "day": view.day.json,
            "tasks": .array(view.tasks.map(\.json)),
            "entries": .array(view.entries.map(\.json)),
            "presence": .array(
                view.presence.map { range in
                    .object([
                        "start": .string(range.start), "end": .string(range.end),
                        "source": .string(range.source.rawValue),
                    ])
                }),
        ]
    }
}
