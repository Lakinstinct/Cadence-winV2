import Foundation
import Testing

@testable import CadenceCore

/// Pure text tests for the SDDL to mode mapping. They run on Linux and macOS and need no Windows.
@Suite struct AccessControlTests {
    func mode(_ sddl: String) -> Int? { AccessControl.entries(sddl: sddl).map(AccessControl.posixMode) }

    @Test func ownerSystemAndAdministratorsOnlyIsPrivate() {
        #expect(mode("D:PAI(A;;FA;;;SY)(A;;FA;;;BA)(A;;FA;;;S-1-5-21-1-2-3-1001)") == 0o600)
    }

    @Test func everyoneAndUsersMapToOtherAndGroupBits() {
        #expect(mode("D:PAI(A;;FA;;;SY)(A;;0x1200a9;;;WD)") == 0o604)  // read and execute for Everyone
        #expect(mode("D:PAI(A;;FA;;;SY)(A;;FRFX;;;BU)") == 0o640)  // Users read
        #expect(mode("D:PAI(A;;FA;;;SY)(A;;FRFX;;;BU)(A;;FRFX;;;WD)") == 0o644)
        #expect(mode("D:PAI(A;;FA;;;AU)") == 0o660)  // Authenticated Users full: read and write
        #expect(mode("D:PAI(A;;FA;;;S-1-1-0)") == 0o606)  // a full SID string for Everyone: only the other bits
        #expect(mode("D:PAI(A;;FW;;;WD)") == 0o602)  // write only
    }

    @Test func appContainerGroupsAreBroadToo() {
        #expect(mode("D:PAI(A;;FR;;;AC)") == 0o640)
        #expect(mode("D:PAI(A;;FR;;;S-1-15-2-2)") == 0o640)
    }

    @Test func denyAuditInheritOnlyAndUnknownAccountsDoNotCount() {
        #expect(mode("D:PAI(D;;FA;;;WD)(A;;FA;;;SY)") == 0o600)  // deny is never credited and never adds
        #expect(mode("D:PAI(A;OICIIO;GA;;;BU)") == 0o600)  // applies to children only
        #expect(mode("D:PAI(A;;FA;;;S-1-5-21-9-9-9-500)") == 0o600)  // an individual account
        #expect(mode("D:PAI(A;;FA;;;CO)(A;;FA;;;OW)") == 0o600)
        #expect(mode("D:PAI(A;;FA;;;SY)S:AI(AU;SA;FA;;;WD)") == 0o600)  // an audit entry is not access
    }

    @Test func readControlAloneIsNotRead() {
        #expect(mode("D:PAI(A;;RC;;;WD)") == 0o600)
        #expect(mode("D:PAI(A;;0x20000;;;WD)") == 0o600)
        #expect(mode("D:PAI(A;;0x1301bf;;;AU)") == 0o660)  // modify
    }

    @Test func aSavedFileIsFoundAmongPathAndBlankLines() {
        let saved = "C:\\Users\\x\\config.json\r\nD:AI(A;ID;FA;;;SY)(A;ID;FRFX;;;BU)\r\n\r\n"
        #expect(mode(saved) == 0o640)
        // A path on drive D: is not mistaken for SDDL.
        #expect(mode("D:\\data\\config.json\nD:PAI(A;;FA;;;SY)") == 0o600)
        #expect(mode("no acl here") == nil)
    }

    @Test func theSavedFileDecodesFromUTF16WithAByteOrderMarkOrUTF8() {
        let text = "x.json\nD:PAI(A;;FA;;;WD)\n"
        var utf16: [UInt8] = [0xFF, 0xFE]
        for unit in text.utf16 { utf16 += [UInt8(unit & 0xFF), UInt8(unit >> 8)] }
        #expect(AccessControl.decodeSaved(Data(utf16)) == text)
        #expect(AccessControl.decodeSaved(Data(text.utf8)) == text)
        #expect(mode(AccessControl.decodeSaved(Data(utf16))) == 0o606)
    }

