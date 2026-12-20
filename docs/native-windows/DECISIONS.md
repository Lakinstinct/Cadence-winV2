# Decisions

One page per decision that changes how the Windows build is made. Each names what was decided, why, the evidence it rests
on, and what it constrains later. Append only: a decision that is superseded gets a new entry that says so, and the old
one stays so the reasoning survives.

Owners: backend (core, database, presence, collectors, proof, security, installer) and frontend (design system, tray,
screens, contracts). Where a decision spans both, the entry says which half implements it.

| ID | Decision | Date | State |
|---|---|---|---|
| D-01 | The contract carries whole objects computed in Swift, not raw rows | 19 Dec 2026 | Settled |
| D-02 | The AppContainer is prototyped before the architecture depends on it | 19 Dec 2026 | Settled, unproven until Phase 9 |
| D-03 | Every skipped Windows test gets a twin; none is accepted as a platform difference | 19 Dec 2026 | Settled |
| D-04 | Four Windows-only commands are kept, six are dropped, `parse` is a bridge call only | 19 Dec 2026 | Settled |
| D-05 | `config.json` keeps the macOS shape exactly; Windows-only settings live in `windows.json` | 19 Dec 2026 | Settled, implemented in Phase 1 |
| D-06 | Visual parity means replicating the Mac, with the closest mechanism where a Mac API does not exist | 19 Dec 2026 | Settled |
| D-07 | The log is opened for each record and closed again, never held open | 20 Dec 2026 | Settled, implemented |
| D-08 | The shell answers `--diagnostics <path>` before it opens a window | 20 Dec 2026 | Settled, implemented |
| D-09 | The WebView2 loader the Windows App SDK carries is dropped from the output | 20 Dec 2026 | Settled, implemented |
| D-10 | Test data is built for the platform under test; the collector rules are asked in a fixed order | 20 Dec 2026 | Settled, implemented |
| D-11 | The shell rule compares the executable's name without its extension | 20 Dec 2026 | Settled, implemented |
| D-12 | Windows ships unpackaged (NSIS per-user) for 1.0; MSIX is a follow-on that waits on proven isolation | 20 Dec 2026 | Settled for 1.0, revisited when S-01 can be proven |

## D-01 The contract carries whole objects computed in Swift

**Decided.** `Cadence.Contracts` carries the day state with its 23-state story, the panel facts and the nine insight
chapters, computed once in the core and handed to the interface. The C# layer renders what it receives rather than
recomputing it from raw rows.

**Why.** The rules behind those objects already exist once, in `CadenceCore/Day/DayStory.swift`,
`CadenceCore/Journal/Rhythm.swift` and `CadenceCore/Findings/Findings.swift`, with 1,167 tests behind them. A second
implementation in C# is the only way the two interfaces could disagree about the same database.

**Evidence.** The earlier port had already moved the UI-agnostic half of the Mac's interface into `CadenceLogic`
(41 files, 5,720 lines, 188 tests) because it kept getting out of step with the SwiftUI half.

