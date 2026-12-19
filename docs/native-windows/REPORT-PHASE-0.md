# Cadence for Windows: the whole picture, Phase 0

Written 19 December 2026 for Lakshan. It is a single report on the macOS app we are copying, what a Windows build has to carry, the Windows mechanism that replaces each Mac one, and what is still open. You do not need to have seen either branch to read it: every number here is counted from the two reference repositories, and every claim names the file it came from.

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

**Type.** Eleven base sizes from 11 to 68, each with one fixed line height on a 4-point grid, plus 49 screen-specific roles. The heavy rounded numerals are the app's personality: 58/900 for the big number, 38/900 for the answer line, 28/900 for section titles. SF Pro Rounded may not be bundled, so the app uses it when it is installed and falls back to a bundled open rounded face otherwise. See section 7.

**Space, shape, size.** One 4-point rhythm, five corner radii (24 for cards and glass, 16 for tiles, 12 for controls, 8 for small parts, full for pills), fixed control heights (40, 32, 28, 24, 20) and fixed row heights (40 for tasks and log rows, 44 for settings, 36 for found items).

**Motion.** Eleven tokens: press 120 ms, open 180 ms, world change 450 ms, tick 220 ms, new entry 420 ms, sealing sweep 1400 ms, recap tiles 360 ms staggered, mark rise 300 ms, mark seal 600 ms, attention breath 1.6 s three times then held, Tempo bubbles 1.6 s. Two curves, ease and a spring at response 0.35 damping 0.8. Every one has a Reduce Motion end state, which is the end state, not a shorter animation. The frontend inventory lists 22 motion behaviours, the eleven tokens plus the places they are applied.

**Tray states.** 24, each with its geometry: water level and softness, ring kind (plain, thick, dashed, dotted, open at the top, broken), arcs on the ring (a notch at the top for wrap-up, ears for on call, a half arc for yesterday), a centre (dot, hollow dot), a solid disc with a cut for a late addition or a bang for a problem, and a colour. Every state is distinct by form alone, so colour never carries meaning by itself. `TRAY-MARK-STATES.csv` on `ui` has all 24 with the Mac line that defines each.

**Icons.** 27 glyphs. The Mac uses SF Symbols with hierarchical rendering, which gives each glyph two or three tones from one shape. SF Symbols may not be used outside Apple platforms, so the 27 glyphs are redrawn as original filled vectors from the Mac's rendered shapes, which keeps the two-tone look rather than flattening it. See section 7.

**Strings.** 854 localised strings. The words are part of the design and have their own rules: sentence case, no long dashes, unknown shows as a dash, never print zero for something not recorded, "behind" only ever describes a data source. The Windows build carries the same strings, not new ones.

## 4. The platform differences, and the alternative for each

His instruction: replicate the Mac, do not invent, and find an alternative rather than saying something cannot be done. So this is not a list of refusals. Each row names the Mac mechanism, the Windows mechanism that replaces it, what the difference actually is, and how it will be measured rather than asserted. Where an alternative falls short, it says by how much and on what measure.

| What | How the Mac does it | The Windows alternative | The difference, stated | How it gets measured |
|---|---|---|---|---|
| Blocking the network | The app runs in an App Sandbox with no network permission, so the operating system refuses every connection | Run the app in a Windows AppContainer, which is the same idea: the OS refuses connections to a process without the internet capability. Prototyped in Phase 9 before anything depends on it. If the UI framework will not run there, the fallback is a firewall rule that blocks the app plus no network code plus collectors in a separate process | In a container the guarantee is enforced by the OS, as on the Mac. As a firewall rule it is enforced by policy and can be changed by an administrator, which is weaker | A packaged build tries a TCP and an HTTPS connection; the capture records which mechanism refused it. The About pane states the mechanism in use, not a claim |
| Trackpad haptics | A trackpad tap on seal and a tick on a toggle snap | Sound plus a short visual pulse at the seal, timed to the sound | No tactile channel exists for a Windows desktop app. The seal keeps its sound and its motion, and loses the tap | Recorded as the one sense not reproduced, in the known limitations, with the two cues that remain |
| Liquid Glass | A real glass material that blurs, tints and refracts what is behind it | A layered composition: Acrylic or Mica for the blur and tint, a subtle specular gradient across the 24-point corner, the same padding and layout, and the same opaque fallback when transparency is off | Refraction, the bending of the background at the edges, is not reproduced. Blur, tint, corner, layout and fallback are | Pixel difference on the glass regions only, panel, capture bar and sheets, at both themes, with the refraction band reported separately so it does not hide behind the rest of the surface |
| The type | SF Pro and SF Pro Rounded, 11 sizes and 49 screen roles, with the heavy rounded numerals carrying the identity | Use the Mac faces when they are installed on the machine, under the user's own licence, never bundled. When they are absent, a bundled open rounded face chosen for close metrics, with a font setting so the face can be switched | With the Mac faces installed the difference is zero. With the fallback, glyph shapes and widths differ, most visibly in the 58/900 and 38/900 numerals | Two measurement sets: one with the Mac faces installed, which is the target, and one with the fallback. Per-screen pixel diff plus a table of measured text widths for the display sizes |
| The icons | 27 SF Symbols with two-tone hierarchical rendering | Redraw all 27 as original vectors from the Mac's own rendered shapes, filled, so the two-tone look survives rather than flattening to strokes. No substitute set and no Lucide | The silhouettes match by construction, being drawn from the reference. Individual curve weights may differ by a pixel at 1x | Overlay diff per glyph at 1x and 2x, and a side-by-side sheet in the UI test report |
| The menu-bar item's own chrome | macOS draws the item, the highlight behind the mark while the panel is open, and the fixed 18-point length | Draw the mark at 18 points inside the tray icon box, at the monitor's DPI, with the same artwork and the same 24 states | The shell owns the icon box, the spacing, the hover rectangle and the overflow behaviour, and an app cannot draw behind its own icon. The mark matches; the rectangle around it does not | Screenshot of the tray area at 100 and 200 percent, mark overlay measured, surrounding chrome reported as the shell's |
| Window caption buttons | A hidden title bar unified with the toolbar | A custom title bar that matches the toolbar's look, height and controls, with the system caption buttons where Windows puts them | The three system buttons are the shell's. Everything around them matches | Screenshot comparison of the window's top strip, buttons excluded from the similarity score and reported separately |
| The store-change signal | A system-wide notification the app listens for | The core watches the database and pushes a change event over the local pipe, coalesced to at most ten a second | A change reaches the interface a little later than on the Mac. The target is 250 ms | Write from the command line, measure until the interface shows it, reported as a number |
| Apple Intelligence | Not used on the Mac either: the spike found the model unavailable and the owner decided the deterministic parser is the only capture path | The same deterministic parser, no model | None | The parser's own tests, identical on both platforms |

