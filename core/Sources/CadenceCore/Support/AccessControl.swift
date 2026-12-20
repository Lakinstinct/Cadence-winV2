import Foundation

/// Turns a Windows DACL, written as SDDL text, into the POSIX-style mode bits the file safety checks already use.
///
/// Pure text parsing: no Win32, no process, so it builds and is tested on Linux and macOS with sample strings. The
/// Windows side that produces the text is `WindowsACL.posixMode(of:)`. SDDL names accounts by SID or a two-letter
/// alias, so unlike the `icacls` display text it does not depend on the language of Windows.
///
/// Mapping, chosen so the existing mode checks keep their meaning:
/// - owner bits are always 6 (the owner is not judged here);
/// - "group" bits come from broad groups: Users, Authenticated Users, Interactive, Guests and the AppContainer
///   groups (ALL APPLICATION PACKAGES, ALL RESTRICTED APPLICATION PACKAGES);
/// - "other" bits come from Everyone (S-1-1-0);
/// - SYSTEM, Administrators, Creator Owner, Owner Rights and any individual account are not exposure.
/// Deny entries are not credited as protection (a deny never lowers the result), so the answer can only be too
/// cautious, never too relaxed. Entries that apply only to children (inherit-only) are skipped.
enum AccessControl {
    struct Entry: Equatable {
        enum Audience: Equatable { case group, other, neutral }
        var audience: Audience
        var read: Bool
        var write: Bool
    }

    // Access mask bits (winnt.h).
    static let fileReadData = 0x1
    static let fileWriteData = 0x2
    static let fileAppendData = 0x4
    static let delete = 0x10000
    static let writeDAC = 0x40000
    static let writeOwner = 0x80000
    static let genericAll = 0x1000_0000
    static let genericWrite = 0x4000_0000
    static let genericRead = 0x8000_0000

    static let readMask = fileReadData | genericRead | genericAll
    static let writeMask = fileWriteData | fileAppendData | delete | writeDAC | writeOwner | genericWrite | genericAll

    /// SDDL right names (two letters each) and the mask they stand for. Unknown names are ignored.
    static let rightNames: [String: Int] = [
        "FA": 0x1f01ff, "FR": 0x120089, "FW": 0x120116, "FX": 0x1200a0,
        "GA": genericAll, "GR": genericRead, "GW": genericWrite, "GX": 0x2000_0000,
        "SD": delete, "RC": 0x20000, "WD": writeDAC, "WO": writeOwner,
    ]

    /// SDDL account aliases and SIDs that count as broad, by the audience they stand for.
    static let audiences: [String: Entry.Audience] = [
        "WD": .other, "S-1-1-0": .other,
        "BU": .group, "S-1-5-32-545": .group,
        "AU": .group, "S-1-5-11": .group,
        "IU": .group, "S-1-5-4": .group,
        "BG": .group, "S-1-5-32-546": .group,
        "AC": .group, "S-1-15-2-1": .group,
        "S-1-15-2-2": .group,
    ]

    /// The mask a rights field stands for: `0x...` or `123` numbers, or a run of two-letter names such as `FRFX`.
    static func mask(_ rights: String) -> Int {
        let text = rights.trimmingCharacters(in: .whitespaces)
        if text.lowercased().hasPrefix("0x") { return Int(text.dropFirst(2), radix: 16) ?? 0 }
        if let number = Int(text) { return number }
        var total = 0
        var index = text.startIndex
        while index < text.endIndex {
            let end = text.index(index, offsetBy: 2, limitedBy: text.endIndex) ?? text.endIndex
            total |= rightNames[String(text[index..<end]).uppercased()] ?? 0
            index = end
        }
        return total
    }

