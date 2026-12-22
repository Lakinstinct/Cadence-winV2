# Cadence for Windows: what parity actually means here, and every gap to it

Audit of `Lakinstinct/Cadence-winV2` against the macOS reference, 20 December 2026.

Reference: `github.com/ashwingopalsamy/Cadence` at `b720f224d4eee5b8f86fed16e295df8359684be5` (Apache-2.0), read from a
clone at that commit: 286 files under `Sources/`, 188 under `Tests/`.

Target: `Lakinstinct/Cadence-winV2` (the repository formerly named `Lakinstinct/cadence-windows`; GitHub redirects the
old name, so both point at the same place). It carries three branches and they do not meet:

| Branch | Head | What is on it |
|---|---|---|
| `main` | `bb0dfb6` | a README and a `.gitignore`. Nothing else. |
| `ui` | `8daa09d` | `Cadence.Contracts` (10 files), `Cadence.DesignSystem` (18), `Cadence.UI` primitives (6), `Cadence.Capture` + capture harness, 5 design-system tests, 27 assets, 17 documents |
| `core` | `8f52531` | the Swift core port (113 core + 42 logic + 29 CLI + 7 MCP files), the C# bridge, platform, security, diagnostics, presence, collectors, installer, tests, CI |

## The one-line answer

The engine is ported and green, and since 21 December the interface exists too: one branch carries both halves and builds
them together. What is left is not screens but the things that need a real desktop or a real account - Tempo's drawing,
first run, a signed release - and the parity rows that only a capture can move.

**Read the table below as the 20 December reading.** The section "Re-audited 22 December 2026" after it says which items
moved and what evidence moved them; where the two disagree, the later section is the true one.

## How this was measured

- **File level.** Every Mac source and test file was name-matched against the target tree. 119 of 286 Mac source files
  have no counterpart. 93 of those are `CadenceUI` (every view, token, chart, model, specimen and sheet), 13 are
  `CadenceApp` (status item, panel, window and hotkey controllers), 10 are `CadenceTokenSheet`, 2 are the CSQLite
  module map, and 1 is `CadenceCore/Support/SystemProcessRunner.swift`, which was deliberately split into
  `+Posix.swift` and `+Windows.swift` and is not a gap.
- **Byte level.** `cmp` on the files that carry the contract: `Store/Schema.swift`, `Store/Schema.sql`,
  `Store/Migrations.swift`, `Sources/cadence/Output.swift` and `tools/verify_proof.py` are all byte-identical to the
  Mac's. That is the store schema, the migrations, the CLI's canonical JSON writer and the proof verifier.
- **Run level.** The last fully green CI run on `core` is **50611533576** on `bda5737`, seven jobs: portable projects,
  Swift toolchain (windows-2022 and windows-latest), Swift core and its tests, Swift core on Windows, the native
  shell, the installer.


## Re-audited 22 December 2026

The audit above measured a tree where the interface did not exist. It does now. This section is the same measurement run
again, and it names the evidence for each item that moved. Items not named here have not moved.

| # | Item | 20 December | 22 December | Evidence |
|---|---|---|---|---|
| 1 | Eleven screens, every state wired | MISSING | **PARTIAL** | `Cadence.UI/Screens/`: `Today`, `Log`, `Insights`, `Recap`, `Proof`, `Inbox`, `Panel`, `Settings`, plus `WindowFrame`, `IssueBanner` and four sheets. All eight register in `MainWindow.ShowApp`, so the toolbar cannot offer a place that leads nowhere. First run is built: `FirstRunFlow` (six steps, three skippable), `FirstRunView` drawn from it, `FirstRunScreen` reading the store, the map, BitLocker and the GitHub collector, and `setupCompleted` in `windows.json` so the next launch opens the day. Missing: the Mac's `IssueBanner` states beyond the one that exists |
| 2 | Tempo as a real view, 49 poses | MISSING | **PARTIAL** | The core picks the pose from its own `TempoPose.name(for:)` and sends it on `DayStoryDto.Pose`; `PanelContent` carries it, `PanelSection` draws it through `TempoView.For`, and "Show Tempo" in Settings is a switch that changes whether it is drawn. A day whose pose the core did not send draws no character and says so rather than drawing another. First run draws the same six poses on its lilac panel. Missing: proof on a real desktop - the panel is judged by the capture harness only - and the Mac's 49-pose comparison runs as a reported, not gated, job |
| 3 | 76 sub-components bound to real store data | MISSING | **PARTIAL** | 8 components in `Cadence.UI/Components` over 42 design-system files: button, chip, filter chip, primitives, progress bar, row, surface, wrap panel. Every screen draws from them and from the pane models in `Cadence.DesignSystem/Settings` and `Sheets` |
| 4 | Captures at 100/125/150/175/200%, light and dark | MISSING | **PARTIAL** | The harness draws 61 sheets per run and fails the run on a blank one; the artifact is published by CI. Since 22 December it also draws two of them at each of the Mac's five scale factors (`Sheets.ScaleFactors`). Missing: the Mac's 736 committed baselines, and a process that actually reports a fractional DPI - the sweep scales the pixels, which is the closest a headless capture comes |
### Where the Windows build deliberately differs

