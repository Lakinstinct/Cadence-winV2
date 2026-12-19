import Foundation

/// The Windows counterpart of the macOS launch agent (App/Agent.plist.in): two Task Scheduler tasks.
///
/// - `<label>`: runs `cadence collect run --due` at sign-in and then every `intervalMinutes` (macOS: RunAtLoad and
///   StartInterval 900).
/// - `<label>.watch`: starts `cadence collect watch` at sign-in, which runs `collect run --due` when a job file
///   appears in jobs/ (macOS: WatchPaths). Task Scheduler has no folder trigger, so a small watcher does that part.
///
/// It only ever runs `schtasks.exe`, never touches the network, and changes nothing unless `create` or `remove` runs.
public struct WindowsStartupTask {
    public static let schtasks = "C:\\Windows\\System32\\schtasks.exe"
    public static let defaultIntervalMinutes = 15

    public let label: String
    public let executable: String
    public let intervalMinutes: Int
    let runner: any ProcessRunner
    let environment: [String: String]
    let workingDirectory: URL
    let scratchFolder: URL

    public init(
        label: String, executable: String, environment: [String: String], workingDirectory: URL,
        runner: any ProcessRunner, intervalMinutes: Int = WindowsStartupTask.defaultIntervalMinutes,
        scratchFolder: URL? = nil
    ) {
        self.label = label
        self.executable = executable
        self.environment = environment
        self.workingDirectory = workingDirectory
        self.runner = runner
        self.intervalMinutes = intervalMinutes
        self.scratchFolder = scratchFolder ?? FileManager.default.temporaryDirectory
    }

    public var watchLabel: String { label + ".watch" }
    public var runArguments: String { "collect run --due" }
    public var watchArguments: String { "collect watch" }
    /// What the interval task runs, for people to read.
    public var command: String { "\"\(executable)\" \(runArguments)" }

    static func escape(_ text: String) -> String {
        text.replacingOccurrences(of: "&", with: "&amp;").replacingOccurrences(of: "<", with: "&lt;")
            .replacingOccurrences(of: ">", with: "&gt;").replacingOccurrences(of: "\"", with: "&quot;")
    }

    private func xml(description: String, triggers: String, arguments: String, settingsExtra: String) -> String {
        """
        <?xml version="1.0" encoding="UTF-16"?>
        <Task version="1.4" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <RegistrationInfo><Description>\(Self.escape(description))</Description></RegistrationInfo>
          <Triggers>
        \(triggers)
          </Triggers>
          <Principals><Principal id="Author"><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>
          <Settings>
            <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
            <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
            <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
            <StartWhenAvailable>true</StartWhenAvailable>
            <Enabled>true</Enabled>
        \(settingsExtra)
          </Settings>
          <Actions Context="Author"><Exec><Command>\(Self.escape(executable))</Command><Arguments>\(arguments)</Arguments></Exec></Actions>
        </Task>
        """
    }

    /// Sign-in, then every `intervalMinutes`: `collect run --due`.
    public var intervalTaskXML: String {
        xml(
            description: "Cadence: run collectors at sign-in and every \(intervalMinutes) minutes",
            triggers: """
                    <LogonTrigger><Enabled>true</Enabled></LogonTrigger>
                    <TimeTrigger><StartBoundary>2026-01-01T00:00:00</StartBoundary><Enabled>true</Enabled><Repetition><Interval>PT\(intervalMinutes)M</Interval></Repetition></TimeTrigger>
                """,
            arguments: runArguments, settingsExtra: "    <ExecutionTimeLimit>PT10M</ExecutionTimeLimit>")
    }

    /// Sign-in: start the folder watcher and keep it running.
    public var watchTaskXML: String {
        xml(
            description: "Cadence: run collectors when a job file appears",
            triggers: "    <LogonTrigger><Enabled>true</Enabled></LogonTrigger>",
            arguments: watchArguments,
            settingsExtra: "    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\n    <RestartOnFailure><Interval>PT1M</Interval><Count>999</Count></RestartOnFailure>")
    }

    public func createArguments(task: String, xmlPath: String) -> [String] { ["/Create", "/TN", task, "/XML", xmlPath, "/F"] }
    public func removeArguments(task: String) -> [String] { ["/Delete", "/TN", task, "/F"] }

    /// What `create` would do, in words. Changes nothing.
    public var plan: String {
        "would register two Task Scheduler tasks (schtasks /Create /XML):\n"
            + "  \(label): at sign-in and every \(intervalMinutes) minutes runs \(command)\n"
            + "  \(watchLabel): at sign-in starts \"\(executable)\" \(watchArguments), which runs collect run --due when a job file appears in jobs/"
    }

    public func create() throws(CadenceError) -> String {
        try FileManager.default.createDirectoryOrThrow(scratchFolder)
        for (name, text) in [(label, intervalTaskXML), (watchLabel, watchTaskXML)] {
            let file = scratchFolder.appendingPathComponent("cadence-task-\(UUID().uuidString).xml")
            // schtasks wants UTF-16 with a byte order mark.
            guard (try? text.write(to: file, atomically: false, encoding: .utf16)) != nil else { throw .io("could not write the task file") }
            defer { try? FileManager.default.removeItem(at: file) }
            _ = try run(createArguments(task: name, xmlPath: file.path))
        }
        return "registered Task Scheduler tasks \(label) (sign-in and every \(intervalMinutes) minutes) and \(watchLabel) (job folder watcher)"
    }

    public func remove() throws(CadenceError) -> String {
        _ = try run(removeArguments(task: label))
        // The watcher task may be missing on an older install; that is not an error.
        _ = try? run(removeArguments(task: watchLabel))
        return "removed Task Scheduler tasks \(label) and \(watchLabel)"
    }

    private func run(_ arguments: [String]) throws(CadenceError) -> String {
        var env = ["PATH": PlatformInfo.defaultChildPath]
        if let root = PlatformInfo.environmentValue("SystemRoot", in: environment) { env["SystemRoot"] = root }
        let request = ProcessRequest(
            executable: Self.schtasks, arguments: arguments, environment: env, workingDirectory: workingDirectory,
            timeout: .seconds(20))
        let result: ProcessResult
        do {
            result = try runner.run(request)
        } catch {
            throw .io("could not run schtasks.exe")
        }
        if result.timedOut { throw .io("schtasks.exe did not answer in time") }
        guard result.succeeded else {
            let said = String(decoding: result.stderrTail.suffix(300), as: UTF8.self)
                .trimmingCharacters(in: .whitespacesAndNewlines)
            throw .io("schtasks.exe refused: \(said.isEmpty ? "no message" : said)")
        }
        return String(decoding: result.stdout, as: UTF8.self)
    }
}

extension FileManager {
    fileprivate func createDirectoryOrThrow(_ url: URL) throws(CadenceError) {
        do { try createDirectory(at: url, withIntermediateDirectories: true) } catch { throw .io("could not create \(url.path)") }
    }
}
