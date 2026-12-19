import Foundation
#if os(Windows)
import CCred
#endif

/// One named secret kept by the OS for this user: the Windows twin of the Mac Keychain, on Windows Credential
/// Manager as a generic credential. Names are fixed identifiers such as `collectors/usage-token`, never anything
/// the owner typed into a log line. Errors are fixed words: never the secret, never the OS error text.
public enum SecretStore {
    public enum Failure: String, Error, Sendable {
        /// The name or value is not usable (empty name, value over the 2560-byte credential limit).
        case invalid
        /// The secret is not stored.
        case notFound
        /// The OS refused access to the credential store.
        case denied
        /// Credential Manager is not reachable in this session, or another error occurred.
        case unavailable
    }

    /// Every Cadence credential target carries this prefix, so a store listing shows what is Cadence's.
    static let prefix = "cadence/"

    static func target(_ name: String) throws(Failure) -> String {
        let trimmed = name.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !trimmed.isEmpty, !trimmed.contains("\0") else { throw .invalid }
        return prefix + trimmed
    }

    /// Saves the secret, replacing what was there.
    public static func save(_ name: String, secret: String) throws(Failure) {
        let target = try self.target(name)
        guard secret.utf8.count <= 2560 else { throw .invalid }
        #if os(Windows)
        let code = ccred_write(target, secret)
        guard code == 0 else { throw Self.failure(code) }
        #else
        throw .unavailable
        #endif
    }

    /// Reads the secret back.
    public static func read(_ name: String) throws(Failure) -> String {
        let target = try self.target(name)
        #if os(Windows)
        var out: UnsafeMutablePointer<CChar>?
        let code = ccred_read(target, &out)
        guard code == 0, let out else { throw Self.failure(code) }
        defer { ccred_free(out) }
        return String(cString: out)
        #else
        throw .unavailable
        #endif
    }

    /// Removes the secret. Removing one that was never stored is notFound.
    public static func delete(_ name: String) throws(Failure) {
        let target = try self.target(name)
        #if os(Windows)
        let code = ccred_delete(target)
        guard code == 0 else { throw Self.failure(code) }
        #else
        throw .unavailable
        #endif
    }

    /// Deletes when present, ignoring a miss. For tests and teardown.
    public static func deleteIfPresent(_ name: String) {
        try? delete(name)
    }

    static func failure(_ code: Int32) -> Failure {
        switch code {
        case 0: return .unavailable // unreachable: callers check success first
        case 1168: return .notFound // ERROR_NOT_FOUND
        case 5: return .denied // ERROR_ACCESS_DENIED
        case 1312: return .unavailable // ERROR_NO_SUCH_LOGON_SESSION: no loaded profile, as in some CI sessions
        case 87: return .invalid // ERROR_INVALID_PARAMETER
        default: return .unavailable
        }
    }
}