- **First run's permissions heading.** The Mac says "Two small permissions." Windows offers one (open at login); the
  notification permission has no surface here yet. The heading and paragraph count what is drawn
  (`FirstRunCopy.PermissionsOnThisSide`), so the screen does not promise a second switch it cannot show. The Mac's words
  come back the moment the reminders surface exists, and a test pins both counts.
- **Sound.** All six of the Mac's cues are wired: the day starting and an agent logging work (heard on the panel's read, once
  per moment), a captured line that is saved, a plan that is committed, the ring closing when the wrap-up seals the day, and a
  streak milestone at 5, 10, 20, 50, 100 and 200 workdays. The milestones already heard are kept in `windows.json`, so a
  milestone plays once however often the day is read, and a sound turned on later does not replay a morning already had. The
  level itself is a row of three choices in General - off, subtle or full - written to `config.json`, which is where the Mac
  keeps it and where the player reads it.

| 5 | Parity rows move only with a capture | MISSING | **PARTIAL** | `UI-PARITY.csv` rows are still `NOT_STARTED`; the sheets that would move them now exist and are named after the surface they draw |
| 6 | Tray, hotkey, floating panel, login, notifications, housekeeping, sounds | PARTIAL | **PARTIAL** | Closed since: the tray icon, the flyout panel, the click-away hook, the logon task (`StartupTask`), the panel section, and the global shortcuts - `HotkeyCenter` registers the three chords from `windows.json` through a message-only window that receives `WM_HOTKEY`, and every refusal is logged rather than lost. Sounds: the six are computed as WAV by the core's own maths, shipped beside the executable, and played at the chosen level for four of the six moments (day starting, agent logging work, capture saved, plan committed). Still open: notifications (the plan and the reply rules exist; the surface waits on the packaging decision), and the two cues that need the sealing flow and a milestone detector |
| 17 | README agreeing with the state | PARTIAL | **PARTIAL** | `docs/native-windows/DEVELOPMENT-STATUS.md` has been corrected twice on 22 December: it no longer says "0 of 98 feature rows implemented", it names what is built and what is not, and its test numbers match the suites. `FEATURE-PARITY.csv` and `UI-PARITY.csv` rows are still `NOT_STARTED`, which is the remaining part of this item |

Two numbers for the tests, because the item above is about them: 461 C# tests run in CI - 323 design system, 10 contracts,
128 shell - and the Swift core's own suites run beside them in the same workflow.

### The core's feature rows, 22 December

`FEATURE-PARITY.csv` had all 98 rows at `NOT_STARTED`, which contradicted the audit's own `DONE` items 9, 10, 11, 14 and 15.
Twenty of them moved on 22 December, and each names what runs on Windows today:

- **`DONE`, six rows.** Canonical JSON, SHA-256 hashing, ULIDs, the proof export verified by the Mac's own verifier, the
  proof verifier against the 25 fixtures, and the witness checkpoint. The tests behind them (`CanonicalJSONTests`,
  `EventHashingTests`, `ULIDTests`, `ProofVerifierTests`, `WitnessTests`) run in the Windows core job, and the CI step that
  verifies a Windows proof with the Mac's `verify_proof.py` runs on every push.