    /// The DACL entries in `sddl`. Accepts a bare SDDL string, or text that holds one on a line that starts with
    /// `D:` (as `icacls /save` writes: the path on one line, the SDDL on the next). Nil when there is no DACL.
    static func entries(sddl text: String) -> [Entry]? {
        var dacl: Substring?
        for rawLine in text.split(whereSeparator: { $0 == "\n" || $0 == "\r" || $0 == "\r\n" }) {  // "\r\n" is one Character in Swift
            let line = rawLine.trimmingCharacters(in: .whitespaces)
            // An SDDL string starts with O:, G: or D:. A path line on drive D: starts the same way (`D:\data`), so a
            // backslash or slash right after the colon means a path, not SDDL.
            let isSDDL = ["D:", "O:", "G:"].contains { prefix in
                guard line.hasPrefix(prefix) else { return false }
                let next = line.dropFirst(2).first
                return next != "\\" && next != "/"
            }
            guard isSDDL, let start = line.range(of: "D:") else { continue }
            dacl = Substring(line[start.lowerBound...])
            break
        }
        guard var rest = dacl else { return nil }
        if let sacl = rest.range(of: "S:") { rest = rest[rest.startIndex..<sacl.lowerBound] }  // drop an audit list
        var entries: [Entry] = []
        var depth = 0
        var current = ""
        for character in rest {
            if character == "(" {
                depth += 1
                current = ""
            } else if character == ")" {
                if depth == 1, let parsed = Self.entry(from: current) { entries.append(parsed) }
                depth = max(0, depth - 1)
            } else if depth >= 1 {
                current.append(character)
            }
        }
        return entries
    }

    /// One `type;flags;rights;objectGuid;inheritGuid;sid` entry. Nil for entries that do not widen access.
    static func entry(from ace: String) -> Entry? {
        let fields = ace.split(separator: ";", omittingEmptySubsequences: false).map(String.init)
        guard fields.count >= 6, fields[0] == "A" else { return nil }  // allow only; deny and audit never count
        if fields[1].contains("IO") { return nil }  // inherit-only: applies to children, not to this object
        let granted = mask(fields[2])
        let who = fields[5].trimmingCharacters(in: .whitespaces).uppercased()
        return Entry(
            audience: audiences[who] ?? .neutral, read: granted & readMask != 0, write: granted & writeMask != 0)
    }

    /// POSIX-style mode for a DACL: 0o600 plus 0o040 and 0o020 for broad groups that can read or write, plus 0o004
    /// and 0o002 for Everyone.
    static func posixMode(_ entries: [Entry]) -> Int {
        var mode = 0o600
        for entry in entries {
            switch entry.audience {
            case .group:
                if entry.read { mode |= 0o040 }
                if entry.write { mode |= 0o020 }
            case .other:
                if entry.read { mode |= 0o004 }
                if entry.write { mode |= 0o002 }
            case .neutral: break
            }
        }
        return mode
    }

    /// Decodes the file `icacls /save` writes: UTF-16 little-endian with a byte order mark, UTF-16 without one (every
    /// second byte is zero for ASCII text), a UTF-8 byte order mark, or plain UTF-8. Stray NUL characters are dropped.
    static func decodeSaved(_ data: Data) -> String {
        var bytes = [UInt8](data)
        func utf16(from start: Int) -> String {
            let units = stride(from: start, to: bytes.count - 1, by: 2).map { UInt16(bytes[$0]) | (UInt16(bytes[$0 + 1]) << 8) }
            return String(decoding: units, as: UTF16.self)
        }
        var text: String
        if bytes.count >= 2, bytes[0] == 0xFF, bytes[1] == 0xFE {
            text = utf16(from: 2)
        } else if bytes.count >= 4, bytes[1] == 0, bytes[3] == 0 {
            text = utf16(from: 0)
        } else {
            if bytes.count >= 3, bytes[0] == 0xEF, bytes[1] == 0xBB, bytes[2] == 0xBF { bytes.removeFirst(3) }
            text = String(decoding: bytes, as: UTF8.self)
        }
        text.removeAll { $0 == "\u{0}" || $0 == "\u{FEFF}" }
        return text
    }