**Constrains.** The bridge methods return typed objects, never table rows; `GetDayAsync` carries context and
`GetDayStateAsync` does not (D-01's follow-up in the contract cut).

## D-02 The AppContainer is prototyped before the architecture depends on it

**Decided.** Phase 9 starts with a packaged WinUI 3 app in an AppContainer and a real connection attempt. If the UI
framework will not run there, the product ships full trust with an outbound firewall rule, no network code in either
process, and collectors in a separate process, and the About pane names the mechanism in use.

**Why.** The product's first promise is that nothing leaves the machine. On macOS the OS enforces it through a sandbox
with no network entitlement. WinUI 3 and the Windows App SDK are documented as full trust, and AppContainer is not a
documented host for them, so the guarantee has to be tested rather than assumed.

**Evidence.** `App/Cadence.entitlements` and `tools/check_entitlements.sh` on the Mac side; the earlier port proved an
AppContainer blocks a test app's connection but never ran the real UI inside one.

**Constrains.** No status file may say "network calls by this app: none" until the packaged build has been shown failing
a connection, with the method recorded. The About pane reports the mechanism, not a slogan.

## D-03 Every skipped Windows test gets a twin

**Decided.** The tests the earlier port skipped on Windows are replaced with twins that assert the same intent with
Windows mechanisms: an access control list instead of a POSIX mode, a Task Scheduler XML instead of a launchd plist, a
Python child instead of a POSIX tool, a Job Object instead of a process group. None is accepted as a platform difference.

**Why.** Seven of the skips are the access-control checks that make the security claim real, and ten are the
process-tree and timeout behaviour a native Windows app depends on. Accepting them would leave the platform's weakest
points untested.

**Evidence.** `docs/WINDOWS-SKIPPED-TESTS.md` in `lakshanir8/Cadence-win`: 33 enumerated with a reason each, 27 reported
after the port's own replacement rounds, without saying which six went. The figure to quote is 27 reported against 33
enumerated.

**Constrains.** `TEST-MATRIX.md` lists every one with its twin. A test may be absent because its subject is absent, never
because the platform is inconvenient.

## D-04 Four Windows-only commands are kept, six are dropped

**Decided.** Keep `mark` (the tray needs it), `presence import-spool`, `setup startup-task` and `secret` (Credential
Manager). Drop `plan edit`, `plan move`, `entry edit`, `day note` and `collect watch`, because each one forks the command
and event surface the two platforms share. `parse` survives only as a bridge method, since the capture bar needs it.

**Why.** The command line and the MCP server are the compatibility contract with the macOS app. A Windows-only command
that writes ledger events the Mac does not know how to produce breaks the cross-platform story for a convenience the
interface already offers.

**Evidence.** The port's `Sources/cadence/` adds ten command names the Mac does not have.

**Constrains.** Phase 2's CLI parity table lists the Mac's 56 names and the four additions, and nothing else.

## D-05 `config.json` keeps the macOS shape exactly; Windows-only settings live in `windows.json`

**Decided.** The Windows build reads and writes `config.json` in exactly the shape the macOS app writes and validates.
Settings that exist only on Windows (the three shortcuts, the font choice, the isolation mode, the last version) go in
`windows.json` beside it. A patch keeps every key this build does not understand, so a config written by a newer Mac
survives.

**Why.** The Mac's validator rejects an unknown key: `CadenceCore/Config/ConfigValidation.swift` fails with
"unknown key" for anything not in its allowed set. Adding a `hotkeys` object to `config.json` would make the Mac refuse
the file, which would turn a Windows convenience into a macOS outage.

**Evidence.** `ConfigValidation.swift` lines 13 to 14, and the allowed-key check it runs on every object. Found while
writing the Phase 1 config store, and confirmed before implementing rather than after.

**Constrains.** No Windows setting may ever be added to `config.json`. A future setting that both platforms need belongs
in the Mac's own schema first, in the shared Swift core, with a migration, not in a Windows-only key.

## D-06 Visual parity means replicating the Mac

**Decided.** Where a Mac mechanism has no Windows equivalent, the build finds the closest mechanism and states the
difference as a measured number, rather than substituting a native Windows convention. Specifically: the Mac's faces are
used when they are installed, under the user's own licence, with a bundled open rounded fallback and a font setting; the
27 glyphs are redrawn as original filled vectors from the Mac's rendered shapes; the app keeps the Mac's high-contrast
behaviour rather than letting Windows contrast themes replace the colour worlds; the tray mark animates in the tray at a
frame rate measured on the target machine; haptics become sound plus a visual pulse; glass becomes Acrylic or Mica plus
a specular gradient, with the refraction band measured on its own.

**Why.** The owner's instruction: replicate the Mac at 100 percent parity, do not invent, and find an alternative rather
than say something cannot be done.

**Evidence.** `docs/native-windows/REPORT-PHASE-0.md` section 4, which lists each Mac mechanism, its Windows
replacement, the difference that remains and how it is measured.

**Constrains.** Two licensing facts are part of it: SF Pro and SF Pro Rounded are detected and used when present, never
shipped inside the app, and the glyphs are drawn from the Mac's rendered output, not extracted from the symbol font.
High contrast diverging from Windows system behaviour is a real accessibility trade and must be stated in Settings and in
the known limitations.

## D-07 The log is opened for each record and closed again, never held open

**Decided.** `RollingFileLogger` opens `cadence.log` for append, writes one record, flushes and closes. It does not keep
a writer handle between records, and every share mode is allowed while the handle is open.

**Why.** On Windows a process that holds a file open for writing blocks an ordinary reader, so `File.ReadAllText`,
`type` and PowerShell's `Get-Content` all fail with "the file is in use by another process" while the app runs. The
runner proved it: `CrashTests.ACrashWritesAReportBesideTheLogAndSaysWhatHappened` reads the log to check the crash line,
and it failed on Windows only. The same code passes on Linux, because Linux does not enforce share modes, which is
exactly why a Windows-only difference has to be designed for rather than tested for.

**Evidence.** Run `50503364187`, job "Portable projects and their tests", step "Run the shell's tests": 5 failures, one of
them that `System.IO.IOException` on the log path. Local rerun on .NET 10.0.405 after the change: 84 passed, 0 failed,
three times in a row.

**Constrains.** A log nobody can read while the app is running is not a log, so no component may reintroduce a held
writer handle. Two loggers on the same path are supported, and there is a test for it. The byte counter behind rotation
belongs to one instance, which is a rotation trigger rather than a correctness problem, because the single-instance
guard means one process writes this file.

## D-08 The shell answers `--diagnostics <path>` before it opens a window

**Decided.** `Cadence.exe --diagnostics <path>` runs the real startup chain (folders and their access rule, log, crash
reporter, settings, single-instance guard, bridge), writes the same text the "Copy diagnostics" button copies, and exits
0. A startup failure exits 1, with the reason in the file.

**Why.** Two needs, one mechanism: a support message needs the facts, and a build has to be checked on a machine nobody
can sit in front of. The alternative was a CI step that launches a window and hopes, which proves less and is harder to
read when it fails.

**Evidence.** Implemented in `Cadence.App/App.xaml.cs` and `Cadence.App/Shell.cs`. The workflow step "The shell builds
itself and says what it found" asserts the exit code, `store exists: True` and `store access: Applied` or
`AlreadyCorrect`. Awaiting a runner result.

**Constrains.** The switch must never grow a separate startup path: it calls `Shell.Start`, the same call the window path
makes, or it stops being evidence. The report is written through `AtomicFile`, so a reader never sees half of one.

## D-09 The WebView2 loader the Windows App SDK carries is dropped from the output

**Decided.** The shell's output folder contains no file with "WebView" in its name. `build/NoBrowserPayload.targets`,
imported by `Cadence.App` and `Cadence.UITests`, drops the WebView2 assets before they are copied and deletes any that
still arrive after the build, naming them in the build log.

**Why.** The prompt's first rule is that no browser control ships. The Windows App SDK carries `WebView2Loader.dll` as a
native asset through `Microsoft.Web.WebView2` 1.0.3719.77, and it lands in the output folder whether or not a single
WebView2 type is used. Shipping it would mean the delivered folder contains a browser binary the shell never touches,
and both the CI check and the UI test assert that it is not there.

**Evidence.** The package layout on the build machine: `microsoft.web.webview2/1.0.3719.77/runtimes/win-x64/native/
WebView2Loader.dll`, pulled in by `Microsoft.WindowsAppSDK` 2.7.2. The checks are the workflow step "The shell carries no
browser control" and `NoBrowserTests.NoBrowserRuntimeIsShippedBesideTheApp`; the launch step proves the shell starts and
shows its window without the file.

**Constrains.** If a future WinUI version needs the loader for something the shell does use, the launch step will fail and
the file comes back with the reason recorded here. Nothing else may re-add a browser payload: a WebView2 folder, a
Chromium runtime or a CEF assembly fails the same two checks.

## D-10 Test data is built for the platform under test, and the collector rules are asked in a fixed order

**Decided.** Two changes, one cause. First, `CollectorTests` builds its paths from the platform it is running on
(`/usr/bin/gh` on Linux, `C:\Program Files\GitHub CLI\gh.exe` on Windows) instead of borrowing Unix paths everywhere.
Second, `CollectorApproval.Validate` asks the shell rule before the absolute-path rule.

**Why.** Four of the runner's five failures were the same mistake: a POSIX path is not absolute on Windows, so the path
rule answered first and the tests named for the shell rule failed with "must be an absolute path". The product was right
and the data was wrong. Asking the shell rule first fixes the other half of it: a shell is refused as a shell wherever it
is seen, so the reason a person reads names the real risk, and `/bin/sh` on Windows no longer answers "not an absolute
path" when the command was refused for being a shell.

**Evidence.** Run `50503364187`, the same step: `AShellIsRefusedBecauseItCouldGrowPastWhatWasApproved` for
`/usr/bin/pwsh.exe`, `/bin/sh` and `/bin/bash`, and `AnOrdinaryCommandIsAccepted` with the refusal "the executable must
be an absolute path, so a changed PATH cannot swap it". Local rerun after the change: 84 passed, 0 failed.

**Constrains.** No test may name a path, a separator or a drive letter that only one platform has, and a rule that is
true on both platforms is asserted on both. Where a test genuinely needs platform behaviour it branches on
`OperatingSystem.IsWindows()` and asserts both branches, rather than being skipped off Windows.

## D-11 The shell rule compares the executable's name without its extension

**Decided.** `CollectorApproval.LooksLikeShell` takes the path's last segment, lowercases it, removes a trailing `.exe`,
and then compares it against the shell names. The list is `sh`, `bash`, `zsh`, `dash`, `ksh`, `fish`, `csh`, `tcsh`,
`cmd`, `powershell`, `pwsh` and `wsl`, which covers what both platforms ship and what a developer commonly has.

**Why.** D-10 put the shell rule first, and the next run found the rule itself was incomplete: the list held `bash` but
not `bash.exe`, so `C:\Program Files\Git\bin\bash.exe` passed the shell rule, passed the path rule because it is
absolute on Windows, and was accepted as a runnable collector. An extension is not part of a program's name, and
comparing the name with it was the mistake.

**Evidence.** Run `50545280634`, job summary, verbatim: `FAILED:
Cadence.Tests.CollectorTests.AShellIsRefusedBecauseItCouldGrowPastWhatWasApproved(executable: "C:\\Program Files\\Git\\bin\\bash.exe")
:: Assert.NotNull() Failure: Value is null`. That run was otherwise green: 83 of 84, with the log handle, the borrowed
paths and `AnOrdinaryCommandIsAccepted` all passing. After the change, the Windows shell paths are a test in their own
right, run on both platforms: seven absolute Windows shell paths must each be refused as a shell, and
`C:\tools\shellcheck.exe` must not be. Local rerun: 85 passed, 0 failed.

**Constrains.** The comparison stays on the whole name, never a substring: a program called `shellcheck.exe` is not a
shell. A new shell is added to the list by name, without an extension, and gets a case in the test that runs everywhere.

## D-12 Windows ships unpackaged for 1.0; MSIX waits on proven isolation

**Decided.** Cadence for Windows is distributed as the per-user NSIS installer described in `Cadence.Installer`, with the
shell built `WindowsPackageType=None` and `WindowsAppSDKSelfContained=true`. An MSIX package is not built for 1.0. The
question is revisited when Phase 9's S-01 - a packaged build shown failing a network connection, with the method recorded -
can actually be run, and the decision then is made on that result rather than on the packaging fashion.

**Why.** Packaging buys isolation, and today it would buy none that can be claimed:

- The core is a separate process that the shell starts. It runs full trust whether the shell is packaged or not, so the
  half of the product that could reach the network is unaffected by packaging the shell.
- `SECURITY-MODEL.md` records that AppContainer is not a documented WinUI 3 host, so "packaged" would in practice mean
  packaged full trust: identity, a clean install and uninstall, and no isolation to show for it.
- S-01 has never run. Without it, a package would let the product *look* isolated while every status file would still have
  to say "network isolation: not verified", which is worse than not shipping the package.
- MSIX installation requires a signature. Item 18 is blocked on a certificate, so an MSIX today would be an artifact
  nobody could install without changing their machine's sideloading policy.
- The unpackaged path is proven end to end, repeatedly, in CI: build, silent install, the installed shell's own
  `--diagnostics`, uninstall, and an upgrade and rollback with the store surviving (`README.md`, runs `50600787732` and
  `50611533576`). MSIX has none of that evidence and would be new, unproven work in the last mile.

**Evidence.** `docs/native-windows/SECURITY-MODEL.md` section 4 (AppContainer is not a documented WinUI 3 host) and section
5 (S-01 NOT_STARTED); `Cadence.App/Cadence.App.csproj` (`WindowsPackageType=None`, `WindowsAppSDKSelfContained=true`); the
installer runs named above.

**Constrains.** The NSIS script stays the shipping path and keeps working when a package is added later - it is not
replaced by one. No document, pane or report may describe the app as sandboxed, containerised or network-isolated while
S-01 is unproven. The revisit has one trigger: S-01 becomes runnable, or distribution through the Store becomes a
requirement. Either one starts a new entry, and this one stays.
