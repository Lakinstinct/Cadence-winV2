# What the sheets behind DONE rows are drawn from

**This is a pattern pass, not a read.** Every sheet that claims a row the ledger marks DONE was found, and its construction was matched
against the names of the harness's specimen and stub builders. That sorts the sheets; it does not say what any of them actually does. The
question behind it is the one the 3:33 PM audit raised: a sheet whose input is hand-built stays green if the thing it is supposed to show
never arrives, so the population that matters is the one where the input is a specimen rather than an answer. The read that answers it
properly is still owed, and until it is done, "not settled" below means exactly that.

- DONE rows with a sheet claimed: **219**, across **82** sheets
- Sheets built from a named specimen builder (`Specimen`, `BandSpecimen`, `PanelTasks`, `MarkDrawing`): **24**, covering **119** row claims
- Sheets built from a stub (`Fake`, `Stub`, `Answer`): **5**, covering **5** row claims
- Sheets whose construction the pattern does not settle: **53**, covering **95** row claims

**What this is not.** A sheet in the last group is not clean and not dirty: the pattern does not say where its values come from, and only
reading it does. The first group is the one to look at first, because a specimen is a value a person typed into the harness and a
dropped field cannot fail it.

## Built from a specimen

- `marks-contrast-dark` - 24 row(s): CORE-UI-001, CORE-UI-002, CORE-UI-003, CORE-UI-004, CORE-UI-005, CORE-UI-006, CORE-UI-007, CORE-UI-008 ...
- `marks-contrast-light` - 24 row(s): CORE-UI-001, CORE-UI-002, CORE-UI-003, CORE-UI-004, CORE-UI-005, CORE-UI-006, CORE-UI-007, CORE-UI-008 ...
- `marks-dark` - 24 row(s): CORE-UI-001, CORE-UI-002, CORE-UI-003, CORE-UI-004, CORE-UI-005, CORE-UI-006, CORE-UI-007, CORE-UI-008 ...
- `marks-light` - 24 row(s): CORE-UI-001, CORE-UI-002, CORE-UI-003, CORE-UI-004, CORE-UI-005, CORE-UI-006, CORE-UI-007, CORE-UI-008 ...
- `panel-day-off` - 1 row(s): CORE-UI-036
- `panel-first-run` - 1 row(s): CORE-UI-029
- `panel-in-rhythm` - 3 row(s): CORE-UI-032, CORE-UI-040, UI-PANEL-06
- `panel-morning-no-plan` - 1 row(s): CORE-UI-030
- `panel-paused` - 1 row(s): CORE-UI-037
- `panel-sealed` - 1 row(s): CORE-UI-035
- `panel-source-behind` - 1 row(s): CORE-UI-038
- `panel-wrap-up-due` - 1 row(s): CORE-UI-033
- `panel-yesterday-open` - 1 row(s): CORE-UI-031
- `today-band-table` - 1 row(s): UI-TODAY-10
- `today-earlier-day` - 1 row(s): UI-TODAY-11
- `today-metrics-pictures` - 2 row(s): UI-TODAY-15, UI-TODAY-16
- `today-sealed-day` - 1 row(s): UI-TODAY-11
- `today-setup-placeholder` - 1 row(s): UI-TODAY-24
- `today-store-busy` - 1 row(s): CORE-UI-144
- `today-store-corrupt` - 1 row(s): CORE-UI-148
- `today-store-denied` - 1 row(s): CORE-UI-145
- `today-store-disk-full` - 1 row(s): CORE-UI-147
- `today-store-newer-schema` - 1 row(s): CORE-UI-146
- `today-width-compact` - 1 row(s): CORE-UI-086

## Built from a stub

- `inbox-section-discreet` - UI-INBOX-06
- `inbox-section-empty` - UI-INBOX-04
- `insights-section-skeleton` - CORE-UI-151
- `log-section-discreet` - CORE-UI-094
- `today-section-discreet` - UI-TODAY-26

## Construction not settled by the pattern - read before trusting

- `capture-bar` - 2 row(s)
- `capture-bar-duplicate` - 1 row(s)
- `capture-bar-empty` - 1 row(s)
- `first-run-claude-code` - 1 row(s)
- `first-run-github` - 1 row(s)
- `first-run-history` - 1 row(s)
- `first-run-permissions` - 1 row(s)
- `first-run-welcome` - 1 row(s)
- `first-run-your-data` - 1 row(s)
- `inbox-editing` - 1 row(s)
- `inbox-proposals` - 3 row(s)
- `insights-chapters` - 1 row(s)
- `insights-consistency-calendar` - 2 row(s)
- `insights-count-tiles` - 2 row(s)
- `insights-day-shape` - 2 row(s)
- `insights-plan-weeks` - 2 row(s)
- `insights-skeleton` - 1 row(s)
- `insights-slip-reasons` - 2 row(s)
- `insights-split-bar` - 2 row(s)
- `insights-strata` - 2 row(s)
- `insights-streak-hidden` - 1 row(s)
- `insights-streak-road` - 2 row(s)
- `insights-week-bars` - 2 row(s)
- `log-detail` - 4 row(s)
- `log-detail-title-edit` - 1 row(s)
- `log-entries` - 2 row(s)
- `log-entries-discreet` - 1 row(s)
- `log-nothing-matches` - 1 row(s)
- `panel-nothing-logged` - 1 row(s)
- `panel-store-problem` - 1 row(s)
- `plan-sheet` - 6 row(s)
- `plan-sheet-quiet-note` - 2 row(s)
- `proof-cards` - 2 row(s)
- `proof-discreet` - 1 row(s)
- `proof-exported` - 4 row(s)
- `recap-hub` - 1 row(s)
- `recap-hub-discreet` - 1 row(s)
- `settings-about` - 2 row(s)
- `settings-capture` - 2 row(s)
- `settings-data` - 2 row(s)
- `settings-general` - 2 row(s)
- `settings-privacy` - 1 row(s)
- `settings-source-sheet` - 1 row(s)
- `settings-tickets` - 1 row(s)
- `today-populated` - 8 row(s)
- `window-frame-inbox-badge` - 1 row(s)
- `window-frame-inbox-none` - 1 row(s)
- `wrapup-ready` - 2 row(s)
- `wrapup-reason` - 1 row(s)
- `wrapup-signals` - 2 row(s)
- `wrapup-task` - 4 row(s)
- `wrapup-yesterday` - 1 row(s)
- `wrapup-yesterday-ready` - 1 row(s)