The same treatment for the seven that are close rather than absent:

| What | The alternative | The difference, stated | How it gets measured |
|---|---|---|---|
| Text metrics | The same sizes, line heights and tracking, re-measured against the reference with the chosen face | A different text engine measures differently, so a few line heights need a small correction | Per-screen diff, with each corrected line listed |
| Spring animations | A composition spring with the same period and damping ratio | The settle is close, not identical | Frame capture against the Mac filmstrip |
| A panel that takes typing without stealing focus | A no-activate window with keyboard focus | Windows marks the window as foreground in some cases, so the editor may lose focus in some apps | Tested app by app, listed per app |
| Sheets | A custom window at the Mac's one width and one top edge | The entry animation is replaced, the position and size match | Screenshot at each step of a flow |
| Tray motion | Animate in the tray, by replacing the icon per frame, at a frame rate measured on the target machine | The shell was not built for 60 frames a second. The rate will be lower and it will be measured, not assumed | Frame rate recorded on reference hardware, and the animation kept only if it reads as smooth |
| High contrast | The Mac's own behaviour: thicken strokes, strengthen hairlines, keep the palette. Windows contrast themes are not allowed to replace the colour worlds | The system's high-contrast mode then does not recolour the app, which is a real accessibility trade and must be stated in the settings, with the thickened-stroke behaviour as the compensation | Screenshot set in a Windows contrast theme, plus a contrast-ratio table for the palette as used |
| Sound | The same six tones re-rendered as WAV from the repo's own generator, since the Windows audio stack does not read the Mac's format | None: the same tones, the same levels | File hashes against the generated set, and a listen check |

Two of these need care with the licence, and both are recorded as such. SF Pro and SF Pro Rounded may be used only where Apple's licence allows it, so they are detected and used when installed, never shipped inside the app. The 27 glyphs are redrawn from the Mac's own rendered output, not extracted from the symbol font.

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

## 6. The build decisions taken

These are settled and recorded so nothing drifts:

1. **The contract between the interface and the core carries whole objects computed once, in Swift.** The day state, the panel content and the nine insight chapters are computed in the core and handed to the Windows interface, rather than the interface recomputing them from raw rows. One implementation of the rules, not two, so the two interfaces cannot disagree about the same database.
2. **Test the isolated container before the architecture depends on it.** Prototype packaging first. If the Windows interface framework will not run isolated, ship full trust with a firewall rule and an honest About pane rather than a promise the platform does not keep.
3. **Fix the 27 skipped tests with Windows twins.** None accepted as a platform difference.
4. **Keep four Windows-only commands, drop six.** Keep `mark` (the tray needs it), `presence import-spool`, `setup startup-task` and `secret` (Credential Manager); drop `plan edit`, `plan move`, `entry edit`, `day note` and `collect watch`, because each one forks the command surface the two platforms share. `parse` stays as a bridge call only, since the capture bar needs it.

## 7. The visual decisions, settled by his ruling

His words: replicate the Mac at 100 percent parity, do not invent, match everything, and find an alternative rather than saying something cannot be done. That settles the four questions the frontend left open, and each one now has a mechanism rather than a choice:

1. **The type face.** The Mac faces are used when they are installed on the machine, under the user's own licence, and are never bundled inside the app. When they are absent, a bundled open rounded face with close metrics takes over, and a font setting lets the face be switched. This is measured twice: once with the Mac faces installed, which is the parity target, and once with the fallback, which is what most Windows users will see.
2. **The icons.** The 27 glyphs are redrawn as original vectors from the Mac's own rendered shapes, filled rather than stroked, so the two-tone look survives. No substitute set.
3. **High contrast.** The app keeps the Mac's behaviour: it thickens strokes and strengthens hairlines and keeps its palette, rather than letting a Windows contrast theme replace the colour worlds. The cost is real and is stated in the settings: a system theme will not recolour this app, and the thickened strokes are the compensation.
4. **Tray motion.** The mark animates in the tray, by replacing the icon per frame, at a frame rate measured on the target machine. It is not moved into the panel. If the measured rate reads as a stutter, that is reported as a measured shortfall against the Mac, not quietly dropped.

Two licensing facts go with this, because they decide how the first two are implemented. SF Pro and SF Pro Rounded may be used only where Apple's licence allows it, which is why they are detected and used when present rather than shipped. The glyphs are drawn from the Mac's rendered output, not extracted from the symbol font.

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

Nothing blocks drawing any more: the four visual questions are settled in section 7, so the token layer and the screens can both start as soon as you say go. What remains unproven is what only a Windows machine can answer, and section 9 lists it.
