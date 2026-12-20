# Test matrix

What is tested today, what each suite needs on Windows, and how each row is verified. Statuses follow the prompt: `NOT_STARTED`, `IN_PROGRESS`, `IMPLEMENTED`, `TESTED`, `VERIFIED`, `BLOCKED`, `FAILED`. A compiled feature is only `IMPLEMENTED`; `VERIFIED` needs a recorded run.

## 1. The reference suites, measured

| Suite | Files | `@Test` declarations | Runs on | Covers |
|---|---|---|---|---|
| `Tests/CadenceCoreTests` | 66 | 950 | macOS and Linux | Ledger, hashing, canonical JSON, store, migrations, projections, parser, classifier, day rules, day states, streaks, rhythm, findings, summary, proof export and verify, presence engine and machine, spool, collectors, envelope, map, config, backups, demo seed, integration checks |
| `Tests/CadenceUITests` | 50 | 563 | macOS | Day state and app state, panel, capture, log, sheets, settings, first run, insights, recap, proof, mark, Tempo, sound, notifications, housekeeping, fault injection, budget, soak, snapshots |
| `Tests/CadenceCLITests` | 18 | 109 | macOS and Linux | Every command against a temporary home, including doctor, export, verify, setup, reopen, spool, presence backfill, backups |
| `Tests/CadenceMCPTests` | 9 | 107 | macOS and Linux | Tool list and schemas, protocol revisions, resources, prompts, write guards, rate limiting, reopen refusal |
| `Tests/CadenceIngestTests` | 1 | 1 | macOS and Linux | Two format constants only (see `EXISTING-GAPS.md` G-02) |
| **Total** | **154** | **1,730** | | |

Skipped tests in the reference repository: **0** (`grep XCTSkip Tests` returns nothing). There is nothing hidden behind a skip upstream, which makes the 27 Windows skips in the earlier port a pure port cost rather than an upstream debt.

## 2. Fixtures and vectors

| Fixture | Path | Used for | Windows requirement |
|---|---|---|---|
| Canonical JSON vectors (335 lines) | `Tests/Vectors/c14n.json` | Byte-identical canonical form | Must pass unchanged |
| Chains (1) | `Tests/Vectors/chains/` | Chain verification | Pass unchanged |
| Payloads (1) | `Tests/Vectors/payloads/` | Event payload decoding | Pass unchanged |
| Proof files (25: 2 valid, 23 tampered) | `Tests/Vectors/proofs/` | Verifier behaviour on every tamper class | Pass unchanged, both directions |
| GitHub envelopes (4) | `Tests/Vectors/github/` | GitHub mapper | Pass unchanged |
| GenAI fixtures (2) | `Tests/Vectors/genai/` | Usage import and pick | Pass unchanged |
| Transcripts (1) | `Tests/Vectors/transcripts/` | Transcript line scanner | Pass unchanged |
| Power log samples (6) | `Tests/Vectors/pmset/` | macOS power-log parsing | Windows needs its own event-log fixtures; the macOS ones stay as parser regression |
| Envelopes and maps | `Tests/Vectors/envelopes/`, `Tests/Vectors/maps/` | Envelope validation, map engine | Pass unchanged |
| Shared verifier | `tools/verify_proof.py` (147 lines) | Independent verification | Run on Windows output in CI |

## 3. The reference UI suites, and how Windows verifies each

"Logic on Windows" means the assertion moves into a Swift test of the core or `CadenceLogic` and runs on `windows-latest`. "UI automation" means a real control is driven in the packaged app.

