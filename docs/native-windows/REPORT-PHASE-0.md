# Cadence for Windows: the whole picture, Phase 0

Written 19 December 2026 for Lakshan. It is a single report on the macOS app we are copying, what a Windows build has to carry, what cannot be carried, and what is still open. You do not need to have seen either branch to read it: every number here is counted from the two reference repositories, and every claim names the file it came from.

Two repositories were read in full, at the same commit:

| Repository | Commit | What it is |
|---|---|---|
| `ashwingopalsamy/Cadence` | `b720f224` (3 November 2026) | The macOS app. The source of truth |
| `lakshanir8/Cadence-win` | `f6923f3` | The earlier Windows attempt. Read for what can be reused and what went wrong |

Both halves of the Windows build read the same macOS commit, so the two inventories describe the same app. They are recorded on two branches: `core` (backend) and `ui` (frontend). This report merges them.

## The count, first

| Thing | Count | Where it is counted from |
|---|---:|---|
| Features identified for the Windows build | 98 | `FEATURE-PARITY.csv` |
| Screens and states listed (backend inventory, one row per screen state) | 154 | `UI-PARITY.csv` on `core` |
| Interface elements listed (frontend inventory, one row per element) | 193 | `UI-PARITY.csv` on `ui` |
| Components, one row per SwiftUI view in the Mac source | 214 | `COMPONENT-MAPPING.csv` on `core` |
| Component families mapped to WinUI (frontend inventory) | 54 | `COMPONENT-MAPPING.csv` on `ui` |
| Command-line commands | 56 declared names | `Sources/cadence/`, counted by `commandName` |
| MCP tools an AI assistant can call | 9 | `CadenceMCP/CadenceTools.swift` |
| Database tables | 8 (7 plus `meta`) | `CadenceCore/Store/Schema.swift` |
| Day states the app can be in | 23 | `DayStory.swift` |
| Tray mark states | 24 (23 states plus discreet) | `MarkSpecimen.swift` |
| Tempo poses (the character) | 49 | `TempoPose.swift` |
| Motion tokens | 11 | `CadenceMotion.swift` |
| SF Symbols used | 27 | `ICON-MAPPING.csv` on `ui` |
| Gaps recorded | 29 (15 in the Mac, 14 in the earlier port) | `EXISTING-GAPS.md` |
| Tests in the Mac app | 1,730 | counted by `@Test` across `Tests/` |
| Tests the earlier Windows port skips | 27 | `docs/WINDOWS-SKIPPED-TESTS.md` in that repo |
| Reference screenshots to compare against | 736 | `docs/snapshots/` |
| Windows features finished so far | 0 | every row is `NOT_STARTED` |

The two inventories count different things on purpose, which is why both numbers are here. The backend list is one row per screen state ("Today, sealed, at full width"). The frontend list is one row per element ("the tick on a plan row, hovered"). Neither replaces the other, and section 8 records where they disagree.

## 1. The app as it is today on the Mac

Cadence is a local work log. It fills itself from what you already do, asks you only for judgment, and turns a workday into a file a manager's agent can check. It lives in one small circle in the menu bar.

It is 437 Swift files: 283 in the app's code (49,686 lines) and 154 in its tests (32,611 lines). It is seven modules, of which three are macOS-only (the interface, the app shell, the sheet hosts) and four run anywhere (the core, the ingest, the MCP server, the command line).

### The day it is built around

Four moments, three of them pre-filled. The Mac notices your first input after 04:00 and records it. Two minutes later it asks you to plan, with yesterday's open tasks and suggestions from your pull requests already in the list. During the day your work arrives on its own: merged pull requests, reviews, Claude Code sessions. At 17:30 it asks one question per open task and then seals the day, writing your stand-up text with a code that proves the log existed at that moment.

Around that sit the rules that make the numbers honest: the day boundary is 04:00 local, so a late night belongs to the day it started; an unsealed day does not break a streak until its grace window closes at 23:59 the next day; leave and holidays never break a streak; a day with nothing logged is blank, never zero.

### The screens

Seven surfaces, and every one of them reads the same day state, so they always agree.

