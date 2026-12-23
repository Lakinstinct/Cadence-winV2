# Cadence for Windows

## 1. What it is

Cadence for Windows is a native Windows desktop application that keeps a person's working day: what they planned, what they
actually did, what got in the way, and what the numbers say about the week. It sits in the notification area, opens a small
panel when called, and keeps a full window for the day, the log, the numbers, the wrap-up and the settings. It is a Windows
port of an existing macOS app, built to match it screen for screen, with the same engine underneath rather than a rewrite of
the rules.

## 2. The idea and why it exists

Most time tracking asks a person to start a timer and then punishes them for forgetting. Cadence asks for one line at a time,
in the words they would use anyway ("fixed the retry budget for the capture path, ticket CAD-412, two hours"), and works the
rest out: which project it belongs to, how long it took, whether it duplicates something already logged, and how it compares
with the same day last week. At the end of the day it asks for a short wrap-up; at the end of the week it shows the pattern.

It exists because the macOS app proved the idea works for one person and the same person works on Windows too. It replaces a
timer plus a spreadsheet plus a weekly guilt-driven review with one line at a time and one number that means something.

It is for someone who does delivery work, reviews other people's work, and has to be able to say at the end of a week where
the time went without reconstructing it from memory.

## 3. Every suggestion he gave, in order

The full record of every instruction is the project todo's update log (78 entries at the time of writing). What follows is
every instruction that changed what is built, in the order it was given.

