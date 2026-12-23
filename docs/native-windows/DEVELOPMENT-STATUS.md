# Development status

## Where the build actually stands (20 December 2026)

This file is the Phase 0 record and it is kept as written. Read this section first: the phase description below
describes the tree on 19 December, before any code existed, and it is no longer the state of the repository.

- The Swift core is ported and green. `core/` carries the Mac's `CadenceCore`, `cadence`, `CadenceMCP`,
  `CadenceIngest`, `tools`, `examples` and `integrations`; `Store/Schema.swift`, `Store/Schema.sql`,
  `Store/Migrations.swift`, `Sources/cadence/Output.swift` and `tools/verify_proof.py` are byte-identical to the
  Mac's. Last fully green CI run: 50611533576 on `bda5737`, seven jobs.
- One tree. The interface's projects and the engine's are in this repository together, listed in
  `Cadence.Windows.slnx`, and one CI job builds and tests every .NET project from one checkout. Nothing is fetched from
  another branch any more. This is phase A of `PARITY-GAP-AUDIT.md`, and it closed green on run
  [`50631387054`](https://github.com/Lakinstinct/Cadence-winV2/actions/runs/50631387054) at `f4fea8e`: all seven jobs,
  including the Swift core's whole suite run on Windows for the first time.
- Phase B, screen by screen. The window frame, Today (five layouts), Log, Inbox, Settings (eight panes) and Insights are
  built, and Insights now carries its nine chapters with their nine pictures: the figures and the words come from the core
  (`core/Sources/CadenceLogic/InsightsModel.swift` and the seven figure files beside it), the drawing from
  `Cadence.UI/Screens/Insights/Charts.cs`. Green on run
  [`50668698499`](https://github.com/Lakinstinct/Cadence-winV2/actions/runs/50668698499) at `62ce1b6`: every .NET project
  built, the Swift suite ran on Windows, and the capture harness rendered every sheet including all nine charts. Proof,
  Recap, Panel, Tempo and the sheets are still to come.
- The whole tree is green end to end. Run
  [`50703509965`](https://github.com/Lakinstinct/Cadence-winV2/actions/runs/50703509965) at `3de886e`: all eight jobs -
  both toolchains, the Swift core's whole suite on Linux, the whole solution built and tested as one tree, the Swift core
  on Windows, the budget job, the native shell and the installer. It is the first run where the capture harness opened
  with the control resources merged, so all thirty-seven sheets drew, including the Log's five and both TextBox sheets.
  Two timing failures were fixed to get here, and `BUDGET-SUITES.md` records why they took different fixes: one was a
  poll standing in for a publication that had already happened, the other a genuine wait whose budget was too small for a
  shared runner.
- Proof is built, and green. Run
  [`50717274248`](https://github.com/Lakinstinct/Cadence-winV2/actions/runs/50717274248) at `cb55369`: all eight jobs,
  with `Cadence.UI/Screens/Proof/` in the tree - the four cards, the range presets, the preview under the file's own
  redaction, the witness codes, Export and check, and Check a file, all reading the core's answers. The six Proof parity
  rows sit at `BUILT_UNVERIFIED` until someone has looked at the `proof-cards` and `proof-exported` sheets, which is the
  rule for every row.
- The budget suites report and do not gate. Run 50676887275 failed on `withKnownIssue` in `BudgetTests.swift` because the
  code came out *faster* than the known issue and the issue did not reproduce; run 50672329005 passed the same tree. They
  now run in their own `core-budget` job with `continue-on-error`, both blocking core jobs skip them with
  `--skip BudgetTests`, and `docs/native-windows/BUDGET-SUITES.md` records why, what was not touched, and what it costs.
  Nothing in the pinned macOS checkout is edited; the budget tests are this repository's own port.
- The tray, the panel and the first run do not exist yet.
  `docs/native-windows/PARITY-GAP-AUDIT.md` is the current measurement: 7 of the nineteen parity items done, 6 partial,
  6 missing, and every missing one is in the interface or the release.
- The feature and UI parity rows below are still the Phase 0 counts and are still `NOT_STARTED`. They move only with a
  capture or a named passing test, as `COMPLETION-SPEC.md` says.

### Runs that are not the tip's own (23 December 2026)

A run is only evidence for the head it was cut from. These two are not the tip's, and each says why in one line so that a
reader does not have to reconstruct it:

- [`51275968690`](https://github.com/Lakinstinct/Cadence-winV2/actions/runs/51275968690) at `e078b9a` is **orphaned**:
  `e387543` went up over it while it was live, and it was cancelled during step 5, "Build the interface, and the capture
  harness for x64". It reached no render step and produced no captures artifact - `tempo-comparison` is all it left - so
  there are no pictures and no numbers in it at all. It is listed because the next run's captures will be the only
  evidence for this harness code, and a cancelled run beside a green one is the kind of thing that gets mistaken for
  evidence later.
- [`51273544069`](https://github.com/Lakinstinct/Cadence-winV2/actions/runs/51273544069) at `b945328` **never compiled**:
  CS0128 at `Harness.cs(139,37)`, the window's pixel size named `pixels` where the capture's bytes already were, and eight
  follow-on errors from it. It drew nothing - every render step was skipped - and the push of `e078b9a` cancelled it.
  `tools/check-harness.sh` exists because of it.

The rule that keeps this list short: a head goes up only when the run on the previous head has completed, unless that run
never compiled, in which case nothing in it can be read as final and the push is allowed. Check the run's state before
every push, not only when unsure.

## Phase

Phase 0: complete repository intelligence.

## Objective

Read both reference repositories in full and account for every macOS feature, screen, component, command, integration, table, migration, test and privacy guarantee, so that the Windows build starts from facts rather than from the specification's prose. Exit criterion from the master prompt: every discovered macOS feature is accounted for.

Order change from the owner on 19 December 2026: Phase 0 is the only phase this round, and it must go wider than the prompt's minimum. Nothing from Phase 1 onwards is started.

## Implementation completed

- Read the macOS reference in full: 437 Swift files, 283 under `Sources/` (49,686 lines) and 154 under `Tests/` (32,611 lines); 1,730 `@Test` declarations; 0 `XCTSkip`; 0 `TODO`/`FIXME` in `Sources/`.
- Read the earlier Windows attempt in full: the Swift core port, `CadenceLogic` (41 files, 5,720 lines, 188 tests), `windows-shell` (Rust, 1,011 + 146 lines), `windows-ui` (Rust, rejected toolkit), `web` (59 TypeScript files, rejected web shell), `packaging/windows`, its 14 documents and its skipped-test register.
- Counted and recorded: 23 day states, 24 mark states, 20 entry kinds, 7 families, 20 ledger event types, 7 tables plus `meta`, 8 settings panes, 6 first-run steps, 9 insights chapters, 173 SwiftUI views, 9 MCP tools, 2 resources, 3 prompts, 56 CLI command names, 4 envelope record types, 25 proof fixtures.
- Wrote the ten documents the prompt requires, with 98 feature rows, 154 UI rows and 214 component rows.
- Recorded the divergences found between `docs/SPEC.md` and the code, and the unfinished work in the earlier port.

## Files created

```
docs/native-windows/
├── MASTER-PLAN.md
├── FEATURE-PARITY.csv          (98 features)
├── UI-PARITY.csv               (154 surfaces and states)
├── COMPONENT-MAPPING.csv       (214 components: 173 views, 41 supporting)
├── API-MAPPING.md
├── DATABASE-COMPATIBILITY.md
├── SECURITY-MODEL.md
├── EXISTING-GAPS.md            (29 gaps: 15 in macOS, 14 in the earlier port)
├── TEST-MATRIX.md
└── DEVELOPMENT-STATUS.md
```

## Files modified

None. No production code was written in this phase, and no file in either reference repository was changed.

## Tests executed

None. This phase produced documents only. The reference suites were counted, not run: no macOS, Swift or .NET toolchain exists in the build environment, and the reference repository has no CI (`.github/` holds only an issue-template placeholder).

## Passed tests

Not applicable to this phase.

## Failed tests

Not applicable to this phase.

## Skipped tests and reasons

The reference repository has none. The earlier Windows attempt skips 27 tests on Windows; all 27 are enumerated by category in `TEST-MATRIX.md` section 4, with the twin or replacement each needs.

## Runtime verification evidence

None yet. Every claim in the ten documents is a fact read from source at a named path, with the counting method stated in `MASTER-PLAN.md` section 1. Nothing is a runtime result, and nothing here is `VERIFIED` in the prompt's sense.

## Remaining gaps

- 98 features, 154 UI states and 214 components are `NOT_STARTED`; that is the whole of Phases 1 to 12.
- Four decisions need an owner before Phase 1 can be more than scaffolding:
  1. Whether the C# layer renders state computed in Swift (recommended in `EXISTING-GAPS.md` part C) or recomputes it from raw rows. This decides the contract shape, which the frontend agent owns.
  2. Which packaging model is attempted first, because it decides whether the no-network promise can be OS-enforced (`SECURITY-MODEL.md` S-01).
  3. Whether the 27 skipped Windows tests are fixed or formally accepted as platform differences.
  4. Whether the Windows-only CLI commands added by the earlier port (`plan edit`, `plan move`, `entry edit`, `day note`, `parse`, `secret`, `mark`, `presence import-spool`, `setup startup-task`, `collect watch`) are kept, since each one either extends the ledger surface or duplicates it.
- Two things cannot be verified from this environment at all: anything requiring macOS (the reference behaviour itself, the 736 snapshot baselines' provenance beyond the files) and anything requiring a real Windows machine (sign-in triggering startup, BitLocker state for a standard user, real tray behaviour after an Explorer restart).

## Functional parity

Corrected 22 December 2026, and again the same day. This line said "0 of 98 feature rows implemented" and that was true when
it was written; it is not true now. On `v1-one-tree` the shell and the core are one tree: eight screens are built and
registered (Today, Log, Insights, Recap, Proof, Inbox, Panel, Settings), first run is built and opens before the day on a
fresh install, the tray icon, the flyout panel and its click-away hook are wired, the three global shortcuts are registered at
start and every refusal is logged, Tempo is drawn from the core's own pose and "Show Tempo" changes whether it is, and all six
of the Mac's sounds are computed, shipped and played. 461 C# tests run in CI - 323 design system, 10 contracts, 128 shell -
beside the Swift core's own suites in the same workflow.

Notifications exist as of 22 December and are not yet proven on a real install. The core still plans and words every
reminder (`notifications.plan`); the shell now builds the toast, registers the app id and its Start-menu shortcut in the
installer, asks Windows at startup whether a toast can actually be delivered, and says in Settings what this machine will do
instead of leaving the buttons to vanish. On the CI runner that check reports that notifications are turned off for the app,
so the toast path has been exercised as far as a runner allows and no further.

What is still not implemented, named rather than counted: the packaging and signing decision (the installer is unpackaged
NSIS today, and a packaged MSIX would join it), and the proof that needs a real desktop - a toast, a tray icon after an
Explorer restart, a chord from a real keyboard, BitLocker state for a standard user. `FEATURE-PARITY.csv` rows are still
marked `NOT_STARTED`: moving one is its own job and has not been done. `UI-PARITY.csv` has started to move - 9 `DONE`, 46
`BUILT_UNVERIFIED` naming the capture sheet and test behind each row, 288 `NOT_STARTED` - so the settings, first-run and
notification rows are no longer behind the code. `PARITY-GAP-AUDIT.md` carries the dated re-audit with the evidence for each
item, and the list of what the Settings panes still lack.

## Visual parity

Not measured. The reference baselines exist (736 PNG in `docs/snapshots/`, 710 of them in `suite/` at 1x and 2x). The earlier attempt measured 87.8 to 99.7 percent per screen with a pixel harness whose caveats are recorded in `EXISTING-GAPS.md` G-29.

## Next phase

Phase 1: the native solution foundation, on the owner's word. Nothing starts before he has read this report, per his instruction of 19 December 2026.

---

# Phase 1, backend half: the native solution foundation

## Phase

Phase 1: native application foundation. Backend half only. The design system, the tray and the screens are the frontend's
and are not touched here.

## Objective

A native Windows executable that builds and launches with no browser dependency, with the foundations a long-running app
needs: single instance, structured logging, crash recovery, configuration and the local data directories, plus the
bridge that implements the published contract behind the interface.

## Implementation completed

- Eleven projects, in the layout the prompt names: `Cadence.App`, `Cadence.CoreBridge`, `Cadence.Platform`,
  `Cadence.Security`, `Cadence.Diagnostics`, `Cadence.Collectors`, `Cadence.Presence`, `Cadence.Tests`,
  `Cadence.UITests`, `Cadence.Installer`, and the solution `Cadence.Windows.slnx`. `Cadence.Contracts` is the
  frontend's and is consumed, not copied.
- **The bridge**: `ICadenceBridge` implemented in full, 50 calls, over a named pipe carrying JSON-RPC 2.0, one object per
  line. Cancellation by request id, the contract's two timeouts, the eight error kinds mapped from the core's own
  spelling, and a change stream that coalesces to ten a second and always delivers the last event.
- **The shell**: WinUI 3, no WebView and no browser control of any kind. Startup order is folders, log, crash reporter,
  settings, single-instance guard, bridge, window. A second launch signals the running app and exits.
- **The store's folders**: the same seven subfolders the macOS app uses, under `%LOCALAPPDATA%\Cadence`, created
  owner-only with inheritance switched off, and every rule read back rather than assumed.
- **Configuration**: `config.json` in exactly the macOS shape, because the Mac's validator rejects an unknown key.
  Windows-only settings live in a separate `windows.json`, so the Mac never sees a key it does not know. Writes are
  atomic, validated the way the Mac validates, and keep every key this build does not understand.
- **Logging and crash recovery**: one line per record, rotation at 1 MB with five kept, credentials redacted before they
  reach disk, and a crash report beside the log naming the build, the machine and the last thing the app was doing.
- **Collector approval groundwork**: the digest a person approves, over the collector's name, its argv and its
  environment keys, with a shell refused and a relative path refused before anything can run.
- **Presence groundwork**: the Windows idle reading and the Mac's two thresholds, so Phase 6 starts from the same rules.
- **CI**: `.github/workflows/windows-build.yml`, two jobs on `windows-latest`, actions pinned to commit SHAs. The first
  job builds and tests the portable projects and the contracts; the second builds the shell for x64, fails if any
  WebView file is shipped beside it, and runs the tests about the built binary.

## Files created

```
Cadence.Windows.slnx
Cadence.CoreBridge/   BridgeOptions.cs  Wire.cs  PipeTransport.cs  CoreBridge.cs  ChangeStream.cs
Cadence.Platform/     AppIdentity.cs  DataFolders.cs  AtomicFile.cs  ConfigStore.cs  WindowsSettings.cs
                      SingleInstance.cs  StartupTask.cs  Hotkeys.cs
Cadence.Security/     AclResult.cs  OwnerOnlyAcl.cs  PipeAcl.cs
Cadence.Diagnostics/  RollingFileLogger.cs  CadenceLoggerProvider.cs  CrashReporter.cs
Cadence.Collectors/   CollectorApproval.cs
Cadence.Presence/     IdleClock.cs
Cadence.App/          Cadence.App.csproj  app.manifest  App.xaml  App.xaml.cs  Shell.cs
                      MainWindow.xaml  MainWindow.xaml.cs
Cadence.Tests/        Cadence.Tests.csproj  TestHome.cs  FakeCore.cs  FolderTests.cs  ConfigTests.cs
                      LoggingTests.cs  CrashTests.cs  HotkeyTests.cs  BridgeTests.cs  WireTests.cs
                      InstanceAndTaskTests.cs  CollectorTests.cs  PresenceTests.cs
Cadence.UITests/      Cadence.UITests.csproj  NoBrowserTests.cs
Cadence.Installer/    README.md
.github/workflows/windows-build.yml
```

## Files modified

`docs/native-windows/DEVELOPMENT-STATUS.md` (this section). No file owned by the frontend was changed, and no file in
either reference repository was touched.

## Tests executed

`dotnet test Cadence.Tests/Cadence.Tests.csproj` on .NET SDK 10.0.405, Linux x64. The same command runs on the
`windows-latest` runner in `windows-build.yml`.

The bridge tests use a real named pipe and a real line protocol: a test double stands in for the core, and every call
goes over the wire and comes back as the contract's own types.

## Passed tests

81 of 81, twice in a row, 0 skipped. By area: folders and their access rules 4, configuration 8, logging and redaction 9,
crash reports 2, hotkeys 9, the bridge 11, the wire format 6, single instance and the startup task 5, collector approval
11, presence arithmetic 6, plus the theory cases. The contract's own 10 tests run in the same workflow.

## Failed tests

None in the final run. Four failed on the way and were fixed rather than deleted: a folder count that forgot the crash
folder, a shell-path check that assumed Windows separators, a record comparison that compared arrays by reference, and a
connection race where two calls opening the pipe at once made the second report a core that was in fact running. That
last one was a real defect in the transport and is now a regression test.

## Skipped tests and reasons

None. Nothing is skipped on any platform: the access-rule and Task Scheduler tests assert the unsupported-platform answer
on Linux and the real behaviour on Windows, rather than being skipped off Windows.

## Runtime verification evidence

- `dotnet test` on .NET 10.0.405 (Linux x64): 81 passed, 0 failed, 0 skipped, twice.
- `dotnet restore` of the shell project succeeds against the real packages: `Microsoft.WindowsAppSDK` 2.7.2,
  `Microsoft.Windows.SDK.BuildTools` 10.0.28000.3231, `Microsoft.Extensions.*` 11.0.1.
- The shell cannot be compiled off Windows, and now there is a concrete reason rather than a guess: the WinUI XAML
  compiler is a Windows executable and fails with `Exec format error` under Linux
  (`microsoft.windowsappsdk.winui/2.7.2/.../net472/XamlCompiler.exe`). The first compile and the first launch are
  therefore on the runner, and nothing here is claimed as built until that run is green.

## Remaining gaps

- No green runner yet. The workflow is written but has not run, so the shell is `IMPLEMENTED` at best and no call is
  `VERIFIED`. The first push must be read for its run id before anything in this phase is called built.
- The core's side of the bridge does not exist yet: the Swift `cadence bridge` command is Phase 2. Until it does, the
  shell reports "Cadence is not running" honestly and the bridge tests use the test double.
- The window is the Phase 1 shell, not a screen: it shows what the app found on this machine and nothing else.
- Tray, hotkey registration on a real window, session events, the presence pipeline, collectors, proof, isolation and
  packaging are Phase 4, 6, 7, 8, 9 and 12, in that order.
- `Cadence.UI`, `Cadence.DesignSystem` and `Cadence.ViewModels` are the frontend's and are not in this solution yet.

## Functional parity

1 of 98 feature rows has code behind it (F-067, single instance), and 1 more is partly served (F-012, the data folders).
Neither is `VERIFIED`. The rest remain `NOT_STARTED`.

## Visual parity

Not measured, and not started: the shell is deliberately plain, because every screen belongs to the design system the
frontend is building.

## Next phase

Phase 2: the Swift core behind this bridge, the typed contracts proven against a real core rather than a test double, and
the cross-platform comparison that makes "equivalent results" a fact: the same scripted sequence producing identical
ledger hashes on macOS and Windows.

---

# Phase 1, second pass: the five failures the runner reported

## Phase

Phase 1, still. The shell is not called built until the `windows-latest` runner is green, so this pass fixes what the
runner found and does not start Phase 2.

## What the runner reported

Run `50503364187` on `4ad5527`, job "Portable projects and their tests", step "Run the shell's tests": 81 tests,
76 passed, 5 failed. The job's log needs repository admin to download, so the failing names were read for me from the
log and are quoted here as they arrived.

1. `CollectorTests.AShellIsRefusedBecauseItCouldGrowPastWhatWasApproved`, three cases (`/usr/bin/pwsh.exe`, `/bin/sh`,
   `/bin/bash`): the refusal said "the executable must be an absolute path" and the test expected the word "shell".
2. `CollectorTests.AnOrdinaryCommandIsAccepted`: `Assert.Null` failed with the same refusal, because `/usr/bin/gh` is not
   an absolute path on Windows.
3. `CrashTests.ACrashWritesAReportBesideTheLogAndSaysWhatHappened`: `System.IO.IOException`, the log file in use by
   another process while the test read it.

The job "The native shell" never ran: it needs the portable job, so the shell has not been compiled once yet.

## The second run

Run `50545280634` on `d9d4e27`: 83 of 84 passed. The log handle, the borrowed paths and `AnOrdinaryCommandIsAccepted`
were green. One left, verbatim from the job summary:

```
FAILED: Cadence.Tests.CollectorTests.AShellIsRefusedBecauseItCouldGrowPastWhatWasApproved(executable: "C:\\Program Files\\Git\\bin\\bash.exe") :: Assert.NotNull() Failure: Value is null
```

That was a real gap in the product, not in the test data: the shell list held `bash` and not `bash.exe`, so the most
common Windows bash there is walked past both rules. The name is compared without its extension now (D-11), and the
Windows shell paths are a test of their own that runs on both platforms, so the same gap fails here before it reaches
the runner.

## Implementation completed

- **The collector rules are asked in a fixed order** (`Cadence.Collectors/CollectorApproval.cs`): line break, then null
  characters, then the shell rule, then the absolute-path rule. A shell is now refused as a shell on either platform, so
  a Windows reader of `/bin/sh` is told the real reason instead of "not an absolute path". A POSIX path is still refused
  on Windows, by the path rule, because it could not be started there.
- **The collector tests build their data for the platform under test** (`Cadence.Tests/CollectorTests.cs`): absolute
  paths, shell paths and an ordinary command come from `OperatingSystem.IsWindows()`. Cases added: a Windows shell path
  is refused wherever it is seen, a path that is absolute on another platform is not accepted here, and a name that
  merely contains a shell name is not a shell.
- **The shell rule compares the executable's name without its extension** (`Cadence.Collectors/CollectorApproval.cs`).
  This is D-11, and it is what run `50545280634` found: `bash.exe` was not in the list, because only the Unix spelling
  was. Seven absolute Windows shell paths are now a test that runs on both platforms.
- **The log is opened for each record and closed again** (`Cadence.Diagnostics/RollingFileLogger.cs`): append, write,
  flush, close, with every share mode allowed. This is D-07. Two tests are added: the log can be read while the app is
  still writing it, and two loggers on the same path both land.
- **The shell answers `--diagnostics <path>` before it opens a window** (`Cadence.App/App.xaml.cs`,
  `Cadence.App/Shell.cs`): it runs `Shell.Start`, writes the diagnostics text atomically and exits 0, or exits 1 with the
  failure in the file. This is D-08, and it is what lets the runner prove the startup chain without a person in front of
  the screen.
- **The shell no longer declares `async void OnLaunched` with nothing to await** (`Cadence.App/App.xaml.cs`). That is
  CS1998, a warning this project escalates to an error, so the app job would have failed on it even with the tests green.
- **The WebView2 loader the Windows App SDK carries is dropped from the output** (`build/NoBrowserPayload.targets`,
  imported by `Cadence.App` and `Cadence.UITests`). This is D-09: the file arrives as a framework asset whether or not a
  browser control is used, and the shipped folder must have none.
- **The test double's method list is a snapshot taken under its own lock** (`Cadence.Tests/FakeCore.cs`). A test that
  enumerated the live list raced the pipe server thread and failed with "Collection was modified" once the suite grew.
- **The workflow's second job now proves three things** (`.github/workflows/windows-build.yml`): the shell compiles for
  x64, it builds itself and reports its state through `--diagnostics` with the store's folders owner-only, and it opens a
  window and stays up for two minutes, with the log and any crash report kept as an artifact.

## Tests executed

`dotnet test Cadence.Tests/Cadence.Tests.csproj -c Release` on .NET SDK 10.0.405, Linux x64, three times in a row; and
`dotnet test Cadence.Contracts.Tests/Cadence.Contracts.Tests.csproj` once.

## Passed tests

84 of 84 in `Cadence.Tests`, three runs, 0 failed, 0 skipped (81 before this pass, plus the two log tests, the split of
the relative-path theory and the two new collector cases). 10 of 10 in `Cadence.Contracts.Tests`. After D-11, 85 of 85,
one run, 0 failed, 0 skipped.

## Failed tests

None in the final local run. Two failed on the way and both were fixed rather than weakened: an assertion of mine that
expected the path rule to answer for an empty executable, and `BridgeTests.CancellingByIdEndsTheCallAndTellsTheCore`,
which exposed a real race in the test double's method list.

## Skipped tests and reasons

None, on any platform.

## Runtime verification evidence

- Local, after the change: 84 passed, 0 failed, 0 skipped, three consecutive runs; the contract's 10 passed.
- The five failures above are Windows-only differences that the local suite cannot see. They are fixed by removing the
  conditions that caused them (no held file handle, no borrowed Unix paths, no rule order that hides the real reason),
  not by branching on the platform in the product.
- Not yet verified, and not claimed: that the shell compiles, that it starts, and that the window appears. Those are the
  three checks the second job now makes, and the run id that says so has not come back yet.

## Remaining gaps

- No green runner yet on this branch. Everything in the list above is `IMPLEMENTED`; none of it is `VERIFIED`.
- The window launch check assumes a runner session that can create a window. If `windows-latest` cannot, the step fails
  with the log attached rather than passing quietly, and the fallback is the `--diagnostics` step, which does not need a
  desktop.
- The core's side of the bridge is still Phase 2; the shell still reports "Cadence is not running" honestly.

## Next phase

Phase 2, on a green runner: the Swift core behind the bridge, proven against a real core rather than a test double.

---

# Phase 1 verified

Run `50547089177` on `7d62a79`: both jobs green, every step in them green.

| Job | Steps that matter | Result |
|---|---|---|
| Portable projects and their tests | build, the shell's 88 tests, the contract's 10 tests | success |
| The native shell | build for x64, no browser payload, builds itself and shows its window, starts normally and leaves a log | success |

Runtime evidence, read from the run's annotations rather than from a document:

```
notice | 2026-12-19T22:22:36.447Z info cadence.shell: Cadence starting; store at C:\Users\runneradmin\AppData\Local\Cadence
notice | handle 0x201CC, title 'Cadence'
notice | window: hwnd=0x3008C visible=True title="Cadence"
```

The first line is the app's own log, written by the startup chain. The second is what Windows reported for the launched
process. The third is the app's own report from `--diagnostics --window`: a real handle and a window that became
visible. The store's folders were owner-only, checked in the same run (`store access: Applied`), and no WebView file was
shipped beside the shell.

What this settles: the shell compiles on Windows, starts, builds its store, log, settings, single-instance guard and
bridge, shows its window and stays up. Phase 1 is `VERIFIED` for those, not `IMPLEMENTED`.

What it does not settle: the core behind the bridge still does not exist in this repository, so every contract call
still ends in "Cadence is not running". That is Phase 2, which has started: the Swift package is in `core/` and builds
here.