| Surface | What it is | States that matter |
|---|---|---|
| The menu-bar circle | One 18-point circle, no words. Water inside it is your plan progress. Colour says what kind of day it is | 24 distinct marks: first run, first sync, still learning, morning, planned, in rhythm, more than usual, fewer than usual, plan settled, wrap-up due, sealed, edited after seal, yesterday open, closed unsealed, on call, leave, sick, holiday, weekend, paused, a source behind, nothing logged, store problem, discreet |
| The panel | A 340-point window under the circle, plan first, with a log field focused when it opens | 11 states, one per kind of day, each with its own action or no action |
| The capture bar | A floating one-line field on Ctrl+Alt+L that turns your words into chips as you type | empty, chips while typing, saved, saved and kept open, recall, duplicate offer |
| The morning plan sheet | Three groups of rows you tick: carried over, suggested from your sources, added by you | plus a note when you plan more than seven |
| The wrap-up sheet | One question per open task, then signal tiles, then seal | three steps, plus the yesterday-inside-grace variant, plus the sealing animation |
| The window | Today, Log, Insights, Recap, Proof, Inbox and Settings, with keyboard shortcuts | Today has 23 hero states; Log has search, filters, detail and history; Insights has 9 chapters; Recap has 5 frames plus month, cycle and since-my-last-1:1; Proof has 8 sections; Settings has 8 panes |
| Notifications | Plan, wrap-up, inbox and a source behind | four types, with counts never titles by default |

Two things cut across all of them. Discreet mode turns every title into "Task 1" and leaves only the ring on the circle, for screen sharing. Every failure has its own card that says what happened, what is safe, and the one thing to do next.

### What it tracks, and how it gets it

| Area | What it records | Where it comes from |
|---|---|---|
| Presence | First and last activity, spans of activity | The Mac itself: idle time, lock, unlock, sleep, wake. Timestamps only, never app names or window titles |
| Delivery | Pull requests opened and merged, with the repository, the size and whether AI helped | Your own `gh` command, through your own login |
| Reviews | Reviews you gave, one entry per pull request per day | The same |
| AI | Sessions, tokens, cost, which merges were AI-assisted | Claude Code hooks and local transcripts, your own usage endpoint, or an import of older data |
| Everything else | Meetings led, decisions challenged, mentoring, incidents, initiatives, discussions, documents | You, with one line of text each |

Every entry carries one origin that never changes: observed (the Mac saw it), collected (a source has it, with a link), agent (an assistant wrote it), self (you typed it). Accepting an entry changes its status, never its origin.

### The commands

56 command names. The ones you would actually type:

`cadence today`, `cadence log "..."`, `cadence plan add|list|done|slip|drop`, `cadence day seal|reopen|leave|holiday|history|streak`, `cadence inbox list|accept|dismiss`, `cadence query --from --to`, `cadence summary`, `cadence standup`, `cadence collect run|approve|status`, `cadence export proof`, `cadence verify`, `cadence doctor`, `cadence rebuild`, `cadence config get|set`, `cadence backup list`, `cadence setup claude-code`, `cadence hook <event>`, `cadence mcp`.

Every command takes `--json`. Exit codes are fixed: 0 ok, 1 usage, 2 validation, 3 store busy, 4 not found.

One documented command does not exist: `cadence ingest`, which the specification describes in two places. This is gap G-01 and it is recorded rather than quietly built on Windows.

### The collectors

A collector is any command that prints lines of JSON. Cadence validates every record, deduplicates by source reference, and writes it as collected.

Two are built in: GitHub, through your own `gh` (pull requests, merges, reviews, with ticket and AI markers), and Claude Code transcripts (tokens per day and model, read from the local files, with per-file state so a re-read changes nothing).

Anything else is your own command: a usage endpoint through `curl` and a small mapping file, an import of October's data, or a script you write. Three rules keep this safe. The command is an argument list, never a shell. It runs with a fixed environment, a 60-second limit and a 10 MB output cap. And the first time it runs, or any time it changes, you approve the exact command and the exact environment keys, and a digest of what you approved is stored.

### The database

One SQLite file in the app's folder, in WAL mode, with a 3-second lock timeout.

The design is an append-only ledger: every change is an event with a hash of its own payload and the hash of the event before it. Days, entries and plans are projections rebuilt from those events, which is why edit history and the proof file come for free.