    @Test func aSavedFileInUTF16WithoutAByteOrderMarkOrWithUTF8BOMDecodes() {
        let text = "x.json\r\nD:PAI(A;;FRFX;;;BU)\r\n"
        var plain: [UInt8] = []
        for unit in text.utf16 { plain += [UInt8(unit & 0xFF), UInt8(unit >> 8)] }
        #expect(mode(AccessControl.decodeSaved(Data(plain))) == 0o640)
        #expect(mode(AccessControl.decodeSaved(Data([0xEF, 0xBB, 0xBF] + Array(text.utf8)))) == 0o640)
        #expect(AccessControl.describeSaved(Data([0xFF, 0xFE, 0x78])).hasPrefix("3 bytes, first bytes: ff fe 78"))
    }

    @Test func rightsFieldsParse() {
        #expect(AccessControl.mask("0x1") == 1)
        #expect(AccessControl.mask("FRFX") == 0x120089 | 0x1200a0)
        #expect(AccessControl.mask("") == 0)
        #expect(AccessControl.mask("ZZ") == 0)
    }

    @Test func theOwnerIsReadFromADirLine() {
        let out = " Volume in drive C has no label.\r\n Directory of C:\\t\r\n\r\n12/05/2026  03:00 PM                 2 RUNNERVM\\runneradmin f.json\r\n               1 File(s)\r\n"
        #expect(AccessControl.ownerFromDirLine(out, fileName: "f.json", domain: "RUNNERVM", user: "runneradmin") == true)
        #expect(AccessControl.ownerFromDirLine(out, fileName: "f.json", domain: "OTHER", user: "bob") == false)
        let admin = "12/05/2026  03:00 PM  2 BUILTIN\\Administrators f.json\r\n"
        #expect(AccessControl.ownerFromDirLine(admin, fileName: "F.JSON", domain: "X", user: "y") == true)
        #expect(AccessControl.ownerFromDirLine(out, fileName: "g.json", domain: "RUNNERVM", user: "runneradmin") == nil)
    }

    /// The welded row this runner actually prints, taken verbatim from the probe in run 50628735229: the owner is longer
    /// than cmd's owner column, so it is cut off and runs straight into the file name with no space between them.
    @Test func theOwnerIsReadFromAWeldedRow() {
        let out = " Volume in drive C is Windows\r\n Volume Serial Number is A0A9-C312\r\n\r\n"
            + " Directory of C:\\Users\\RUNNER~1\\AppData\\Local\\Temp\\own-47E297AD\r\n\r\n"
            + "12/20/2026 01:25 PM runnervm4wwbs\\runneradm.\r\n"
            + "12/20/2026 01:25 PM BUILTIN\\Administrators ..\r\n"
            + "12/20/2026 01:25 PM 2 runnervm4wwbs\\runneradmf.json\r\n"
            + " 1 File(s) 2 bytes\r\n 2 Dir(s) 77,056,606,208 bytes free\r\n"
        // The file's own row: owner cut off at "runneradm" and welded to the name.
        #expect(AccessControl.ownerFromDirLine(out, fileName: "f.json", domain: "runnervm4wwbs", user: "runneradmin") == true)
        // A row where the owner fits the column and keeps its space.
        let spaced = "12/20/2026 01:25 PM 2 RUNNERVM\\runneradmin     f.json\r\n"
        #expect(AccessControl.ownerFromDirLine(spaced, fileName: "f.json", domain: "RUNNERVM", user: "runneradmin") == true)
        // Somebody else's file, welded the same way.
        let other = "12/20/2026 01:25 PM 2 CONTOSO\\someoneelsef.json\r\n"
        #expect(AccessControl.ownerFromDirLine(other, fileName: "f.json", domain: "runnervm4wwbs", user: "runneradmin") == false)
        // The dot rows are read the same way, and one of them is owned by the user and one by Administrators.
        #expect(AccessControl.ownerFromDirLine(out, fileName: "..", domain: "runnervm4wwbs", user: "runneradmin") == true)
        // A name that is not in the listing is unknown, not "not yours".
        #expect(AccessControl.ownerFromDirLine(out, fileName: "g.json", domain: "runnervm4wwbs", user: "runneradmin") == nil)
    }

