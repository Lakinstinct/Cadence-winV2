import CadenceCore
import Foundation

// The two pieces of the Mac Logging/AppLog.swift that name the store's failures. The log types themselves live in
// CadenceCore (Support/AppLog.swift) so the CLI and the Windows app share them.

extension LogCode {
    public init(_ kind: StoreFailure.Kind) {
        switch kind {
        case .missing: self = .missing
        case .busy: self = .busy
        case .newerSchema: self = .newerSchema
        case .denied: self = .denied
        case .diskFull: self = .diskFull
        case .corrupt: self = .corrupt
        case .invalid: self = .invalid
        case .other: self = .other
        }
    }
}

extension AppLogSink {
    /// Logs a result's outcome with the time since `watch`. A failure is logged by its kind alone.
    func log<Value>(_ category: LogCategory, _ operation: LogOperation, _ result: Result<Value, StoreFailure>, since watch: Stopwatch) {
        let outcome: LogRecord.Outcome
        switch result {
        case .success: outcome = .ok
        case .failure(let failure): outcome = .failed(LogCode(failure.kind))
        }
        log(LogRecord(category, operation, outcome, millis: watch.millis))
    }
}