Eight tables: `events` (the ledger, with triggers that refuse an update or a delete), `days`, `entries`, `plan_tasks`, `presence_spans`, `genai_sessions`, `genai_usage`, and `meta`. There is exactly one schema version, 1. A binary that meets a newer schema refuses to write to it.

### The proof

One JSON file for a date range. It carries the whole event chain, the days with their items, the witness codes from your stand-ups, a summary where every number has its definition beside it, and its own verifier inside the file, 147 lines of Python with no dependencies.

What it proves: every item, seal and witness matches the chain, so nothing was edited after recording without rebuilding the chain; the log up to each witness existed by that stand-up message; and which items came from the Mac, a collector, an assistant or you.

What it does not prove, and says so: that self-reported work happened, or that the owner did not rebuild the whole chain before the first witness. There are no signing keys on purpose.

Private notes stay in the chain as hashes only, and the summary counts them.

### The security, in one paragraph

The Mac app runs sandboxed with no network permission at all, so the operating system itself blocks it from reaching out. The command-line tool contains no networking code, and a build check fails if a networking symbol appears in either binary. Network access exists only inside the commands you approved. Your data lives in a folder only you can read, outside iCloud, with FileVault for encryption at rest. Nothing is sent anywhere: no analytics, no update check, no crash upload. An assistant connected through MCP can log, plan and read, but cannot accept its own proposals, seal or reopen a day, delete, change settings, or touch presence, and its writes are capped at 60 a minute.

## 2. Every surface, component and state, and its Windows equivalent

The two inventories are the detail; this section is how to read them.

**Surfaces.** `UI-PARITY.csv` on `core` has 154 rows, one per screen state, each with the Mac file that draws it, the Windows control that must reproduce it, and how it will be checked. `UI-PARITY.csv` on `ui` has 193 rows, one per element, grouped as Tray 18, Today 26, Panel 24, Insights 18, Capture 14, Settings 14, Sheets 13, Log 11, Proof 11, Window 10, Recap 8, Accessibility 8, Inbox 6, First run 6, Notifications 6.

**Components.** `COMPONENT-MAPPING.csv` on `core` has 214 rows. 173 of them are every `struct ... : View` in the Mac interface, taken from the source tree with the file and the comment that explains it, plus 41 supporting pieces (the mark model and renderer, the Tempo renderer and poses, the token tables, the view models, the sound service, the housekeeping). Each row names its WinUI counterpart and how close the mapping is: same-name control, dialog part, page part, or native rewrite. `COMPONENT-MAPPING.csv` on `ui` has 54 rows and goes the other way: it takes the reusable component families (the mark, Tempo, the chip field, the task row, the metric card, the chapter, the story frame, the failure card and so on) and lists for each the SwiftUI primitives it uses, its inputs, its states, the WinUI primitives that replace them, and its risk.

Read them together: the core list proves nothing was missed, because it starts from every view in the source. The frontend list proves each one can actually be built with WinUI, because it names the primitives.

**What the Windows side has to draw itself.** Three pieces are more than a control swap. The tray mark, 24 states and four palettes, drawn into a bitmap and handed to Windows as an icon, with rise, seal, crossfade and breath animations. Tempo, 49 hand-drawn poses with water, slosh and bubbles. And nine charts, each with a table twin and a spoken sentence. These are the three places where a Windows build either looks like Cadence or looks like a Windows app wearing Cadence's colours.

**Three custom layouts** exist in the Mac and have no WinUI equivalent: a chip flow, a wrapping row, a proportional row. Each has to be written as a custom panel. This is ordinary work, not a risk, but it is work that does not exist in a stock WinUI app.

## 3. Design tokens, motion, tray states and icons

The Mac's look is defined by numbers, and those numbers are all recorded.

**Colour.** Twelve colour worlds (lilac, butter, coral, sage, mint, rose, forest, plum, teal, sky, stone, ink), each with three tones and its own text colour, chosen by the state of the day rather than the clock. Six work colours for kinds of work, plus presence and notes in ink. Nineteen neutrals and roles (canvas, card, track, three inks, line, brand, focus, good, warn, panel). Nine menu-bar accents defined in OKLCH so no hue shouts louder than another.

