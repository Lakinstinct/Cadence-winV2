# Existing gaps

Two kinds of gap: what the macOS app itself does not have or does not prove, and what the earlier Windows attempt leaves unfinished. Both are recorded because the new build inherits the first and must not repeat the second.

Everything below was read from the repositories, not assumed. Where the reference repository contradicts its own documentation, both sides are quoted.

## Part A. Gaps in the macOS reference

### A1. Documented but not implemented

| ID | Gap | Evidence | Effect on Windows |
|---|---|---|---|
| G-01 | `cadence ingest [-|FILE] [--dry-run]` is documented in `docs/SPEC.md` 9.5 and described in 10.1, but no such command exists | `Sources/cadence/` has no `ingest` command; the 56 `commandName` declarations do not include it; `EnvelopeIngest` is reachable only through the collector runner and `import genai` | Do not build a Windows-only `ingest` command. Either both platforms get it later, or neither. Report to the owner as a divergence between spec and code. |
| G-02 | The `CadenceIngest` module is a stub | `Sources/CadenceIngest/CadenceIngest.swift` is 9 lines and holds two constants (`envelopeFormat`, `mapFormat`); its only test, `Tests/CadenceIngestTests/IngestSmokeTests.swift`, asserts those two constants. The real envelope, runner, map and collector code lives in `CadenceCore/Ingest`, `CadenceCore/Collectors` and `CadenceCore/Map` | The module boundary in `docs/SPEC.md` 8.5 is not the code's boundary. Windows reuses the code, not the claimed layering. |
| G-03 | `CadenceUI` declares an empty namespace enum | `Sources/CadenceUI/CadenceUI.swift` is 5 lines (`public enum CadenceUI {}`) | Irrelevant to Windows, but it means "CadenceUI" in the spec means the whole target, not a type. |
| G-04 | Apple Intelligence is out of scope | `docs/SPIKES.md` S7: "unavailable: modelNotReady. Decision (Ashwin): Apple Intelligence will not run on this Mac. The deterministic parser is the only capture path" | Windows needs no on-device model path. The deterministic parser is the whole feature. |
| G-05 | Notifications with an inline text reply were never proven | `docs/SPIKES.md` S3: "fail, decided … the baseline is a plain notification whose click opens the capture bar; the inline text-input reply is an upgrade" | Windows implements the baseline. Inline reply is not a parity requirement. |
| G-06 | No CI on the reference repository | `.github/` contains only `ISSUE_TEMPLATE/.gitkeep`; `CONTRIBUTING.md` and `CLAUDE.md` both say `make check` is the gate and "No GitHub CI for now" | The macOS side has no run ids to compare against. Cross-platform comparison needs a macOS run recorded by hand, or the Linux-safe subset run locally. This limits what "verified" can mean for parity claims. |

### A2. Open `verify` tags (unproven platform claims)

| ID | Claim | Where | Consequence |
|---|---|---|---|
| G-07 | `TaskCompleted` hook field names are unconfirmed; the hook stores whatever allowlisted fields arrive | `docs/SPIKES.md` V1, `SPEC.md` 9.3 | Windows stores the same allowlist and makes no stronger claim |
| G-08 | Whether GitHub Enterprise contribution lists include private and internal repositories | V2, `SPEC.md` 10.3 | The GitHub collector may need the search fallback on some hosts. Report per host rather than assume |
| G-09 | Transcript lines deduped by `message.id`, keeping the one with the most output tokens | V3, `SPEC.md` 10.4 | Token totals could be off by a rounding of streamed duplicates. Same behaviour on Windows, same caveat |
| G-10 | Hotkeys and idle time need no Accessibility or Input Monitoring permission | V4, `SPEC.md` 13 | Windows equivalent: `RegisterHotKey` and `GetLastInputInfo` need no elevation; must be proven, not assumed |
| G-11 | Detecting a screen share automatically | V5, `SPEC.md` 13.1 | Out of scope for v1 on both platforms; discreet mode stays manual |

### A3. Structural gaps the Windows build inherits

| ID | Gap | Evidence | What it means |
|---|---|---|---|
| G-12 | The proof format is documented as a spec plus an embedded verifier, but the verifier source of truth is `tools/verify_proof.py` (147 lines) embedded into every export | `SPEC.md` 12.3, `tools/verify_proof.py`, `CadenceCore/Proof/ProofExport.swift` | The Python text must be byte-identical in a Windows export. Any accidental reformatting breaks the "verifier_py" field's purpose |
| G-13 | The macOS app has no update mechanism at all; distribution is "source only" | `README.md` "Cadence is distributed as source only"; no updater in `Sources/` | Phase 12's update and rollback requirements have no macOS reference to match. Windows will define them, and they cannot be called parity |
| G-14 | No signing or notarization path beyond ad-hoc signing | `SPEC.md` 8.3, 14.3 | Windows signing is a new decision, not a port |
| G-15 | `make snapshots` renders PNGs only on macOS; the 736 snapshots in `docs/snapshots/` are the visual baseline | `Makefile`, `Tests/CadenceUITests/*Snapshots.swift`, `docs/snapshots/` | Visual parity is measured against these files. 710 of the 736 are in `docs/snapshots/suite/` at 1x and 2x |

## Part B. Gaps in the earlier Windows attempt (`lakshanir8/Cadence-win`)

### B1. Rejected approach, not to be carried forward

