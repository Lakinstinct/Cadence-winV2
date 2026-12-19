import CadenceCore
import Foundation

/// Windows twin of `SMAppServiceAgentStatus` (CadenceApp/Housekeeping.swift): the collector agent's registration as Task
/// Scheduler reports it. It runs `schtasks /Query /TN <label>`, which only reads. A task that exists is `enabled`;
/// anything else is `notRegistered`. Windows has no "waiting for approval" state, so `requiresApproval` never comes back.
public struct WindowsAgentStatus: AgentStatusReading {
    public let label: String
    public let schtasks: String

    public init(label: String = AppIdentity.startupEntryName, schtasks: String = WindowsStartupTask.schtasks) {
        self.label = label
        self.schtasks = schtasks
    }

    public func registration() -> AgentRegistration {
        #if os(Windows)
        var env = ["PATH": PlatformInfo.defaultChildPath]
        if let root = ProcessInfo.processInfo.environment["SystemRoot"] { env["SystemRoot"] = root }
        let request = ProcessRequest(
            executable: schtasks, arguments: ["/Query", "/TN", label], environment: env,
            workingDirectory: FileManager.default.homeDirectoryForCurrentUser, timeout: .seconds(10))
        guard let result = try? SystemProcessRunner().run(request), !result.timedOut else { return .notRegistered }
        return result.succeeded ? .enabled : .notRegistered
        #else
        return .notFound
        #endif
    }
}