Windows has no OKLCH, so the frontend computed each of the 36 bar values into sRGB using the Mac's own algorithm, and stated the contrast of every one. The result lands at 3.49 to 4.01 on a light bar against the spec's claim of 3.5 to 4.0, and 7.63 to 8.31 on a dark bar against "about 8". The one deviation, green at 3.49, is recorded rather than rounded away.

**Type.** Eleven base sizes from 11 to 68, each with one fixed line height on a 4-point grid, plus 49 screen-specific roles. The heavy rounded numerals are the app's personality: 58/900 for the big number, 38/900 for the answer line, 28/900 for section titles. This is where Windows will differ most, because SF Pro Rounded cannot be shipped. See section 6.

**Space, shape, size.** One 4-point rhythm, five corner radii (24 for cards and glass, 16 for tiles, 12 for controls, 8 for small parts, full for pills), fixed control heights (40, 32, 28, 24, 20) and fixed row heights (40 for tasks and log rows, 44 for settings, 36 for found items).

**Motion.** Eleven tokens: press 120 ms, open 180 ms, world change 450 ms, tick 220 ms, new entry 420 ms, sealing sweep 1400 ms, recap tiles 360 ms staggered, mark rise 300 ms, mark seal 600 ms, attention breath 1.6 s three times then held, Tempo bubbles 1.6 s. Two curves, ease and a spring at response 0.35 damping 0.8. Every one has a Reduce Motion end state, which is the end state, not a shorter animation. The frontend inventory lists 22 motion behaviours, the eleven tokens plus the places they are applied.

**Tray states.** 24, each with its geometry: water level and softness, ring kind (plain, thick, dashed, dotted, open at the top, broken), arcs on the ring (a notch at the top for wrap-up, ears for on call, a half arc for yesterday), a centre (dot, hollow dot), a solid disc with a cut for a late addition or a bang for a problem, and a colour. Every state is distinct by form alone, so colour never carries meaning by itself. `TRAY-MARK-STATES.csv` on `ui` has all 24 with the Mac line that defines each.

**Icons.** 27 glyphs. The Mac uses SF Symbols with hierarchical rendering, which gives each glyph two or three tones from one shape. SF Symbols cannot be used outside Apple platforms, so the frontend proposed Lucide (ISC licence) replacements, one row per glyph with the reason for the match. The alternative is drawing 27 original filled glyphs to keep the two-tone look. That is open decision D2.

**Strings.** 854 localised strings. The words are part of the design and have their own rules: sentence case, no long dashes, unknown shows as a dash, never print zero for something not recorded, "behind" only ever describes a data source. The Windows build carries the same strings, not new ones.

## 4. What cannot be matched on Windows, and why

This is the honest part. Nine things have no Windows equivalent, or a weaker one, and each was checked against the Mac source.

| What | Why it cannot be matched | What Windows gets instead |
|---|---|---|
| Sandbox that blocks the network | The Windows UI framework (WinUI 3) runs with full trust, and the isolated app container is not a documented host for it | First attempt an isolated container in a prototype. If that fails, a firewall rule that blocks the app plus no network code plus collectors in a separate process. The About pane must then say so instead of claiming no network calls |
| Trackpad haptics | Windows gives a desktop app no public haptic API | Sound and motion only |
| Liquid Glass | Windows has blur and tint (Mica, Acrylic). Neither bends light the way glass does, and neither is available on every surface | A frosted panel with the same 24-point corners, padding and layout, and the same opaque fallback when transparency is off |
| SF Pro and SF Pro Rounded | Apple licenses them for Apple platforms only | An open face, or a mix. This is the single largest visual gap and it is his decision, D1 |
| SF Symbols | Apple-licensed, and the two-tone hierarchical rendering has no direct equivalent | A stroke icon set (Lucide), or 27 original filled glyphs. Open decision D2 |
| The menu-bar item's own chrome | macOS draws the item, its highlight and its spacing. Windows draws the tray icon and decides everything around it | The artwork matches, the surrounding chrome cannot |
| Window caption buttons | The Mac hides its title bar into a unified toolbar. Windows draws its own buttons in its own place | A custom title bar that matches the toolbar's look, not the system buttons |
| The store-change signal | macOS has a system-wide notification the app can listen for | The app asks the core for changes over the local pipe, and the core watches the database. Slower, and measurable |
| Apple Intelligence | Out of scope on the Mac too: the spike found the model unavailable and the owner decided the deterministic parser is the only capture path | Nothing. The same parser |