    /// The first bytes of a saved file as hex plus its length, for a failure message that shows what icacls wrote.
    static func describeSaved(_ data: Data) -> String {
        let head = [UInt8](data.prefix(24)).map { String(format: "%02x", $0) }.joined(separator: " ")
        return "\(data.count) bytes, first bytes: \(head)"
    }

    /// Who owns a file, from the two lines `WindowsACL.ownedByUser` asks PowerShell for: the file owner, then the
    /// current account, both as `DOMAIN\name`. Nil when the text does not have two non-empty lines (unknown).
    static func ownerAndUser(from text: String) -> (owner: String, user: String)? {
        let piped = text.split(whereSeparator: { $0 == "\n" || $0 == "\r" || $0 == "\r\n" })
            .map { $0.trimmingCharacters(in: .whitespaces) }.first { $0.contains("|") }
        if let piped, let bar = piped.firstIndex(of: "|") {
            let owner = String(piped[..<bar]).trimmingCharacters(in: .whitespaces)
            let user = String(piped[piped.index(after: bar)...]).trimmingCharacters(in: .whitespaces)
            if owner == "ERR" { return nil }  // PowerShell caught an error and printed its message
            if !owner.isEmpty && !user.isEmpty { return (owner, user) }
        }
        let lines = text.split(whereSeparator: { $0 == "\n" || $0 == "\r" || $0 == "\r\n" })
            .map { $0.trimmingCharacters(in: .whitespaces) }.filter { !$0.isEmpty }
        guard lines.count >= 2 else { return nil }
        return (lines[lines.count - 2], lines[lines.count - 1])
    }

    /// Reads who owns `fileName` from `dir /q` output: the line that ends with the file name carries the owner before it
    /// as `DOMAIN\\name`. Yours when that name is the current account (`domain\\user`, case-insensitively, whole or cut off
    /// at the column) or BUILTIN\\Administrators; not yours when it names any other account; nil when there is no such
    /// line or no account on it.
    ///
    /// No space is required in front of the name. cmd gives the owner a fixed-width column, and an owner longer than the
    /// column runs straight into the file name: on the CI runner a file's row reads
    /// `12/20/2026 01:25 PM 2 runnervm4wwbs\u{5c}runneradmf.json`, the owner cut off and welded to the name.
    static func ownerFromDirLine(_ text: String, fileName: String, domain: String, user: String) -> Bool? {
        let lines = text.split(whereSeparator: { $0 == "\n" || $0 == "\r" || $0 == "\r\n" }).map { String($0) }
        let wanted = fileName.lowercased()
        guard let line = lines.first(where: { $0.lowercased().hasSuffix(wanted) }) else { return nil }
        let before = String(line.dropLast(fileName.count))
        let owner = before.split(whereSeparator: { $0 == " " || $0 == "\t" }).last.map(String.init) ?? ""
        let lower = owner.lowercased()
        guard !lower.isEmpty else { return nil }
        let me = (domain.isEmpty ? user : domain + "\\" + user).lowercased()
        if !user.isEmpty {
            if lower == me || lower.hasSuffix(me) { return true }
            // A long owner is cut off at the column, so what is left is a prefix of the account rather than all of it.
            // Eight characters is the floor: a shorter prefix would match almost any account.
            if lower.count >= 8, me.hasPrefix(lower) { return true }
        }
        let admin = "builtin\\administrators"
        if lower.hasSuffix(admin) { return true }
        if lower.count >= 8, admin.hasPrefix(lower) { return true }
        return lower.contains("\\") ? false : nil
    }

    /// True when `owner` is the current account, or the Administrators group (files made by an elevated account are
    /// owned by it). Account names are compared as text, case-insensitively; both come from the same Windows.
    static func ownerIsUser(owner: String, user: String) -> Bool {
        let owner = owner.lowercased(), user = user.lowercased()
        return owner == user || owner == "builtin\\administrators"
    }
}