- **`BUILT_UNVERIFIED`, fourteen rows.** The code is the Mac's, byte-identical where it was compared (`Store/Schema.swift`,
  `Schema.sql`, `Migrations.swift`, `cadence/Output.swift`, `tools/verify_proof.py` all `cmp` clean on 22 December), and the
  suites run, but the row's own verification asks for something CI has not done: a five-process concurrent writer, the NTFS
  ACL read back as the current SID, a newer store refused by an older binary, retention at 14 and 8 asserted on Windows, a
  cross-platform rebuild diff, a real Claude Code session, or the reverse direction of proof compatibility.

The remaining 77 rows stay `NOT_STARTED` because they are the shell's own work, and much of it is built but not yet rowed.

### Mac Settings controls that are stored, drawn and never read, 22 December

Found while deciding what to build, and worth its own list: these are places where the Mac's own build is thinner than its
Settings pane suggests. Each was checked by grepping the Mac clone at `b720f22` for the preference or key and looking for a
reader outside the settings code itself.

| Control | Where the Mac stores it | Where it is drawn | Who reads it | What this build does |
|---|---|---|---|---|
| "Remind me on weekends" | `AppPreferences.swift:13,41,60,70` (`cadence.reminders.weekends`) | `SettingsRows.swift:257` | nobody: the notification planner never consults it | not drawn. Weekend reminders that actually work are a planner change, not a row |
| "Hide titles on the lock screen" | `AppPreferences.swift:15,42,61,71` | `SettingsRows.swift:392` | nobody | stated in a sentence in Privacy, with the Mac's own line when titles are off |

Two more Capture rows look like controls and are not, which is honest on the Mac and is replicated here:

- **"Mark entries added after wrap-up"** is a switch drawn `isOn: true, enabled: false` (`SettingsRows.swift:288`), and the
  model's own `case .afterWrapUp: break` (`SettingsModel.swift:99`) confirms it cannot move. This build draws the same
  on-and-disabled switch.
- **"Default kind"** is a value row hardcoded to "Note" on the Mac. It is true here for a reason rather than by copying: the
  core's parser gives a line that names no kind `.note` (`CaptureParser.swift:275`), so the row states the core's default.

Everything else the Mac's Settings panes draw is read by something: `showTempo`, `showStreak` and `agentSound` by
`SettingsWiring.swift:61-63`, the hotkeys by `main.swift`, `setupFinished` by first run and the day, and
`privacy.notificationTitles` by the planner.

### The window's notices, 22 December

The Mac's window shows two banners above its content (Window/IssueBanner.swift): a write that did not land, and "Notifications
are off for Cadence". This build had the first and the view for the second, but the second was never put in the window, so a
person whose notifications are off was told only in Settings, where they would have to already suspect it.

- The notice now sits above the section in `WindowFrame`, stays put as the person moves between sections, and is put away for
  the launch only, as on the Mac: the next launch is another day whose wrap-up may also not arrive.
- It appears only when the app asked and the answer was that Windows will not deliver. A capability the app never read is not
  evidence that notifications are off, so nothing is claimed, and a missing shortcut is not treated as the person turning
  notifications off.
- Where the Mac says "The menu-bar mark still shows when a wrap-up is due", this says the tray icon. Where the Mac opens its
  System Settings pane, this opens `ms-settings:notifications`. Both are the same thing on this side, and both are named in
  the row's notes rather than left for someone to notice.
- While the balloon fallback still works the second line says so, because the core's rule is that anything short of a toast
  falls back to a balloon: the notice must not claim silence when something will still arrive.

### The Settings panes, 22 December

Nineteen of the Settings rows moved from `NOT_STARTED` to `BUILT_UNVERIFIED` in `UI-PARITY.csv` on 22 December, and each
one now names what proves it: the capture sheet the harness draws (every settings pane and both sheets have one), and the
test that covers the behaviour. They are not `DONE` because nothing here has been checked by a person on a real desktop,
and because several of the Mac's rows are still missing. What the panes still lack, so the number is not mistaken for
parity:

- **Tickets** is read-only. The key pattern, the self-initiated rule and the title window are shown, and none of them can be
  edited, so there is no classifier-after-edit test to run. `CORE-UI-128` and `UI-SET-08` stay `NOT_STARTED`.