Then the ones that are close but not identical: text metrics (a different text engine measures differently, so a few line heights will need a small correction), spring animations (close shape, not the same settle), a panel that takes typing without stealing focus (Windows will mark the window as foreground in some cases, so it must be tested app by app), sheets (a dialog is centred and modal, a custom window can match position but not the animation), and the tray mark's motion (Windows replaces the icon to animate it, so a measured, stepped frame rate, or a still mark with motion only in the panel).

## 5. Gaps, skipped tests and the test plan

### Gaps in the Mac itself, 15 of them

The important ones: `cadence ingest` is documented and does not exist (G-01); the module that is supposed to own ingest is a 9-line stub and the real code lives elsewhere (G-02); the app has no update mechanism at all because it is distributed as source (G-13); there is no CI on the Mac repository, so there are no macOS run ids to compare against (G-06); and five platform claims are still marked "verify" in the Mac's own notes, including whether GitHub Enterprise contribution lists include private repositories, and whether transcript lines are deduplicated the way the code assumes.

### Gaps in the earlier Windows attempt, 14 of them

Four of them are the reason it is being rebuilt rather than finished. It shipped a web-view shell with a React interface, which the new instruction forbids. It carried a Rust shell and an egui experiment. Its three-process design put the interface inside an app container on an untested premise. And it left pause in two files that were never synchronised, so pausing the app did not pause the presence helper.

The rest are unfinished rather than wrong: 27 skipped tests, a diagnostics command that produced one line, two tray states not built, an unsigned installer, no release, and parity numbers measured by a pixel harness whose own notes admit that light-mode panel scores are understated and that flat backgrounds inflate similarity.

What it contributes, and should be kept: proof that the Swift core and command line build and run on Windows (1,413 tests passing there), a bundled SQLite 3.54.1, a Windows presence reader from the system event log, a working Task Scheduler startup and watcher, and 41 files of UI-agnostic logic with 188 tests that the new build should reuse rather than rewrite.

### Skipped tests

The Mac skips none. The earlier port's register lists 33 skipped on Windows with a reason for each: 13 need symbolic links or file modes, 7 need file modes or access control lists, 10 drive POSIX tools, 1 needs the macOS launch agent format, 1 expects POSIX paths, and 1 deletes a file another handle holds open. The port reports 27 remaining after its own replacement rounds but does not itemise which six it removed, so the honest figure is 27 reported against 33 enumerated. Every one has a planned Windows twin in `TEST-MATRIX.md`, and the decision is to fix them rather than accept them, because seven of them are the access-control checks that make the security claim real on Windows.

### The test matrix

1,730 tests in the Mac: 950 core, 563 interface, 109 command line, 107 MCP, 1 ingest. They map onto Windows in three ways. The core tests run on Windows as they are. The interface tests split into logic that moves into the core (and runs on Windows) and controls that need real UI automation. Nine suites are new: the bridge contracts, the platform shell, the collectors, presence, security, cross-platform comparison, UI automation, and the visual diff.

The comparison work is what makes parity a fact rather than an opinion: the same scripted sequence on both platforms must produce identical ledger hashes; a rebuild must reproduce the database byte for byte; a proof exported on either platform must verify with the other's verifier; and the 25 proof fixtures (2 valid, 23 tampered) must behave the same way on both.

## 6. The four decisions taken

These are settled and recorded so nothing drifts:

1. **The contract between the interface and the core carries whole objects computed once, in Swift.** The day state, the panel content and the nine insight chapters are computed in the core and handed to the Windows interface, rather than the interface recomputing them from raw rows. One implementation of the rules, not two, so the two interfaces cannot disagree about the same database.
2. **Test the isolated container before the architecture depends on it.** Prototype packaging first. If the Windows interface framework will not run isolated, ship full trust with a firewall rule and an honest About pane rather than a promise the platform does not keep.
3. **Fix the 27 skipped tests with Windows twins.** None accepted as a platform difference.
4. **Keep four Windows-only commands, drop six.** Keep `mark` (the tray needs it), `presence import-spool`, `setup startup-task` and `secret` (Credential Manager); drop `plan edit`, `plan move`, `entry edit`, `day note` and `collect watch`, because each one forks the command surface the two platforms share. `parse` stays as a bridge call only, since the capture bar needs it.