| ID | Item | Evidence | Decision |
|---|---|---|---|
| G-16 | A WebView2 shell with a React/TypeScript interface | `windows-ui/` (43 `.tsx`, 23 `.ts`), `web/` (59 files), `README.md`: "`CadenceApp.exe` (WebView2 shell with tray, hotkeys, toasts)" | The new prompt forbids WebView2, Electron, Chromium, React and HTML interfaces. None of it is copied. Its screenshots and the pixel harness stay as measurement references only |
| G-17 | An egui experiment and a Rust shell | `windows-ui/src/main.rs`, `windows-shell/src/main.rs` (1,011 lines), `docs/ARCHITECTURE.md` 4 | Not carried over. Rust is not in the required stack |
| G-18 | Three-process split with the UI inside an AppContainer | `docs/ARCHITECTURE.md` 2 | The split survives in spirit (app, core, collector children) but the container claim is unproven and is a Phase 9 prototype, not a premise |

### B2. Unfinished work in the port

| ID | Gap | Evidence | Status for the new build |
|---|---|---|---|
| G-19 | 27 tests skipped on Windows, by category: symlink or symlink plus mode 13, file mode/ACL only 7, POSIX tools in `ProcessRunnerTests` 10, launchd template 1, POSIX path expectation 1, open-file sharing violation 1 (33 before replacement rounds) | `docs/WINDOWS-SKIPPED-TESTS.md` | Every one needs a Windows twin or a documented platform reason. Listed in `TEST-MATRIX.md` section 4 |
| G-20 | Pause is not synchronised between the app (`state\capture-paused.json`) and the presence helper (`jobs\pause.json`) | `README.md` "Not 100% yet", `00-notes.txt` | One authoritative pause state, per `FEATURE-PARITY.csv` F-039 |
| G-21 | Presence spool import was added late and its CI proof was pending | `00-notes.txt` (Dec 10) | Keep the command; re-verify from scratch |
| G-22 | Copy diagnostics produced one line because the presence helper never wrote to the log | `00-notes.txt` | Diagnostics must produce a real report; `applog` and presence must log |
| G-23 | `first_sync` and `source_behind` tray states are missing in the port's `cadence mark` | `README.md` | All 24 states must be driven by real state |
| G-24 | MCP stdio line endings and code page are unproven on Windows | `README.md` | Test with a real Claude Code client on Windows |
| G-25 | BitLocker reads as `unknown (0)` for a standard user | `README.md`, run 47895268185 | Report honestly as unknown, never as off |
| G-26 | A real console sign-in firing the startup task was never shown on CI | `docs/PARITY-CHECKLIST.md` item 14 | Needs a real machine test |
| G-27 | The installer is unsigned and no release exists | `README.md` | Phase 12 decides signing; unsigned must be stated |
| G-28 | 12 components ported but not wired, 40 realised as CSS styles, 91 items with no name match | `README.md`, `docs/parity/components-map.csv` (234 rows), `docs/parity/not-matched-91.csv` (91 rows) | The new build maps every component from source in `COMPONENT-MAPPING.csv` (214 rows) |
| G-29 | Parity numbers come from a pixel harness whose light-mode panel box misses a low-contrast edge, understating light scores; flat backgrounds inflate similarity | `README.md`, `00-notes.txt` | Keep the caveat. Report per-screen numbers with the measurement method named |

### B3. What the port genuinely contributes

| Item | Evidence | Reuse |
|---|---|---|
| Swift core and CLI building and testing on `windows-latest` | `docs/PARITY-CHECKLIST.md` items 3 to 6; runs 47418397095, 47426508948, 47464639107, 47492786403, 47519476977 | Yes: the toolchain, the CSQLite shim and the Windows build flags |
| Bundled SQLite 3.54.1 | `Sources/CSQLite/sqlite3.c` | Yes: pinned database engine |
| `CadenceLogic`: 41 files, 5,720 lines, 188 tests, UI-agnostic logic split out of `CadenceUI` | `Sources/CadenceLogic`, `Tests/CadenceLogicTests` | Yes, as the recommendation in section C |
| Windows presence reader from the System event log | `Sources/cadence/PresenceCommands.swift`, port run 47665257372 | Yes, as the starting point for Phase 6 |
| Task Scheduler startup and watcher | port runs 47471254278, 47492786403 | Yes, as the starting point for Phase 12 |
| 1,413 tests passing on Windows in the port (1,000 core, 117 CLI, 188 logic, 107 MCP, 1 ingest) | port `Tests/`, CI runs cited in `README.md` | Yes: this is the evidence that the Swift core is a viable Windows citizen |
| Windows twins for POSIX tests (process runner via Python children, ACL facts, job-file checks) | `docs/WINDOWS-SKIPPED-TESTS.md` rounds 25 to 29 | Yes, extend rather than restart |

## Part C. Recommendation that follows from the gaps

The port already moved the UI-agnostic half of `CadenceUI` into `CadenceLogic` (41 files, 188 tests). Those files are the day state, the app state, the writer, the day clock, the capture adapter, the notification planner, the housekeeping and the insights figures: exactly the logic a C# view model would otherwise re-derive.

Recommendation for Phase 2, to be settled with the frontend agent through main: keep that logic in Swift behind the bridge, and let the C# layer render what it receives rather than recompute it. Reasons: one implementation of the 23-state projection and the usual-range maths instead of two, the existing 188 tests keep guarding it, and a divergence between the two UIs becomes impossible rather than merely unlikely.

The cost: the contract between bridge and UI must carry richer objects (a day state, a panel content model, an insights model) instead of raw rows. That is a contract-shape decision the frontend owns, which is why this is a recommendation and not a plan.