| When | What he asked | Built? | How, or why not |
|---|---|---|---|
| 20 Dec | Port Cadence to Windows at full parity with the macOS app | Yes, in progress | The Mac is the reference at `b720f224`; every screen is ported from a named Swift file, and `docs/native-windows/UI-PARITY.csv` tracks all 343 UI rows and 98 core rows |
| 22 Dec 16:35 | The parity target is the **winV2** build, not the modules repository | Yes | All work happens in one tree, branch `v1-one-tree`; `lakshanmodules/cadence-windows` is salvage and its phase bundles are reference only |
| 22 Dec | "Complete parity with macOS repo" rather than the visible gaps | Yes | The row table became the mission: 343 UI rows first, then the 98 core rows |
| 22 Dec | Where this build and the Mac disagree, the Mac is right | Yes | Recorded as the standing rule in the README and applied to every port; where an alternative falls short it must say by how much, measured |
| 22 Dec | Do not adjust a pose or a number to make a measurement smaller | Yes | Never done; where a value was wrong the cause was fixed (see the band's floor line) |
| 22 Dec 20:30 | "Complete all 343" | Yes, in progress | Rows driven in file order, pane by pane; a row is DONE only on evidence that exists (a capture sheet with something checkable, or a test that asserts the behaviour), otherwise BUILT_UNVERIFIED |
| 22 Dec 22:58 | Do not build a local imitation of WinUI execution; the runner is the proof | Yes | No local WinUI execution harness was built; `tools/app-check.sh` compiles the C# and the native-shell CI job is the only proof of drawing |
| 22 Dec | Weekend reminders are out of scope | Not built | It is a change to how the planner behaves, not a widening to make a drawn row reachable, and it was not in his instruction. Recorded here so it is not lost |
| 22 Dec 23:19 | "Complete all projects to 100% and only list me questions so that I can demo and suggest changes, no more questions in between" | Yes | No decision goes to him mid-work now: a reading is chosen, the reason recorded in the commit, and open questions are kept on a running list for when there is something to look at. Money and production publishes still stop |
| 22 Dec 23:51 | Maximum professional capability; research the industry standard for the class of app before building; modern stack named with reasons; care and diligence (typed, no dead controls, error/loading/empty states, keyboard, responsive, light and dark, logs that name the cause); every claim measured | Yes, started | `docs/native-windows/STANDARDS.md` holds the standard, the counted state of this tree and the ordered gap list; the first closures are in it. Where this conflicts with speed, it wins |
| 23 Dec 00:00 | Every project gets a PROJECT.md complete enough to rebuild it from scratch | Yes | This file, kept current as part of the work |

## 4. What is built today

Row-by-row truth is `docs/native-windows/UI-PARITY.csv` (343 UI rows) and `docs/native-windows/FEATURE-PARITY.csv` (98 core
rows). At the time of writing: **119 DONE, 187 BUILT_UNVERIFIED, 37 NOT_STARTED** of the UI set; **6 / 15 / 77** of the core
set. A row is DONE only when the thing a person would see is produced and proven - code plus a drawing that nothing draws is
not done - and `docs/native-windows/CAPTURE-PASS.md` says, for each row that needs a picture, whether the build can take that
picture itself or whether it needs a desktop.

**Proven** (a test asserts it, a measurement exists, or a capture sheet was read):

- The engine: the whole Swift core builds and its suites pass on the runner, on Windows and on Linux, including the budget
  suites.
- The gate: 493 design-system tests, 18 contract tests and 132 core-bridge tests, all green in UTC; the app's C# compiles
  against the real Windows App SDK; the capture harness builds.
- The capture harness draws every sheet in light and in dark and holds each to a body-brightness pair rule, so a dark sheet
  cannot be a light one wearing a dark name.
- A section can be built the way the app builds it: `Cadence.UI.CaptureHarness/FakeBridge.cs` answers the bridge with
  specimens, so the section's own read paths - the notice, the empty branch, the slow read - are the thing under test.
- The shell compiles on the runner and the installer builds, installs and launches (run 51128234159, all nine jobs green).
- The failure card: five kinds, each with its own words, actions and tone, seen in the captures.
- Today's rhythm band: closes on a rule and the pending ring rests on it, seen in the captures.
- The learning dots: ten circles, five filled, with the caption, seen in the captures.
- The panel's keyboard rules, its count, its plan cap, its states: the design system's own models, tested.
- The tray: the icon, its menu from the same table the panel uses, and recovery when Explorer restarts.

**Built and not yet proven** (the code exists and no test or picture proves it): the capture bar's chips and keys, the panel's
window behaviour, the window's accelerators, the issue banner, the log, the inbox, the insights, the recap, the proof pane,
the settings panes, the first-run flow, notifications, the tray's desktop behaviour. Each row says which and why on its own
line in the CSV.

**Known absent** (measured, not guessed):

- Today draws no action button, so the day's own action is offered only in the panel.
- Today's plan rows are read-only; ticking exists only in the panel.
- The hero has no colour world ground, no date line, no star layer, no single-line headline rule, no reserved two-line
  sentence box, no metric pictures and no table twins.
- No yesterday card, no hint line, no first-run card on Today.
- No keyboard access keys and no declared focus order anywhere.
- High contrast is partial.
- The tray's hover lift and the shell's own highlight cannot be separated on a runner: that needs one observation on a real
  Windows 11 machine, and the row says so.
- Six rows need an interactive desktop for their evidence - the seal sweep, the skeleton's 100 ms threshold, the day keys,
  the reserved scrollbar column under a changed Windows setting, one control in five states, and the held-tile note.
- The installer is unsigned, with no upgrade and no uninstall proof.

## 5. Architecture

| Layer | What it is | Why this one |
|---|---|---|
| Shell | C# on .NET 10 (`net10.0-windows10.0.19041.0`), WinUI 3 from Windows App SDK 2.7.2, Windows SDK BuildTools 10.0.28000.3231, all pinned in the csproj files | A tray icon, a global hotkey, a panel anchored to the notification area and a window that does not steal focus are four things a web runtime cannot do properly; WinUI 3 is the supported native desktop stack |
| Engine | Swift 6.2, in `core/`, Apache-2.0, the Mac's own engine | The Mac is the behavioural reference; sharing the engine means one set of rules and two shells, not two sets that drift |
| Bridge | A C ABI over the Swift package (`core/Sources/CadenceBridge`), marshalled in `Cadence.CoreBridge` | A stable C boundary is the one thing Swift and .NET both call without a runtime in the middle |
| Contracts | `Cadence.Contracts`: the DTOs and the bridge interface, shared by the app and the tests | One definition of what a call returns, so a view model has one branch to write |
| Design system | `Cadence.DesignSystem`: colour, type, space, geometry, and the portable models (Today's metrics, the band scale, the panel's content and keys, the status menu, notifications planning, the failure table) | The design is the product; every colour, face, radius and space is a token by construction, and every rule that can be tested is a model with tests rather than code inside a view |
| UI | `Cadence.UI`: the screens, built in C# rather than XAML so no colour can be typed by hand | A port that is checked by the compiler against the design system cannot drift into a hand-painted screen |
| Store | The engine's own journal, written by the engine, read by the app through the bridge | One writer, one truth; there is no second database and no cache that can disagree |

**Data model**: a journal of entries (each with a family, a title, a time, an optional ticket and links), a plan of tasks per
day, a day's seals and notes, weekly seals, and a settings file. `config.json` keeps the Mac's exact shape so a Mac and a
Windows machine can share a store; Windows-only settings live in `windows.json` (decision D-05).

**Where the data lives**: the app's own per-user data folder, `%LOCALAPPDATA%\Cadence` by default, holding the journal and
the settings; the app never falls back to another location when it cannot open the store, and says so instead.

**URLs**: repository `https://github.com/Lakinstinct/Cadence-winV2`, branch `v1-one-tree`; the macOS reference
`https://github.com/ashwingopalsamy/Cadence` at `b720f224d4eee5b8f86fed16e295df8359684be5`; CI runs
`https://github.com/Lakinstinct/Cadence-winV2/actions`. There is no demo or production URL: this is a desktop application and
nothing is deployed to a server. The local clone's `origin` still names `Lakinstinct/cadence-windows`, which is the older
modules repository and is not the source of record.

## 6. How to build it from scratch

1. Install the .NET 10 SDK, and the Windows App SDK runtime (or let the build restore the packages).
2. Install Swift 6.2 (on Windows, the official toolchain; on Linux, a 6.2 toolchain that can build the core and its tests).
3. Clone the repository and check out `v1-one-tree`.
4. `dotnet restore Cadence.Windows.slnx`
5. `swift build --package-path core` and `swift test --package-path core` (the engine and its suites).
6. `dotnet build Cadence.UI/Cadence.UI.csproj -c Release` (the design system and the screens).
7. `dotnet test Cadence.DesignSystem.Tests`, `dotnet test Cadence.Contracts.Tests`, `dotnet test Cadence.Tests` (run them with
   `TZ=UTC`, which is what the runner uses).
8. `dotnet build Cadence.App/Cadence.App.csproj -c Release` **on Windows** (the XAML compiler does not run elsewhere; on any
   other machine use `./tools/app-check.sh`, which compiles the app's C# with its XAML stubbed).
9. `./tools/gate.sh` runs steps 6 to 8 plus the harness check and the app check in one command, and is the only way a commit
   should be cut.
10. `dotnet run --project Cadence.UI.CaptureHarness` draws every capture sheet to a folder and writes `verdict.txt`; a sheet
    that renders blank fails the run.
11. The installer: the `installer` job in `.github/workflows/windows-build.yml` builds a per-user installer and proves it
    installs and launches. To do it by hand, publish `Cadence.App` self-contained for `win-x64` and package the output with
    the Windows SDK's `makeappx`/`signtool`.
12. Configuration: no environment variables are required to build or run. The names the CI uses are `GITHUB_TOKEN` (provided
    by the runner) and, for a signed build only, a certificate secret whose value is never written down in this repository.
13. Roll back by returning to the previous version branch head; the store is forward-compatible only within a schema
    version, and the app refuses to open a newer store rather than downgrading it.

## 7. Open and planned

**Next, in the order a person would notice:**

1. Today's action buttons and tickable plan rows.
2. The hero's ground, date line, star layer, single-line headline and reserved sentence box.
3. The metric cards' pictures and their table twins, and the yesterday card.
4. Keyboard access: access keys, a declared focus order, focus returned to the opener when a sheet closes.
5. A dark capture sheet, so dark is proven rather than built.
6. High contrast through the system colours in the token layer.
7. An app-side diagnostic line: one line per failure with the cause in words.
8. Packaging: the signing explanation, an upgrade over an installed build, an uninstall that leaves nothing.

**Known broken or absent**: the eight measured gaps in section 4. The three named holes carried on the row table:
CORE-UI-055 (no wrap-up path for yesterday), CORE-UI-056 (the sealing view is never shown after a seal), CORE-UI-097 (no Edit
on a proposal).

**Deliberately not done**: weekend reminders (a planner change, out of scope); the two Mac settings controls that are dead on
the Mac (`remindOnWeekends`, `hideTitlesOnLockScreen`) are stored and read by nothing there, so building them here would be a
lie; a local imitation of WinUI execution, because the runner is the proof.

## 8. Provenance

The source of record is this repository, `Lakinstinct/Cadence-winV2`, branch `v1-one-tree`. The macOS app at
`github.com/ashwingopalsamy/Cadence` (Apache-2.0, pinned at `b720f224`) is the behavioural reference and the origin of the
engine; `core/` carries its `LICENSE` and `NOTICE`. Anything ported from it names the Swift file and the commit in the C#
header, so a reader can go back to the original.

Backups: the full history is on the repository; each phase is also handed over as a git bundle of `3e856fd..HEAD` so the
work can be reconstructed without network access, with the bundle's sha256 published with it.

Licence position: the engine and the ported design are Apache-2.0, inherited from the reference. No third-party asset is
included without its licence; fonts are the system's own; no icon set is bundled, and the tray icon is the Windows
application icon until a product icon exists, which is recorded as a gap rather than hidden.