| Mac suite | Tests | What it asserts | Windows verification |
|---|---|---|---|
| `DayClockTests` | 34 | Boundary rollover, clock changes, timezone changes, sleep | Logic on Windows plus a UI automation case for the visible day change |
| `NotificationPlanTests` | 31 | Categories, actions, schedule for seven workdays, leave skipped, no titles | Logic on Windows; UI automation that the toast fires and its action works |
| `CaptureTests` | 31 | Chip parsing, empty line, save, keep open, recall, duplicate offer | Logic on Windows for parsing; UI automation for chips and keys |
| `LogTests` | 29 | Day groups, search, filters, empty state, detail history, late mark | UI automation |
| `TodayTests` | 23 | Cards, plan rows, found today, 23 states | UI automation plus the 23-state screenshot set |
| `AppStateTests` | 23 | State assembly, store failures | Logic on Windows |
| `HousekeepingTests` | 22 | Retention, backups, log rotation | Logic on Windows |
| `SheetTests` | 21 | Plan and wrap-up flows, reason chips, seal | UI automation |
| `PanelTests` | 21 | Panel content per state, keys, actions | UI automation |
| `CadenceSoundTests` | 20 | Levels, mute, which cue plays when | Logic on Windows; audio output not assertable |
| `PresencePipelineTests` | 18 | Sample to span, lock and unlock, crash recovery | Logic on Windows plus a real session capture |
| `DayBrowserTests` | 18 | Previous and next day | Logic on Windows |
| `SettingsTests` | 16 | Every row writes its config key | UI automation |
| `LoginItemControllerTests` | 15 | Register, query, remove | UI automation plus Task Scheduler readback |
| `TempoTests` | 14 | Pose per state, water level, uniqueness | Logic on Windows for the pose table; rendering by screenshot |
| `ChartTests` | 14 | Series values, table twins, forming state | Logic on Windows for figures; UI automation for the table twin |
| `FaultInjectionTests` | 13 | Busy, denied, corrupt, disk full, newer schema | UI automation with a damaged store |
| `ProofTests` | 12 | Export, verify, redaction, witnesses | Logic on Windows plus the Python verifier |
| `LogLineTests` | 11 | Kind and origin from a line, link chips, discreet naming | Logic on Windows |
| `InsightsTests` | 11 | Chapter order, numbers, comparisons | Logic on Windows; UI automation for rendering |
| `RecapTests` | 10 | Frame text from findings | Logic on Windows |
| `MarkTests` | 10 | 24 states distinct by form, level rules, breathing | Logic on Windows for the form; icon comparison for the pixels |
| `InboxTests` | 10 | Why each proposal, accept, dismiss, edit keeps origin | UI automation |
| `BudgetTests` | 10 | Idle CPU, memory, panel latency, MCP latency | Measured on Windows hardware (Phase 10) |
| `AppLogTests` | 10 | Log lines, rotation, redaction | Logic on Windows |
| `StreakRoadTests` | 9 | Streak geometry values | Logic on Windows |
| `TokenTests` | 8 | Token values against the design tables | Logic on Windows; visual check for rendering |
| `SoundFilesTests` | 7 | The generated sound set matches the script | Logic on Windows |
| `FirstRunTests` | 7 | Six steps, skips, flag set | UI automation |
| `DayStoreLoaderTests` | 7 | Load, empty, failure | Logic on Windows |
| `StoreLocationTests` | 6 | Folder resolution | Logic on Windows with Windows paths |
| `DayStateTests` | 6 | 23 states from data | Logic on Windows |
| `DayModelTests` | 6 | Model updates from the store | Logic on Windows |
| `StringCatalogTests` | 4 | Every string is localised and present | Not applicable on Windows; replaced by a resource-string test |
| `NotificationHorizonTests` | 4 | Seven workdays, leave skipped | Logic on Windows |
| `AppWriterTests` | 4 | Writes go through the journal with the right actor | Logic on Windows |
| `KeyboardMapTests` | 3 | Panel keys | UI automation |
| `SoakTests` | 2 | Extended operation | Phase 10 soak on Windows |
| `UISmokeTests` | 1 | Every screen opens | UI automation |
| `CLIWriteLatencyTests` | 1 | CLI write to UI update under 1 s | Measured on Windows (the port measured 252 ms) |

## 4. The 27 tests skipped on Windows by the earlier port, and their plan

Source: `lakshanir8/Cadence-win` `docs/WINDOWS-SKIPPED-TESTS.md`. Counted from `.disabled(if: isWindowsPlatform)` markers; the file records 33 before replacement rounds and 27 after.

