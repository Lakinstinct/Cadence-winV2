import CadenceCore
import Foundation
import Testing

/// F-005: five processes writing at the same moment, which is the row's own criterion and the one thing about the store
/// that a single-writer test cannot show.
///
/// The store opens in WAL with busy_timeout 3000, so a writer that finds the lock taken waits for it rather than failing at
/// once. What has to be true afterwards is that nothing was lost and nothing was torn. A writer that waited its three
/// seconds and gave up is the documented outcome, not a defect - `CadenceError.storeBusy` is exit 3 and its own words are
/// "the store is busy; another Cadence process is writing" - so what is counted here is the number that landed, and a run
/// that reports fewer must still find the store whole.
@Suite struct FiveWritersTests {
    let cli = CLIHome()

    @Test func fiveProcessesWriteAtOnceAndEveryEntryThatLandedIsWhole() throws {
        defer { cli.remove() }
        let commands = (1...5).map { number in ["log", "Process \(number) wrote its own line"] }
        let runs = try cli.runConcurrently(commands)
        for run in runs {
            #expect(
                run.status == 0 || run.status == 3,
                "a writer exited with something other than a write or the documented busy refusal")
        }

        let landed = runs.filter { $0.status == 0 }.count
        #expect(landed > 0, "no writer managed to write at all")

        let today = try cli.json(["today"])
        let entries = try #require(today["entries"]?.arrayValue)
        // The counts are printed by the failure itself, so a lost write shows as the two numbers not matching.
        #expect(entries.count == landed, "a write was lost, or one was counted twice")

        // Nothing torn: every entry is one whole line, not half of one.
        for entry in entries {
            let title = try #require(entry["title"]?.stringValue)
            #expect(title.hasPrefix("Process ") && title.hasSuffix(" wrote its own line"), "an entry came back torn")
        }

        // And the store still answers after all of it, which is what "not corrupted" means to the next command.
        let again = try cli.run(["today"])
        #expect(again.status == 0, "the store stopped answering after five writers")
    }
}