    @Test func ownerAndUserAreReadFromTwoLinesAndCompared() {
        let two = AccessControl.ownerAndUser(from: "BUILTIN\\Administrators\r\nRUNNER\\runneradmin\r\n")
        #expect(two?.owner == "BUILTIN\\Administrators" && two?.user == "RUNNER\\runneradmin")
        #expect(AccessControl.ownerAndUser(from: "one line only\n") == nil)
        #expect(AccessControl.ownerAndUser(from: "") == nil)
        let bar = AccessControl.ownerAndUser(from: "BUILTIN\\Administrators|RUNNER\\runneradmin\r\n")
        #expect(AccessControl.ownerAndUser(from: "ERR|boom\r\n") == nil)
        #expect(bar?.owner == "BUILTIN\\Administrators" && bar?.user == "RUNNER\\runneradmin")
        #expect(AccessControl.ownerIsUser(owner: "RUNNER\\RunnerAdmin", user: "runner\\runneradmin"))
        #expect(AccessControl.ownerIsUser(owner: "BUILTIN\\Administrators", user: "RUNNER\\x"))
        #expect(!AccessControl.ownerIsUser(owner: "NT AUTHORITY\\SYSTEM", user: "RUNNER\\x"))
        #expect(!AccessControl.ownerIsUser(owner: "RUNNER\\other", user: "RUNNER\\x"))
    }

    /// The path shape `cmd` is given. A Foundation file URL on Windows reports its path as `/C:/...`, and a leading
    /// backslash in front of a drive letter makes `dir` fail with "The system cannot find the path specified", which read
    /// as "owner unknown" for a file that was plainly there.
    @Test func theOwnerQueryGetsThePathShapeCmdExpects() {
        #expect(WindowsACL.nativePath("/C:/Users/x/f.json") == "C:\\Users\\x\\f.json")
        #expect(WindowsACL.nativePath("C:\\Users\\x\\f.json") == "C:\\Users\\x\\f.json")
        #expect(WindowsACL.nativePath("C:/Users/x") == "C:\\Users\\x")
        #expect(WindowsACL.nativePath("\\\\?\\C:\\Users\\x") == "C:\\Users\\x")
        #expect(WindowsACL.nativePath("relative\\file") == "relative\\file")
    }

    /// A file the test just wrote is owned by the current account (or Administrators). UNTESTED until CI.
    @Test(.enabled(if: isWindowsPlatform)) func windowsAFileYouWroteIsOwnedByYou() throws {
        let dir = FileManager.default.temporaryDirectory.appendingPathComponent("own-\(UUID().uuidString)")
        try FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: dir) }
        let url = dir.appendingPathComponent("f.json")
        try Data("{}".utf8).write(to: url)
        PlatformFS.$aclFacts.withValue(true) {
            let owned = WindowsACL.ownedByUser(of: url.path)
            // The reason, recorded as its own issue so it reaches the CI annotation: Swift Testing's message on the
            // expectation below is not printed with the issue, and this is the only place the runner's own output can be
            // read from.
            if owned != true {
                // Printed with a marker as well as recorded: Swift Testing's annotation carries the test name but not the
                // issue's own text, and the workflow lifts these lines into annotations, which is the only way to read the
                // runner's own output without the log.
                print("CADENCE-DIAG ownedByUser(\(url.path)) said \(String(describing: owned)); \(WindowsACL.lastFailure)")
                Issue.record("ownedByUser said \(String(describing: owned)); \(WindowsACL.lastFailure)")
            }
            #expect(owned == true, "\(WindowsACL.lastFailure)")
            #expect(PlatformFS.facts(url, followSymlinks: false)?.ownedByUser == true, "\(WindowsACL.lastFailure)")
        }
    }

    /// The Windows seam itself. Only meaningful on Windows; elsewhere chmod and stat already agree.
    @Test(.enabled(if: isWindowsPlatform)) func windowsRoundTripsModesThroughTheAcl() throws {
        let dir = FileManager.default.temporaryDirectory.appendingPathComponent("acl-\(UUID().uuidString)")
        try FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: dir) }
        let url = dir.appendingPathComponent("f.json")
        try Data("{}".utf8).write(to: url)
        PlatformFS.$aclFacts.withValue(true) {
            for wanted in [0o600, 0o640, 0o644, 0o666] {
                #expect(setTestMode(url, wanted))
                #expect(PlatformFS.facts(url, followSymlinks: false)?.mode == wanted, "wanted \(String(wanted, radix: 8)); \(WindowsACL.lastFailure)")
            }
        }
    }
}
