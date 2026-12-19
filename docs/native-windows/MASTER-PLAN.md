# Cadence Native Windows: master plan

Phase 0 output. Written from the two reference repositories, read in full, on 19 December 2026.

| Source | Repository | Commit read |
|---|---|---|
| macOS reference (source of truth) | `ashwingopalsamy/Cadence`, default branch `main` | `git clone --depth 1`, branch head as pushed 2026-11-03T13:49Z |
| Earlier Windows attempt | `lakshanir8/Cadence-win`, default branch `main` | `git clone --depth 1`, head `f6923f3` ("Merge ws/win-app-realworld: windows-realworld-ci workflow") |
| Target | `Lakinstinct/cadence-windows`, branch `core` | created for this build; nothing on `main` yet |

Every number below was measured from the clone with `find`, `wc`, `grep` and `git`; none is an estimate. Where the specification (`docs/SPEC.md`) and the code disagree, this plan cites the code and records the divergence in `EXISTING-GAPS.md`.

## 1. What the macOS app actually is

### 1.1 Size, measured

| Measure | Value |
|---|---|
| Swift files in the repository | 437 |
| Swift files under `Sources/` | 283 |
| Swift files under `Tests/` | 154 |
| Lines under `Sources/` | 49,686 |
| Lines under `Tests/` | 32,611 |
| `@Test` declarations (Swift Testing) | 1,730: Core 950, UI 563, CLI 109, MCP 107, Ingest 1 |
| `XCTSkip` in the macOS test suite | 0 |
| `TODO` / `FIXME` in `Sources/` | 0 |
| Schema migrations | 1 (`Schema.v1`, `PRAGMA user_version` 0 to 1) |

### 1.2 Modules

| SwiftPM target | Files | Lines | Platform | What it holds |
|---|---|---|---|---|
| `CadenceCore` | 101 | 18,645 | macOS and Linux | Model, store, ledger, canonical JSON, projections, parser, ticket classifier, presence engine, day states, streaks, insights, findings, proof export and verify, config, backups, spool, demo seed |
| `CadenceUI` | 123 | 24,456 | macOS only | Every SwiftUI view, chart, sheet, panel, token table and the Tempo renderer |
| `CadenceApp` | 16 | 2,141 | macOS only | `NSStatusItem`, panels, hotkeys, login item, notifications, presence adapter, sounds, window controllers |
| `cadence` (CLI) | 24 | 2,032 | macOS and Linux | 56 declared command names, hooks, collector entry points, MCP entry point |
| `CadenceMCP` | 7 | 1,644 | macOS and Linux | JSON-RPC 2.0 over stdio, 9 tools, 2 resources, 3 prompts, both protocol revisions |
| `CadenceTokenSheet` | 11 | 759 | macOS only | Standalone sheet hosts used by the snapshot suite |
| `CadenceIngest` | 1 | 9 | macOS and Linux | **Stub**: two format-name constants. The real ingest code lives in `CadenceCore/Ingest`. |

### 1.3 Behaviour the Windows build must reproduce

These are counted from the code, not from prose:

| Thing | Count | Where it is defined |
|---|---|---|
| Day states (one pure function picks one) | 23 | `CadenceCore/Day/DayStory.swift` `DayStory.State` |
| Menu-bar mark states | 24 (23 day states + discreet) | `CadenceUI/Mark/MarkSpecimen.swift` |
| Entry kinds | 20 | `CadenceCore/Model/EntryKind.swift` |
| Work families | 7 (delivery, review, initiative, ownership, leadership, ai, presence) | `CadenceCore/Model/EntryKind.swift` |
| Ledger event types | 20 | `CadenceCore/Ledger/EventPayload.swift` `allTypes` |
| SQLite tables | 7 (events, days, entries, plan_tasks, presence_spans, genai_sessions, genai_usage) plus `meta` | `CadenceCore/Store/Schema.swift` |
| Settings panes | 8 (General, Reminders, Capture, Sources, Tickets, Privacy, Data, About) | `CadenceUI/Settings/SettingsRows.swift` |
| First-run steps | 6 | `CadenceUI/FirstRun/FirstRunView.swift` |
| Insights chapters | 9 (Plan, Streak, Consistency, Delivery, Reviews, Beyond the plan, Slipped, Day shape, AI) | `CadenceUI/Insights/InsightsModel.swift` |
| Recap frames | 5 plus month, cycle and "since my last 1:1" | `CadenceUI/Recap/Recap.swift` |
| SwiftUI views | 173 `struct … : View` | counted across `CadenceUI` |
| MCP tools | 9 | `CadenceMCP/CadenceTools.swift` |
| MCP resources / prompts | 2 / 3 | `CadenceMCP/CadenceResources.swift`, `CadencePrompts.swift` |
| Built-in collectors | 2 (GitHub, Claude Code transcripts) | `CadenceCore/Collectors/` |
| Envelope record types | 4 (`item`, `genai.usage`, `presence.span`, `leave`) | `CadenceCore/Ingest/Envelope.swift` |
| Proof fixtures | 25 (2 valid, 23 tampered) | `Tests/Vectors/proofs/` |
| Canonical JSON vectors | 335 lines | `Tests/Vectors/c14n.json` |
| Snapshots in the repo | 736 PNG | `docs/snapshots/` |

