import Foundation
import Testing

@testable import CadenceCore

/// The Windows Keychain twin (SecretStore on Credential Manager). Round-trips a probe secret on the real store;
/// this test passing on the Windows CI runner is the proof that Credential Manager works there.
@Suite struct SecretStoreTests {
    #if os(Windows)
    @Test func saveReadDeleteRoundTrip() throws {
        let name = "test/probe-\(UUID().uuidString)"
        defer { SecretStore.deleteIfPresent(name) }
        try SecretStore.save(name, secret: "probe-secret-42")
        #expect(try SecretStore.read(name) == "probe-secret-42")
        try SecretStore.save(name, secret: "probe-secret-43")
        #expect(try SecretStore.read(name) == "probe-secret-43")
        try SecretStore.delete(name)
        #expect(throws: SecretStore.Failure.notFound) { try SecretStore.read(name) }
    }

    @Test func emptyNameIsInvalid() {
        #expect(throws: SecretStore.Failure.invalid) { try SecretStore.save("  ", secret: "x") }
    }

    @Test func overlongSecretIsInvalid() {
        let big = String(repeating: "a", count: 2561)
        #expect(throws: SecretStore.Failure.invalid) { try SecretStore.save("test/too-big", secret: big) }
    }
    #else
    @Test func nonWindowsReportsUnavailable() {
        #expect(throws: SecretStore.Failure.unavailable) { try SecretStore.read("test/probe") }
    }
    #endif
}
