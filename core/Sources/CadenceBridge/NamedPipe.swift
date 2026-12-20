#if os(Windows)
    import CadenceCore
    import Foundation
    import WinSDK

    /// The bridge's transport on Windows: a named pipe the shell connects to.
    ///
    /// The shell's own client is `Cadence.CoreBridge/PipeTransport.cs`, which opens `NamedPipeClientStream(".", name, InOut)`:
    /// a byte-mode duplex pipe with one instance per client. This is the server side of exactly that. One client at a time is
    /// served — the shell holds one connection for the app's lifetime — and when it disconnects the server waits for the next
    /// one, so a restarted shell reconnects to a core that never went away.
    ///
    /// Security: the pipe is created with a descriptor that allows only the user who started the core, so no other account on
    /// the machine can connect to it. `ownerOnlyAttributes` builds that descriptor; `docs/native-windows/NOTICE-DEVIATIONS.md`
    /// records it, and the run that proves it is the one whose "The bridge answers a call on Windows" step passed.
    public final class NamedPipeServer: @unchecked Sendable {
        /// The largest line the bridge accepts. A proof does not travel over the pipe — its bytes are written to a file and
        /// the path is what the shell sends — so a megabyte is generous and still bounded.
        public static let maxLine = 1 << 20

        private let name: String
        private let answer: @Sendable (String) -> String?

        /// - Parameter answer: one request line in, one answer line out, or nil when the line needs no answer.
        public init(name: String, answer: @escaping @Sendable (String) -> String?) {
            self.name = name
            self.answer = answer
        }

        /// `\\.\pipe\<name>`, which is what the Win32 call and the shell both use.
        public var path: String { "\\\\.\\pipe\\" + name }

        /// Serves until the process is stopped. Each client is one connection; a disconnect is not an error.
        public func run() throws {
            while true {
                // Owner-only, and freed as soon as the pipe exists: the kernel copies the descriptor when the pipe is made.
                var attributes = try Self.ownerOnlyAttributes()
                defer { _ = LocalFree(attributes.lpSecurityDescriptor) }

                // The Win32 calls are imported with the nullability C gives them, so a handle comes back as `HANDLE?`:
                // unwrapped once here, the way PlatformFS opens a file, and every call below takes the plain handle.
                let created = CreateNamedPipeW(
                    wide(path), DWORD(PIPE_ACCESS_DUPLEX),
                    DWORD(PIPE_TYPE_BYTE | PIPE_READMODE_BYTE | PIPE_WAIT | PIPE_REJECT_REMOTE_CLIENTS),
                    DWORD(PIPE_UNLIMITED_INSTANCES), DWORD(64 * 1024), DWORD(64 * 1024), 0, &attributes)
                guard let pipe = created, pipe != INVALID_HANDLE_VALUE else {
                    throw CadenceError.io("cannot create the bridge pipe \(path): error \(GetLastError())")
                }
                defer { CloseHandle(pipe) }

                // A client that connected between create and connect is reported as ERROR_PIPE_CONNECTED, which is success.
                if ConnectNamedPipe(pipe, nil) == false, GetLastError() != DWORD(ERROR_PIPE_CONNECTED) {
                    throw CadenceError.io("cannot accept on the bridge pipe \(path): error \(GetLastError())")
                }
                serve(pipe)
                _ = DisconnectNamedPipe(pipe)
            }
        }

        /// Reads lines until the client goes away, answering each one on the same handle.
        private func serve(_ pipe: HANDLE) {
            var pending = [UInt8]()
            var buffer = [UInt8](repeating: 0, count: 16 * 1024)
            while true {
                var read: DWORD = 0
                let ok = buffer.withUnsafeMutableBytes { bytes in
                    ReadFile(pipe, bytes.baseAddress, DWORD(bytes.count), &read, nil)
                }
                if !ok || read == 0 { return }
                pending.append(contentsOf: buffer[0..<Int(read)])
                while let newline = pending.firstIndex(of: 0x0A) {
                    let line = String(decoding: pending[0..<newline], as: UTF8.self)
                        .trimmingCharacters(in: .whitespacesAndNewlines)
                    pending.removeFirst(newline + 1)
                    guard !line.isEmpty, let reply = answer(line) else { continue }
                    if !write(pipe, reply + "\n") { return }
                }
                if pending.count > Self.maxLine { return }
            }
        }

        private func write(_ pipe: HANDLE, _ text: String) -> Bool {
            var bytes = Array(text.utf8)
            var written = 0
            while written < bytes.count {
                var count: DWORD = 0
                let ok = bytes.withUnsafeMutableBytes { raw in
                    WriteFile(pipe, raw.baseAddress.map { $0 + written }, DWORD(raw.count - written), &count, nil)
                }
                if !ok || count == 0 { return false }
                written += Int(count)
            }
            return true
        }

        /// A DACL with no inherited entries that allows everything to OWNER RIGHTS, which the kernel resolves to whoever owns
        /// the object: the user who started the core, and nobody else. Written as SDDL because the alternative — reading the
        /// process token's user SID and assembling the ACL by hand — is the same rule with a page of memory arithmetic
        /// around it, and this one is a string anyone can read.
        private static let ownerOnlySDDL = "D:P(A;;GA;;;OW)"

        /// `SDDL_REVISION_1`. The SDK defines it as a macro, which Swift does not import.
        private static let sddlRevision: DWORD = 1

        /// A `SECURITY_ATTRIBUTES` carrying that descriptor. The caller frees `lpSecurityDescriptor` with `LocalFree` once the
        /// pipe exists.
        private static func ownerOnlyAttributes() throws -> SECURITY_ATTRIBUTES {
            var descriptor: PSECURITY_DESCRIPTOR? = nil
            let converted = ownerOnlySDDL.withCString(encodedAs: UTF16.self) { sddl in
                ConvertStringSecurityDescriptorToSecurityDescriptorW(sddl, sddlRevision, &descriptor, nil)
            }
            guard converted, descriptor != nil else {
                throw CadenceError.io("cannot build the bridge pipe's security descriptor: error \(GetLastError())")
            }
            // bInheritHandle stays at the zero the struct starts with: a pipe handle is not something a child process should
            // inherit.
            var attributes = SECURITY_ATTRIBUTES()
            attributes.nLength = DWORD(MemoryLayout<SECURITY_ATTRIBUTES>.size)
            attributes.lpSecurityDescriptor = descriptor
            return attributes
        }

        /// A Swift string as the null-terminated UTF-16 the Win32 wide API wants.
        private func wide(_ text: String) -> [WCHAR] {
            Array(text.utf16) + [0]
        }
    }
#endif