- **Privacy** reads the store rather than editing it, so `CORE-UI-129` stays `NOT_STARTED`. Private notes and presence are
  values because the core owns those rules and this build has nothing to change about them. The lock-screen switch is stated
  rather than offered: the Mac can honour it because it knows when the screen is locked, and this build cannot tell yet, so a
  switch here would change nothing.
- **Reminders** gained the Mac's titles switch, its "Day ends at" row and its plan prompt on 22 December. The plan prompt is
  said the way the Mac says it: "Off" with no plan reminder, a clock when the config holds a time, "N hours after your day
  starts" for a relative rule. The weekend switch is **not** drawn, and this is a deliberate departure: the Mac stores
  `preferences.remindOnWeekends` and nothing reads it - `grep` over `Sources/` finds it only in `AppPreferences`,
  `SettingsRows` and `SettingsModel`, and the notification planner never consults it - so on the Mac it is a switch that
  changes nothing. Copying it would put a dead control in this build. If he wants weekend reminders to actually work, that is
  a core change, not a row.
- **The source sheet** shows the command a collector runs, the variables it will be given, and what it reads. That closed
  `CORE-UI-127` on 22 December; the environment values themselves are never shown, only their names.
- **Reminders** has the wrap-time chips and Add time; the Mac's plan-prompt, day-ends-at, weekend and notification-title rows
  are not there.
- **Discreet mode** is a sentence in General, not a switch, because this build has no discreet mode to switch.
- **The row states** - rest, hover, pressed, focus, disabled - are drawn from the tokens and are not compared to a baseline,
  so `UI-SET-14` stays `NOT_STARTED`.

The widths are the Mac's now, not approximations: the side list is `CadenceSpace.s40 * 4` (160) and the body stops at
`CadenceSpace.s48 * 15` (720), both in `Cadence.DesignSystem.Settings.SettingsMetrics` with tests, because the side list was
168 with nothing behind it and the body had no cap at all.

Row 19 of the 20 December table is stale and this section supersedes it: `core/NOTICE` names the repository `Cadence-winV2`
and points at `docs/native-windows/CORE-PARITY-AUDIT.md` and `docs/native-windows/NOTICE-DEVIATIONS.md`, both of which
exist. The `Cadence-win` and `docs/PORTING.md` references it describes are gone.

What this re-audit does not establish: that any screen looks right. Every one of them is compiled and unit-tested, and the
captures show what they draw, but a capture is not a person using it.

## The nineteen items

Status words: **DONE** means evidence exists in this repository. **PARTIAL** means part of it exists and the rest is
named. **MISSING** means nothing of it exists. **UNPROVEN** means the code exists and the proof does not.

