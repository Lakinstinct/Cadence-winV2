# Phase B: the eleven screens

The order, what each slice contains, and what proves it. Every slice is a commit that a screen renders, a parity row that
moves, and a capture. Nothing is added to a screen without the screen, and no control exists that does nothing.

## What exists to build on

- `Cadence.Contracts` (51 calls) is the boundary: `GetDayAsync`, `GetDayStoryAsync`, `LogEntryAsync`, `ParseCaptureAsync`,
  `QueryEntriesAsync`, `GetSummaryAsync`, `GetInsightsAsync`, `GetRecapAsync`, `ExportProofAsync`, `ListInboxAsync`,
  `GetConfigAsync` and the rest, with the DTOs each returns.
- `Cadence.DesignSystem` holds every token: `CadenceColor` (canvas, card, ink, ink-2, ink-3, line, brand, focus, good, warn,
  the six work families), `CadenceType` (the type tokens), `CadenceSpace`, `CadenceMotion`, the mark model and the icons.
- `Cadence.UI` holds the shared controls: `CadenceSurface`, `CadenceButton`, `CadenceChip`, `CadenceRow`,
  `CadenceProgressBar`, `CadenceText`, `CadenceTheme` (light and dark, contrast, Reduce Transparency) and
  `CadenceTypeface`.
- The Mac's reference for each screen is in `Sources/CadenceUI/` at `b720f224`, and its UI logic is already ported into
  `core/Sources/CadenceLogic` — where a screen's arithmetic lives, that file is the answer, not a guess.

## The order, and why

Today first, because every other screen is reached from it and it carries the day states the rest of the app shows.

| Slice | Screen | Mac source | What it contains | What proves it |
|---|---|---|---|---|
| B1 | The window frame | `Window/WindowRoot.swift`, `Window/WindowSections.swift` | The toolbar with the segmented control, the Inbox button with its count, Settings; a section host. A section appears in the toolbar only in the commit that builds it | A capture of the frame with Today in it; the shell opens on it |
| B2 | Today | `Window/Today/` (9 files) | Hero (state, headline, sentence, voice, streak), plan card with its rows, the metric cards, Found today, the log field, yesterday, the week card, the unplanned and day-off layouts, the first-run and failure layouts | Captures of every day state the Mac draws; `UI-PARITY` rows for Today move with them |
| B3 | Log | `Window/LogSection.swift`, `Log/` (9 files) | The entry list, the filters, the search field, the field parts, the edit and link flows | Captures per state; the search and filter behaviour tested |
| B4 | Insights | `Window/InsightsSection.swift`, `Insights/` (4), `Charts/` (10) | The nine chapters, each with its figures and its chart | One capture per chapter, light and dark |
| B5 | Proof | `Window/ProofSection.swift`, `Proof/` (5) | Coverage, the export, the verifier's result, the witness list, the copy | A capture, and a real export verified by the core |
| B6 | Recap | `Window/RecapSection.swift`, `Recap/` (6) | The frames, the story overlay, the tiles | One capture per frame |
| B7 | Inbox | `Window/InboxSection.swift`, `Inbox/` (3) | The proposals, accept, dismiss, the empty state | Captures, and the accept path exercised against the core |
| B8 | Settings | `Window/SettingsSection.swift`, `Settings/` (9) | The eight panes: general, reminders, capture, sources, tickets, privacy, data, about | One capture per pane |
| B9 | Panel | `Panel/` (8), `CadenceApp/PanelController.swift` | The floating panel, its actions and its placement | A capture, and the panel opened by its hotkey |
| B10 | Tempo | `Tempo/` (8) | 49 poses, the hold-still gesture, Reduce Motion | A capture per pose sheet, and the gesture exercised |
| B11 | The sheets | `CadenceTokenSheet/` (10), `Sheets/` (5) | Plan, wrap-up, sealing, settings sheets, the token sheet | A capture per sheet |

## Where each slice stands, and why its rows say what they say

- **B3 Log** is built as a read view: the entries newest first with their family colour, day and time, and an empty state.
  None of its seven `UI-PARITY` rows moves, because every one of them names something the view does not draw yet: day groups
  (it is one flat list), the search field, the filter chips, the empty state that offers Clear filters, the entry detail with
  version history, the late badge, and the discreet `Task 1` / `Item 1` labels. Those stay `NOT_STARTED` until each is drawn.
- **B8 Settings** is built as eight read-only panes of facts the core answered. None of its eleven rows moves either: the rows
  name the editing controls (time chips and Add time, the hotkey recorder, approve and run now, the source sheet, the restore
  sheet, export and delete) and the panes have none of them. `CORE-UI-123` General and `CORE-UI-132` About are the closest,
  and still not the row: General shows values where the Mac has toggles, and About has no network line.
- **B4 Insights** moves eleven rows to `BUILT_UNVERIFIED` (the nine chapters, the forming state and the table twin). The range
  switch stays `NOT_STARTED`: the page draws the range the core was asked for and has no control to ask for another.

## B8's controls: what writes what

The panes are read-only today. These are the controls that make their rows true, and the bridge field each one writes, so
nothing is added that has nowhere to go. All of them go through `SetConfigAsync` with a `ConfigPatchDto`, which the core
validates with the Mac's own `setting(_:to:)`, so a bad value is refused rather than written.

| Pane | Control | Writes | Row |
|---|---|---|---|
| General | Day boundary hour and minute | `DayBoundaryHour`, `DayBoundaryMinute` | CORE-UI-123 |
| General | Notification titles on or off | `NotificationTitles` | CORE-UI-123, CORE-UI-129 |
| Reminders | A time chip per reminder, add and remove | `Reminders` | CORE-UI-124 |
| Reminders | Wrap-up times | `WrapTimes` | CORE-UI-124 |
| Capture | Sound level | `Sounds` | CORE-UI-125 |
| Capture | Capture hotkey recorder | `HotkeyCapture` | CORE-UI-125, CORE-UI-133 |
| Tickets | Key pattern, self-initiated pattern, title window | `Tickets` | CORE-UI-128 |
| Sources | Approve, Run now | `ApproveCollectorAsync`, `RunCollectorAsync` | CORE-UI-126 |
| Data | Back up now | `StoreFactsDto`'s backup call | CORE-UI-130 |

Two of Settings' rows have nothing behind them yet and stay `NOT_STARTED` until they do: the source sheet's exact argv and
env keys (CORE-UI-127) and the restore sheet's backup picker with confirmation (CORE-UI-131). Neither is a config write.

## The rules each slice keeps

- The screen is added with the data it reads; no placeholder rows and no sample data outside the capture harness's
  specimens.
- A parity row in `UI-PARITY.csv` has three states: `NOT_STARTED` (no code draws it), `BUILT_UNVERIFIED` (code draws it and
  nobody has looked at its capture) and `DONE` (its own capture exists and has been looked at). A row moves to `DONE` only on
  its own capture: a sheet holding nine charts never moves nine rows, because a sheet that proves they all render cannot be
  looked at closely enough to judge one of them.
- Where the Mac computes something in `CadenceUI` that the bridge does not answer, the row says so in
  `NOTICE-DEVIATIONS.md` and the field stays empty rather than being invented — the same rule phase A's bridge follows.
- Each slice ends with a run id, and the run is the evidence, not this document.

## What cannot be proven here

The XAML compiler runs only on Windows, so every slice is compiled by CI and nothing is claimed until its run is green.
Captures are produced by `Cadence.UI.CaptureHarness` on the runner; a capture that renders blank fails the harness by
design.