## 2. Target architecture for Windows

The prompt's stack table asks for WinUI 3, C#, .NET 10 LTS, SQLite, Windows App SDK, Win2D, Credential Manager, MSIX or native installer, xUnit, and GitHub Actions Windows runners. It also says "Business logic: existing Swift core" and "Core communication: structured local IPC or native interoperability". Phase 2 selects between those two by measurement; Phase 0 commits to the shape that makes either possible.

```
+--------------------------------------+        +---------------------------------------+
| Cadence.App.exe  (WinUI 3, C#)       |        | cadence.exe  (Swift core, CLI, MCP)   |
| tray, panel, capture bar, window,    |  IPC   | CadenceCore + CadenceIngest +         |
| sheets, notifications, hotkeys,      |<------>| CadenceMCP + CLI. No network code.    |
| presence sampling, sound, updates    |  NDJSON| Every store rule, proof, parser       |
+------------------+-------------------+        +-------------------+-------------------+
                   |                                                |
                   +------------------+  one SQLite file  +---------+
                                      | cadence.db (WAL)  |
                                      +-------------------+
                                               ^
                                               | argv only, approved once, 60 s limit
                                    +----------+-----------+
                                    | collector commands    |
                                    | gh, curl, local files |
                                    +-----------------------+
```

Three decisions, each with the evidence behind it:

1. **The Swift core stays.** It is the only implementation of the ledger, canonical JSON, proof export and the 20 event types, and it is where 1,167 of the 1,730 tests live (Core 950, CLI 109, MCP 107, Ingest 1). Rewriting it in C# would put cross-platform proof compatibility (`cadence.proof/1`) at risk for no gain. It already builds on Windows: the earlier port proved `CadenceCore` and `cadence.exe` compile and run on `windows-latest` (runs 47418397095, 47464639107 recorded in `lakshanir8/Cadence-win` `docs/PARITY-CHECKLIST.md`).
2. **The UI is native WinUI 3 in C#, not a web shell.** The earlier attempt shipped a WebView2 shell (`windows-ui/`, React/TypeScript, 43 `.tsx` files) and the prompt forbids it. Nothing from `windows-ui/` or `web/` is carried over; their screenshots and the parity harness are used only as measurement references.
3. **IPC is a long-lived process speaking newline-delimited JSON-RPC 2.0 over a named pipe restricted to the current user, with a CLI fallback.** Reasons: the MCP server already implements JSON-RPC 2.0 with typed schemas (`CadenceMCP/`), the core is already multi-process safe (WAL, `BEGIN IMMEDIATE`, append-only triggers), and an out-of-process bridge keeps the UI alive across core restarts. A native-interop route (Swift `@_cdecl` into a C# P/Invoke surface) is evaluated in Phase 2 as the alternative; the bridge interface is defined so that swapping the transport does not change the contract.

### 2.1 Platform differences, and the Windows mechanism for each

His instruction is to replicate the Mac and find an alternative rather than refuse, so every row below is a mechanism to build, not a gap to accept. Each names the Mac mechanism, why a Windows twin is a different thing, the mechanism that replaces it, the difference that remains, and the risk. Every difference is measured in Phase 11 rather than asserted, and where it falls short it says by how much.

| macOS mechanism | Why a Windows twin is a different thing | Windows mechanism | Difference that remains | Risk |
|---|---|---|---|
| App Sandbox with no `network.client` entitlement | WinUI 3 and the Windows App SDK run full trust, and AppContainer packaging is not a documented supported host for WinUI 3 | Windows AppContainer, prototyped first; if it does not host the UI, an outbound firewall rule for the app package plus no network code plus collectors in a separate process | In a container the block is the OS's, as on the Mac; as a rule it is policy, and an administrator can change it. The About pane names the mechanism in use | R1, high |
| Darwin notification (`in.ashwingopalsamy.cadence.store-changed`) | No equivalent broadcast that crosses a package boundary | A change event over the local pipe, fed by `PRAGMA data_version` polling (250 ms while visible, 30 s idle) plus `ReadDirectoryChangesW` on the store folder | A change reaches the UI later than on the Mac; target 250 ms, measured | R2, low: the earlier port hit and fixed a WAL-visibility bug here |
| `NSStatusItem` menu-bar mark | No menu bar, and the shell owns the icon box, spacing, hover rectangle and overflow | Win32 notification area (`Shell_NotifyIcon`) with the mark drawn at 18 pt per state at the monitor's DPI, animated by replacing the icon per frame | The mark matches; the chrome around it is the shell's, and the animation frame rate is measured on the target machine | R3, medium: Explorer restart, DPI, multi-monitor |
| `SMAppService` login item and LaunchAgent | No launchd | `Task Scheduler` logon task, plus a task that watches `jobs\` | Registration and removal match; the trigger must be proven at a real sign-in | R4, low: proven in the earlier port (run 47471254278) |
| `CGEventSource.secondsSinceLastEventType` idle time | Different API, and no single "any input across sessions" figure | `GetLastInputInfo`, `WTSRegisterSessionNotification`, `WM_WTSSESSION_CHANGE`, `SystemEvents.PowerModeChanged`, `SystemEvents.SessionSwitch` | Idle semantics differ, so first and last activity are checked at lock and session boundaries | R5, medium |
| `pmset -g log` power-log backfill | No power log | `wevtutil`/EventLog query for Kernel-Power, Kernel-General 1074/6008, Kernel-Boot | Coverage depends on auditing settings; the count of recoverable spans is reported, not assumed | R6, medium |
| Liquid Glass, materials, `NSVisualEffectView` | Blur and tint exist, refraction does not | Acrylic or Mica plus a specular gradient across the 24 pt corner, the same padding and layout, and the opaque fallback under Reduce Transparency | Blur, tint, corner and layout match; refraction is the measured gap, reported on the glass regions alone | R7, medium |
| SF Pro, SF Pro Rounded, SF Symbols | Apple's licence does not permit bundling them in a Windows app | The Mac faces used when installed under the user's own licence, a bundled open rounded fallback with a font setting, and the 27 glyphs redrawn as original filled vectors from the Mac's rendered shapes | Zero with the Mac faces installed; with the fallback, glyph widths and the display numerals differ, measured per screen | R8, high for pixel parity |
| `NSHapticFeedbackManager` | Windows exposes no public haptic API to a desktop app | Sound plus a short visual pulse at the seal, timed to the sound | The tactile channel is the one sense not reproduced; recorded as a known limitation | R9, low |
| `AVAudioPlayer` + CAF files from `tools/make_sounds.swift` | The Windows audio stack does not read CAF | The same tones re-rendered as WAV by the repo's own generator, played through the Windows audio stack | None: same tones, same levels | R10, low |
| `UNUserNotificationCenter` with `UNTextInputNotificationAction` | Different notification stack, and no inline text input | `AppNotificationManager` (Windows App SDK) with categories as XML actions; the reply action opens the capture bar | The toast and its buttons match; the inline reply becomes a click into the capture bar, which is the Mac's own baseline after its spike S3 | R11, medium |
| Apple Intelligence / Foundation Models | No on-device model API | Deterministic parser only, exactly as macOS does after spike S7 failed | None: the Mac does not use a model either | none |
| Force-quit recovery, `SIGTERM` process trees | Different process model | Job Objects with `JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE` | Same intent, different mechanism; proven by the process-tree tests | R12, low |

## 3. Ownership split

| Area | Owner | Notes |
|---|---|---|
| Phases 1 to 12 (solution, core bridge, database, presence, collectors, proof, security, performance, installer, functional half of parity verification) | backend agent (this one) | This document's scope |
| Phases 3, 4, 5 (design system, tray, screens) | frontend agent | Coordinates through main |
| `Cadence.Contracts` (interfaces and DTOs the views bind to) | frontend agent | I implement `Cadence.CoreBridge` behind those interfaces and do not invent a contract shape. If a contract cannot carry what the core needs (for example cancellation, partial failure, or the 23-state projection), I report the gap instead of working around it. |
| `docs/native-windows/DEVELOPMENT-STATUS.md` | both, each appending its own phase sections | Format fixed by the prompt |

Files I will not touch: `Cadence.UI/**`, `Cadence.DesignSystem/**`, `Cadence.ViewModels/**` (the view-model layer binds to contracts the frontend owns; my code sits behind them), and any screenshot baseline the frontend produces.

## 4. Phase plan

Each phase ends with `DEVELOPMENT-STATUS.md` updated in the prompt's format, a commit, and a report to main with what is done, what is not, and what was verified. No phase is reported complete on compilation alone.

| Phase | Deliverable | Exit criterion | Evidence that will be recorded |
|---|---|---|---|
| 0 (this) | Ten documents in `docs/native-windows/` | Every discovered macOS feature accounted for | Counts and file references in each document; CSVs generated from the source tree |
| 1 | `Cadence.Windows/` solution: 13 projects, DI, single instance, navigation, logging, crash recovery, data folders, build scripts | A native Windows executable builds and launches with no browser dependency | `windows-latest` build log with the 13 projects; a run that launches, shows a window, and exits cleanly; `dumpbin`/grep proof of zero WebView2 references |
| 2 | Swift core on Windows behind the bridge: typed contracts, async, cancellation, error propagation, migrations, concurrent access, backup/restore, schema compatibility, integrity checks | Equivalent operations produce equivalent results | A comparison run: the same scripted sequence against the macOS core (recorded in the reference repo) and the Windows core, with byte-identical ledger hashes |
| 6 | Presence: session events, idle, lock, sleep, shutdown, timezone, offline recovery, spool import, pause/resume across processes | Real Windows activity populates the log; pausing stops collection | A recorded session with a real lock/unlock/sleep cycle, plus the unit tests for each transition |
| 7 | Collectors: GitHub through `gh`, Claude Code hooks and transcripts, usage endpoint, imports, MCP, approval, health | Each integration verified against real authorised input, or reported blocked | `gh` run against a real account (or a recorded blocked status), transcript parse over real files, envelope validation |
| 8 | Evidence: origin immutability, proof generation, cross-platform verification | Windows proof verifies with the upstream verifier and the reverse | `tools/verify_proof.py` on a Windows-generated file; Windows verifier on the two valid macOS fixtures and 23 tampered ones |
| 9 | Privacy and security: ACLs, Credential Manager, redaction, collector approvals, discreet mode, export/delete, no telemetry | Each guarantee has runtime evidence | ACL readback with `icacls`, Credential Manager round trip, a blocked network attempt from the packaged app, doctor output |
| 10 | Performance and reliability | The prompt's eight targets, measured on documented hardware | A benchmark report with the hardware named, per metric, plus the soak and fault-injection results |
| 11 (functional) | Test framework: upstream suites on Windows, twins for the 27 skipped, database/collector/proof comparison, UI automation for controls | Every feature has a verification result | A status table using the seven statuses; no `VERIFIED` without a run id |
| 12 | Installer: MSIX and NSIS, per-user, shortcuts, startup, update, rollback, uninstall, SBOM, notices | Install, upgrade, launch, rollback, remove all verified | Clean-VM install transcripts and the SBOM file |

## 5. Risks, with the test that settles each

| ID | Risk | Impact if it lands | Settling test |
|---|---|---|---|
| R1 | WinUI 3 cannot run inside AppContainer, so the no-network promise is not OS-enforced | The product's first promise weakens | Phase 9 prototype: packaged WinUI 3 app, firewall rule, attempt a connection, record the block |
| R2 | Cross-process change notification is slower than Darwin | Panel shows stale data | Measure store-change to UI update latency; target under 250 ms |
| R3 | Tray icon loses its state after Explorer restart or DPI change | Mark wrong or missing | Automation that restarts Explorer and changes DPI at runtime |
| R4 | Task Scheduler task does not fire at real sign-in | Presence gaps at day start | Sign-in test on a real machine, not CI (the earlier port could not do this on a runner) |
| R5 | `GetLastInputInfo` cannot express "any input across sessions" | First/last activity wrong at lock boundaries | Transition tests with a real lock and RDP session |
| R6 | Event log lacks power records on a default install | Backfill incomplete | Query a stock Windows 11 install and count what it returns; report coverage rather than assuming |
| R7 | Visual similarity stalls below 98% because fonts differ | Fails the acceptance table | Per-screen pixel diff in Phase 11 with the honest caveat the earlier port already found (font metrics, not layout) |
| R8 | Swift toolchain size and VC++ runtime on user machines | Installer bloat, missing dependency | Measure installer size and test on a clean VM without the Swift toolchain |
| R9 | IPC surface becomes a security hole | Local privilege boundary crossed | Pipe ACL to the current SID, contract allowlist, fuzz the parser, test with a second local user |
| R10 | Two writers corrupt the chain | Data loss | Concurrency test: N processes appending, then verify the chain and `cadence rebuild` byte for byte |
| R11 | Proof format drifts on Windows | Cross-platform verification fails | The 25 fixtures plus a round trip both directions, every run |
| R12 | No .NET or Windows toolchain in the build box | Nothing compiles locally | Compilation happens on `windows-latest`; every claim in a status file names the run |

## 6. Rule compliance, as designed

| Rule | How this plan keeps it |
|---|---|
| No WebView2, Electron, Chromium, React, HTML interface | WinUI 3 + XAML only. Nothing from `windows-ui/` or `web/` is copied. CI checks the app's references for `WebView2`. |
| No fake workers, simulated integrations, hardcoded successes | Collectors are the real commands, with real exit codes. A missing credential is reported `BLOCKED`, never `VERIFIED`. |
| No sample data in production paths | `DemoSeed`/`DemoYear` exist upstream as a CLI-only demo home (`cadence seed`) and stay CLI-only on Windows; production paths refuse a demo store. |
| No placeholder controls | The frontend owns controls; my half never reports a control as working without a UI automation test. |
| Preserve user data and database compatibility | Schema v1 is reproduced exactly; migrations are additive; a newer schema is refused, never rewritten; backup before migration. |
| Cross-platform proof files verify both ways | The verifier is ported as a shared fixture-tested component, and both directions are run in CI. |
| Nothing paid | .NET, WinUI 3, SQLite, Swift, NSIS, GitHub Actions free tier: all free. |
| Branches, no merge, no release | Work stays on `core`. No tag, no release, no merge to `main`. |

## 7. How to read the rest of this folder

| File | What it answers |
|---|---|
| `FEATURE-PARITY.csv` | Every feature, with an ID, its macOS source, its Windows equivalent, status and verification method |
| `UI-PARITY.csv` | Every surface and screen with every state, and the Windows control that must reproduce it |
| `COMPONENT-MAPPING.csv` | All 173 SwiftUI views plus the drawing components, and the WinUI counterpart each needs |
| `API-MAPPING.md` | Every CLI command, MCP tool, resource, prompt, envelope record, map rule and IPC method |
| `DATABASE-COMPATIBILITY.md` | Every table, column, index, trigger, the migration policy and the compatibility risks |
| `SECURITY-MODEL.md` | The three promises, the current implementation on macOS, and what Windows must prove |
| `EXISTING-GAPS.md` | What is missing or divergent in the macOS app, and what is missing or broken in the earlier Windows attempt |
| `TEST-MATRIX.md` | Every test suite, what it covers, what it needs on Windows, and how each is verified |
| `DEVELOPMENT-STATUS.md` | Phase 0 in the prompt's required format |