## 7. The four decisions still open

These are the frontend's, and each one changes every screenshot, so they are yours to make before Phase 3 draws anything:

1. **The type face.** (a) an open rounded face with close metrics, so the heavy numerals keep their shape; (b) Segoe UI Variable everywhere, most native, least Cadence; (c) two faces, an open rounded one for numerals and answer lines only, Segoe for text. The frontend recommends (c).
2. **The icon set.** Lucide for all 27 glyphs (cheap, consistent, flat), or 27 original filled glyphs (closer to the Mac's two-tone look, more work).
3. **High contrast.** Either Windows contrast themes override the colour worlds, which is the system behaviour and the most accessible, or the app keeps its palette and only thickens strokes, which is the Mac's behaviour. Both cannot be true.
4. **Tray motion.** Either the mark animates in the tray at a measured, stepped frame rate, or it holds the end state and animates only in the panel. A stuttering animation is worse than a still mark.

## 8. Where the two halves disagree, both kept

Nothing was deleted and neither side was silently preferred. These are the differences, with which half each came from.

| Item | `core` (backend) | `ui` (frontend) | Reading |
|---|---|---|---|
| Screens and states | 154 rows, one per screen state, row keys CORE-UI-001 to CORE-UI-154, with a `frontend_id` column where the two halves meet | 193 rows, one per element, IDs UI-<surface>-nn across 15 surfaces | Different granularity, not different findings. The state list proves coverage; the element list proves buildability. Every reference in prose uses the frontend scheme; the backend file keeps its own row keys so the two cannot be confused |
| Components | 214 rows, one per `struct ... : View` plus 41 supporting pieces | 54 rows, one per component family, with SwiftUI primitives and WinUI replacements | The core list is exhaustive by construction; the frontend list is a build plan. Both are needed |
| Lines in `Sources/CadenceUI` | 24,456 across 123 Swift files, counted by `wc -l` over every file | 21,706 for the same folder | Unexplained 2,750-line difference. The core figure reproduces; the frontend figure does not, so the core figure is the one to quote and the frontend's may have excluded files |
| Phase 0 status | Reports 98 features, 154 UI rows, 214 components, 29 gaps, test matrix | Reports 193 UI rows, 54 components, tokens, motion, marks, icons, risks | Each describes its own half. Neither covers the other, and neither claims the whole |
| Skipped tests | 27 on Windows in the earlier port, with a twin planned for each | Not addressed (not the frontend's half) | The backend owns it |
| Open decisions | None; the four were settled on 19 December | Four open: type face, icon set, high contrast, tray motion | Section 7 is the current open list |

One more difference worth naming: the frontend inventory lists 49 Tempo poses and 27 glyphs. Both check out against the source (49 cases in `TempoPose.swift`; 27 glyphs across the interface, 19 of them declared in `CadenceSymbols.swift`). Where the two halves agree, they agree exactly: 23 day states, 24 mark states, 8 settings panes, 6 first-run steps, 9 insight chapters, 11 motion tokens, and the same macOS commit.

## 9. What has not been proven

Nothing has been built. No Windows code exists, so no row is implemented, tested or verified, and the honest status of every feature is "not started".

Nothing has compiled anywhere from this build yet. The machines this was prepared on have no .NET or Windows toolchain, so the first compile will be on a Windows build runner.

Nothing has run on Windows hardware. The things that can only be checked on a real machine are named and waiting: whether the tray survives an Explorer restart and a display scaling change, whether a scheduled task fires at a real sign-in, whether the disk-encryption state can be read by a standard user, and whether the app really cannot reach the network once packaged.

The macOS reference itself has one limitation that matters for the visual target: the 736 snapshots cover 100% and 200% scaling only, no animation frames, and no Windows-specific state. Those have to be captured fresh on Windows and reviewed by eye.

## 10. What happens next

Phase 1 starts on your word: the Windows solution, thirteen projects, one executable that opens a window with no browser inside it. Then the core behind the local pipe, then presence, collectors, proof, security, performance, the installer, and the functional half of parity verification. The interface phases are the frontend's.

The four decisions in section 7 are the only thing that blocks drawing, not building. The token layer can be built as soon as you say go, because it is fully specified.