| Category | Count | Tests | Windows plan |
|---|---|---|---|
| Symlinks, or symlinks plus modes | 13 | `CollectorRunnerTests.aSymlinkedApprovalsFileIsNotTrusted`; `ClaudeCodeSetupTests.aSymlinkedSettingsFileStaysASymlink`, `theFileKeepsItsOwnMode`, `anIdenticalSkillIsLeftAlone`, `aDanglingSettingsLinkIsRefusedAndNothingIsWritten`, `aLoopingSettingsLinkIsRefusedAndNothingIsWritten`, `aDanglingSkillLinkIsRefusedBeforeAnythingElseIsWritten`, `aLoopingSkillLinkIsRefused`, `aWorkingSkillLinkIsFollowedAndStaysALink`, `aWorkingSettingsLinkKeepsTheTargetsModeNotTheLinks`, `aModeIsReadFromTheFileALinkPointsAtAndNeverFromTheLink`; `AgentChecksTests.aLinkThatLeadsNowhereIsUnknownNotMissing`; `SetupCommandTests.setupRefusesASettingsLinkThatLeadsNowhereAndWritesNothing` | Reparse-point tests run when the account can create symlinks (probe first, and fail CI if it cannot). For the rest, replace "mode" with "owner-only ACL" and keep the intent: a link is refused, a link is not followed silently |
| File modes or ACLs only | 7 | `ConfigTests` (0644 and 0640 cases); `AuditTests` (two cases); `CollectSchedulerTests.invalidJobsAreRejectedWithoutRunningAnything`; `CollectorRunnerTests.approvalsInAFileOthersCanWriteAreNotTrusted`, `aConfigOthersCanReadTurnsCollectorsOff`; `CommandTests.doctorFailsOnLooseFolders` | Write the ACL twin: grant a second ACE, assert refusal; remove it, assert pass. These are the tests that make the security claim real on Windows |
| POSIX tools in `ProcessRunnerTests` | 10 | `stdinReachesTheChildAndStdoutComesBack`, `noStdinMeansNoInput`, `limitsAndExitStatusAreReported`, `aSlowChildIsStoppedAtTheTimeout`, `aRelativeExecutableIsRefused`, `theTimeoutReachesEverythingTheCommandStarted`, `aCommandThatIgnoresSIGTERMIsKilled`, `aBackgroundChildCannotHoldTheRunOpen`, `theEnvironmentAndFolderAreExactlyAsGiven`, `theStderrTailKeepsTheLastBytes` | The port already began this with Python children and two twins (`windowsTheTimeoutReachesTheGrandchildToo`, `windowsABackgroundChildCannotHoldTheRunOpen`); finish it, with a Job Object for the tree-kill case |
| macOS launchd template | 1 | `CollectSchedulerTests.theLaunchAgentTemplateIsAPlistWithTheSpecKeys` | Replaced by a Task Scheduler XML twin |
| POSIX path expectation | 1 | `InterfaceTests.fileRootsDefault` | Replaced by a Windows folder test |
| Open-file sharing violation | 1 | `StoreObserverTests.theProbeReadsAMissingFileAsUnreadableAndTheFileOnceItExists` | Redesign the probe so it does not delete a file another handle holds; assert the same intent |

No test may stay skipped without a reason recorded in this table and in `DEVELOPMENT-STATUS.md`.

## 5. New suites this build adds

| Suite | Framework | What it proves |
|---|---|---|
| `Cadence.CoreBridge.Tests` | xUnit | Typed contracts: every method, every error kind, cancellation, timeout, pipe restart |
| `Cadence.Platform.Tests` | xUnit | Tray state mapping, hotkey registration and clash detection, session events, single instance |
| `Cadence.Collectors.Tests` | xUnit | Approval, limits, environment, retry, rate-limit handling, offline recovery, health |
| `Cadence.Presence.Tests` | xUnit | Sample to span with Windows inputs, pause and resume across processes, spool import idempotency |
| `Cadence.Security.Tests` | xUnit | ACLs, pipe ACL, credential round trip, redaction, import-table check helper |
| `Cadence.CrossPlatform.Tests` | xUnit + Swift | Ledger hash equality, rebuild equality, proof round trip, envelope and map equality |
| `Cadence.UITests` | UI Automation (WinAppDriver or Appium-for-Windows) | Every control in `UI-PARITY.csv` that is marked for UI automation |
| Visual diff | Screenshot comparison against `docs/snapshots/` | Per-screen similarity with the measurement method and its caveats recorded |

## 6. CI matrix

