import CadenceCore
import Foundation
import Testing

@testable import CadenceLogic

@Suite struct WindowsAgentStatusTests {
    @Test func aTaskThatIsNotThereIsNotRegistered() {
        #if os(Windows)
        let status = WindowsAgentStatus(label: "CadenceWin-test-no-such-task-\(UUID().uuidString)")
        #expect(status.registration() == .notRegistered)
        #else
        #expect(WindowsAgentStatus().registration() == .notFound)
        #endif
    }

    @Test func aMissingSchtasksIsNotRegisteredNotACrash() {
        #if os(Windows)
        let status = WindowsAgentStatus(label: "x", schtasks: "C:\\no\\such\\schtasks.exe")
        #expect(status.registration() == .notRegistered)
        #endif
    }
}