| # | Item | What the Mac has | What winV2 has | Status | The gap |
|---|---|---|---|---|---|
| 1 | Eleven screens, every state wired | `Sources/CadenceUI/Window/` 19 files: `WindowRoot`, `WindowSections`, `Today/` (9 files), `LogSection`, `InsightsSection`, `ProofSection`, `RecapSection`, `InboxSection`, `SettingsSection`, `IssueBanner` | `Cadence.App/MainWindow.xaml` (40 lines) and `Shell.cs` (171 lines) on `core`: one window, no sections. `ui` has no screen file at all | **MISSING** | All eleven. This is the frontend's half and none of it exists |
| 2 | Tempo as a real view, 49 poses | `Sources/CadenceUI/Tempo/` 8 files: `TempoPose`, `TempoRenderer`, `TempoPath`, `TempoSpec`, `TempoView`, `TempoSheet`, `TempoProps`, `CadenceTempoTokens` | `CadenceLogic/TempoPose.swift`, `TempoSpec.swift`, `TempoTokens.swift`: the model, no renderer, no gesture, no Reduce Motion path | **MISSING** | Rendering and the hold-still gesture |
| 3 | 76 sub-components bound to real store data | 173 SwiftUI views (counted in `DEVELOPMENT-STATUS.md`); 214 rows in `COMPONENT-MAPPING.csv` | 6 primitives in `Cadence.UI/Components` (button, chip, row, surface, progress bar, text); every CSV row is `NOT_STARTED` | **MISSING** | 6 of 76, none bound to data |
| 4 | Captures at 100/125/150/175/200%, light and dark | 736 PNG baselines in `docs/snapshots/` | no `docs/screenshots` on either branch; `Cadence.Capture` (PNG writer, pixel check, mark rasteriser) and a capture harness exist | **MISSING** | The captures themselves. The harness that would take them is written |
| 5 | Parity rows move only with a capture | `Tests/CadenceUITests` snapshot suites | 154 rows on `core`, 193 on `ui`, all `NOT_STARTED` | **MISSING** | 0 of 154 |
| 6 | Tray, hotkey, floating panel, login, notifications, housekeeping, sounds | `CadenceApp/StatusItemController`, `PanelController`, `Hotkeys`, `LoginItems`, `Notifications`, `SoundCues`; `CadenceUI/Panel/`, `Housekeeping/`, `Sound/`; 6 `.caf` files in `App/Resources/Sounds` | `Cadence.Platform/Hotkeys.cs` (`RegisterHotKey`), `StartupTask.cs` (Task Scheduler), `CadenceLogic/NotificationPlan`, `NotificationHorizon`, `Housekeeping/` (3), `SoundPolicy` | **PARTIAL** | No tray icon rasteriser, no status item, no floating panel window, no first-run. The Mac's `.caf` sound files have no Windows twin (`.wav`) |
| 7 | Presence via `GetLastInputInfo`; seal and reopen with history | `CadenceUI/Presence/`, `CadenceApp/PresenceAdapter` | `Cadence.Presence/IdleClock.cs`, `CadenceCore/Presence/` (4 files), `CadenceLogic/Presence/` (2); seal and reopen proven by `behaviour-harness` output recorded in `CORE-PARITY-AUDIT.md` | **PARTIAL** | The code is here; the empirical half on a real desktop is not |
| 8 | First run's six steps, and the doctor | `CadenceUI/FirstRun/` 3 files; `cadence doctor` | no first-run view; `cadence doctor` is the Mac's own file and `AgentChecks.run()` returns six results, proven twice by `core/scripts/doctor-harness.swift` (`DOCTOR.md`) | **PARTIAL** | First run entirely; the doctor is done |
| 9 | Store, migrations, backups, restore | `Store/`, `Backup/Backups.swift` (14 daily, 8 weekly) | byte-identical schema, migrations and backup code; backup write/list/verify proven by the behaviour harness | **DONE** | Restore refuses, which is what the Mac does too (`SettingsSheets.swift:91`), and is written in `NOTICE-DEVIATIONS.md` |
| 10 | Ledger, hashing, proofs, the Mac's verifier | `Hashing/`, `C14N/`, `Ledger/`, `Proof/`, `Witness/` | all ported; CI step "Make a proof with this core and verify it with the Mac's own verifier" runs on every push | **DONE** | Nothing at the format level |
| 11 | `verify_proof.py` byte compatibility | `tools/verify_proof.py`, 147 lines, embedded in every export | byte-identical file; the CI step above verifies with the Mac's copy; the Mac's 25 proof fixtures are in `core/Tests/Vectors/proofs`, identical to the Mac's by `diff -rq`, and this core accepts the valid ones and rejects every tampered variant | **DONE** | Nothing |
| 12 | Collectors | `CadenceCore/Collectors/` 9 files | 10 files, plus `Cadence.Collectors/CollectorApproval.cs` | **PARTIAL** | No live collector has run against a real service in CI. The runner, maps and approval exist |
| 13 | `setup claude-code` and MCP stdio parity | `SetupCommands.swift`, `MCPCommand.swift`, `CadenceMCP/` 7 files | the same files, 7 of 7 | **PARTIAL** | MCP stdio with a real Claude Code client on Windows is untested (the Mac's own open question G-24) |
| 14 | CLI `--json` | `Sources/cadence/` 24 files | 29 files; 54 of 54 Mac command names, 11 additions documented in `CLI-PARITY.md`; `Output.swift` byte-identical | **DONE** | Nothing |
| 15 | 140+ tests | 188 test files | 164: 72 core, 21 CLI, 9 MCP, 17 logic, 1 ingest, 44 vectors | **DONE** | Of the Mac's 50 UI test files, 17 were ported as logic tests; the other 33 test views that do not exist |
| 16 | CI with the macOS reference | none (the Mac repo has no CI) | `windows-build.yml`: 7 jobs, one clones the Mac at `b720f224` and verifies a Windows proof with the Mac's verifier | **DONE** | Nothing |
| 17 | README agreeing with the state | — | `core/README.md` is accurate; `docs/native-windows/DEVELOPMENT-STATUS.md` still says "0 of 98 feature rows implemented", which was true when written and is now false for the core | **PARTIAL** | One stale document |
| 18 | Signed release, tagged `v1.0`, pinned to a commit | none (source only, no updater, ad-hoc signing) | no tag, no release, no certificate; `build.ps1` prints `signed: False` without `-CertificatePath` | **MISSING** | The certificate, and the decision to package (D-12 defers MSIX until isolation can be proven) |
| 19 | Apache-2.0 NOTICE | `NOTICE`, `LICENSE` | both present in `core/` | **PARTIAL** | The NOTICE still names the repository "Cadence-win" and points at `docs/PORTING.md`, which does not exist |

**Totals: 7 done, 6 partial, 6 missing** of the nineteen. Every one of the six missing items is in the interface or the
release, none in the engine.

## Structural gaps the nineteen items do not name

1. **The two halves have never been built together.** *Closed in phase A: both halves are in one tree, one solution and
   one CI job, green on run 50631387054 at `f4fea8e`.* `ui` has the contracts and the design system, `core` has the
   engine and the bridge that serves those contracts. Neither branch references the other's projects, and `main` is
   empty. The CI's `portable` job does check out `Cadence.Contracts` from the `ui` branch beside the core's C# projects,
   so the contract compiles against the bridge in CI, but the two branches are not one tree and no branch produces the
   app.
2. **The parity documents have forked.** *Closed in phase A: one file each, merged row by row with a `source` column;
   343 UI rows and 268 component rows.* `core` carries 154 UI rows and 214 component rows; `ui` carries 193 UI rows and
   54 component rows. Two different measurements of the same surface. They need to be one document before either can
   be trusted.
3. **A stale status document.** `DEVELOPMENT-STATUS.md` describes the tree as it was on day one.
4. **The NOTICE is out of date** on the repository name and on a file it cites that is not in the tree.
5. **The conformance kit from the owner is not wired into CI.** It is 13 .NET tests that check the ledger contract
   independently of any Cadence code. It should run as its own CI job against a store this build writes.

## What cannot be proven in CI, and what would prove it

| Item | Why CI cannot | What would prove it |
|---|---|---|
| S-01 packaged isolation | an AppContainer or MSIX install needs a packaged app and a real desktop | a packaged build run on a Windows machine, with the isolation fact read back from the running process |
| Tray after an Explorer restart, real keystrokes on the hotkey, denied notifications, sound cues | no interactive desktop session in CI | a real machine walkthrough, captured |
| Sign-in firing the startup task | needs a real console sign-in | one machine test, as the earlier attempt's item 14 also needed |
| BitLocker state for a standard user | the runner is an administrator | a standard-user machine |
| The Mac's own rendering and its 736 baselines | CI clones the Mac but cannot render SwiftUI | a Mac-produced capture set, or the baselines taken as the reference they already are |
| A Mac-produced `cadence.db` | needs a Mac to write one | one fixture file committed, then read here |
| MCP stdio with a real Claude Code client | needs the client on Windows | one run on a Windows desktop |
| A signed release | needs a certificate | the certificate |

## The order to close them

Each phase is a version branch, its own proof, and its own run id.

- **A. One tree.** Bring `ui` and `core` together: contracts, design system, capture harness, bridge, app project, one
  CI job that builds the whole solution. Nothing on the interface can be measured until this exists.
- **B. The eleven screens**, each with its states, wired to the bridge, added with its parity row.
- **C. Shell and platform**: tray, panel, hotkeys, notifications, sounds, first run.
- **D. Captures and parity rows**: the five scalings, both themes, rows moving only with their capture.
- **E. Release**: the tag, the package decision, the signature.

Phases A and B are the frontend agent's, C and E are shared, and the engine behind all of them (phases 9 to 14 and 16)
is already green.