| Job | Runner | What runs | Gate |
|---|---|---|---|
| `core-windows` | `windows-latest` | Swift core, CLI, MCP, Ingest suites on Windows; the 27 twins; fixtures | No failures, no new skips |
| `core-linux` | `ubuntu-latest` | The Linux-safe subset, as upstream runs it | No failures |
| `app-build` | `windows-latest` | The 13 C# projects, WinUI 3 | Builds; zero WebView2 references |
| `app-tests` | `windows-latest` | xUnit suites | No failures |
| `ui-automation` | `windows-latest` | UI automation against the packaged app | No failures |
| `proof-roundtrip` | both | Windows proof through the Python verifier, macOS fixture through the Windows verifier | Both pass |
| `isolation` | `windows-latest` | Network attempt from the packaged app; import-table check | Both must fail as designed |
| `installer` | `windows-latest` | Install, upgrade, rollback, uninstall on a clean image | Each step asserted |
| Platform sweep (Phase 11) | Windows 10 22H2, Windows 11, x64, ARM64 where dependencies allow, 100/125/150/175/200 percent DPI, standard user account | The same UI automation set | Recorded per platform |

## 7. Definition of done per status

| Status | Requires |
|---|---|
| `IMPLEMENTED` | Code merged on `core`, builds on `windows-latest` |
| `TESTED` | The relevant automated test passes in a named run |
| `VERIFIED` | `TESTED`, plus the runtime evidence named in `FEATURE-PARITY.csv` for that row (a screenshot, a capture, a real-machine session) |
| `BLOCKED` | The reason, what was tried, and what would unblock it (for example: no GitHub credential available for the collector) |
| `FAILED` | The failing run id and the observed behaviour |

## 8. The suite on Windows, and what its first run found

Until phase A the whole Swift suite had only ever run on Linux. The core-windows job now runs `swift test --package-path
core` with no filter and no skip list, so the parity claim covers the half that matters.

First run: **50620461018**, job "The Swift core on Windows", step "Run the core's tests on Windows". 1,417 tests in 118
suites, 310 seconds, 13 issues of which 2 are known-issue markers that predate the step. The failures fell into three
causes, and each was fixed at its cause rather than at the test:

| Cause | Tests | What was wrong | Fix |
|---|---|---|---|
| The checkout, not the code | `schemaMatchesTheSpecDDL`, `swiftSchemaMatchesTheSQLFile`, `hooksBlockEqualsTheFileByteForByte`, `skillEqualsTheFileByteForByte`, `embeddedVerifierIsTheTestedScript` | Five tests read a file from the working copy and compare it byte for byte against a string embedded in the code, with LF. There was no `.gitattributes`, so the Windows checkout had CRLF and every line differed by a byte git put there. | `.gitattributes` at the repository root: `* text=auto eol=lf`, with the binary types pinned. The tests are unchanged. |
| Windows behaviour, in the code | `windowsAFileYouWroteIsOwnedByYou` | `WindowsACL.ownedByUser` asked `dir /q` for a single file; on the runner that form came back with no owner column, which read as "unknown" (nil) for a file the test had just written. | It lists the parent directory, whose lines always carry the owner, and finds the file's line by name. |
| Windows behaviour, in the code | `windowsNoStdinMeansNoInput` | With no stdin the child was given `FileHandle.nullDevice`, which is `/dev/null` and does not exist on Windows, so a child that reads stdin failed on a broken handle instead of seeing end-of-file. | A child with no stdin gets `NUL`, opened for reading: a valid handle that is always empty. |
| The machine, not the code | `aBurstOfOneHundredWritesIsFarFewerThanOneHundredReloads` | The test waited for "one more change" and assumed it was the reload caused by the end of the burst. A slower machine reloads during the burst too, so the second change was an earlier one and the assertion about the last reload failed. | It waits, bounded, for a reload recorded at or after the last write, which is what the assertion actually requires. The assertions are unchanged. |
| The machine, not the code | the read budgets (`BudgetTests`) | docs/SPEC.md section 8.6's 100 ms read gate and the 150 ms Recap guard are figures for the machine the spec was written on. On the runner the Insights summary measured 205 ms and the Recap 256 ms, on code that passes both at the default on Linux in the same workflow. | The Windows job sets `CADENCE_BUDGET_SLACK=2.5`, the factor `BudgetTests` already provides for this. Every measured number is still printed against the spec's own figure, and the Linux job keeps the factor at 1, so a real regression still fails there. |

The step also prints every issue now instead of the last eighty lines, because the summary says how many there were and
a failure that scrolls past the tail is a failure nobody can act on.
