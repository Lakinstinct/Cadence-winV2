# The DONE rows whose subject is data arriving, traced to the crossing

For each row: what the field is, where it crosses - the Swift member that writes it and the C# member that binds it - whether a test covers
the crossing, and what the sheet would do if the field were dropped. **A sheet that stays green with the field dropped is a hole; one that
goes red is a gap the run closes by itself.** Only the first kind needs a test written for it.

"Test?" is a fact: a C# test names the bound property. "Sheet" is a judgement, and says so.

## Traced

### The band's usual range, split at the median (UI-TODAY-27)

- **Field:** the median of the usual range, per counted workday and for today.
- **Crosses at:** `UsualRange.median` (CadenceCore/Journal/Rhythm.swift:7) -> `"usual_median"` (Contract.swift, the band function) ->
  `TodayBandDto.UsualMedian` and `BandPointDto.UsualMedian` (Cadence.Contracts/DayDtos.cs:125, :146).
- **Test:** yes - `WireTests.TheBandsMedianCrossesTheWire`, plus an absent median binding null rather than zero (`CAD0511W`).
- **Sheet:** stays green without it (the harness supplies a median and a flat ribbon passes), which is why the test exists.

### A metric card's picture (UI-TODAY-15) and its table rows (UI-TODAY-16)

- **Field:** the closed set of three pictures a card draws, and the rows it prints when read as a table.
- **Crosses at:** `TodayMetric.picture` -> `"picture"` (Contract.swift:117) -> `DayMetricDto.Picture` (DayDtos.cs:85); `card.rows` ->
  `"table_rows"` (:115) -> `DayMetricDto.TableRows` (:83).
- **Test:** yes, since `CAD0516B`: one payload in the bridge's own shape binds both, and a second pins the span's permille conversion, which
  is the field a float would silently zero.
- **Sheet:** both stayed green before the tests - the harness supplies the DTO - and still would, which is why the tests are the instrument.

### The Today hero - DayStoryDto (CORE-UI-069, 075, 076, 077, 078)

- **Field:** the state, its world, the headline and sentence, the voice, and Tempo's pose.
- **Crosses at:** `story.state` / `input.world.name` / `story.headline` / `story.sentence` / pose (Contract.swift:56-59, 163) -> `DayStoryDto`
  State, World, Headline, Sentence, Voice, Pose (Cadence.Contracts/DayDtos.cs).
- **Test:** `DayStoryDto` is named in a test and the day round-trip binds it (`WireTests.ADaySurvivesARoundTripThroughTheWire`), but no test
  binds a payload written the way the bridge writes it, so a renamed key on the Swift side would not fail here.
- **Sheet:** the sheets would go red, because their requirements name the headline and the sentence as words. These are gaps, not holes.

### The panel - DayStateDto and its parts (CORE-UI-030, 032, 033, 038, 040, UI-PANEL-13)

- **Field:** the plan, the ring's counts, what was carried, a source that is behind, and each row's position, estimate and slip reason.
- **Crosses at:** `task.position` (Contract.swift:215), `task.planned_at` (:219), `task.reason_note` (:222), `task.estimate_min` (:223) ->
  `PlanTaskDto.Position`, `PlannedAt`, `ReasonNote`, `EstimateMin`.
- **Test:** none of those four is named in any C# test. The rest of `PlanTaskDto` (Title, Origin, Status, Ticket, SlipReason) is.
- **Sheet:** **Position** would show as a wrong order - visible, and the sheets that require the order would catch it only if the specimen's
  order differed from its position. **EstimateMin** and **ReasonNote** are drawn on the plan sheet; a dropped estimate draws no estimate and
  the sheet's requirement does not name it, so that one stays green. **A hole**, smaller than a table's.

### Capture bar - CaptureParseDto (CORE-UI-043, CORE-UI-047)

- **Field:** the chips the parser returns, and the duplicate offer.
- **Crosses at:** `CaptureAdapter.chips` -> `"chips"` (Contract.swift, captureParse) -> `CaptureParseDto.Chips`; the offer ->
  `DuplicateOffers`.
- **Test:** the bar's own sheet pins the four chips by name against `CaptureAdapter.chips` (the harness comment says so), and the sheet goes
  red if a chip is missing because each is required by its whole visible words. **Gap, not a hole.**
- **Sheet:** red on a missing chip; the duplicate offer is required by its sentence on `capture-bar-duplicate`.

### The Log's filter chips - EntryDto (CORE-UI-090)

- **Field:** each entry's kind and origin, which the filter chips count.
- **Crosses at:** the entry writer -> `EntryDto.Kind`, `Origin`, `Family`.
- **Test:** all three are named in C# tests.
- **Sheet:** the chips' counts come from the entries the harness supplies; a dropped `kind` would draw an empty chip row and `log-entries`
  requires its chips' words. **Gap.**

### Insights - InsightsDto (CORE-UI-107, CORE-UI-109, UI-INSIGHT-03, 07, 08, 09, 10, 12)

- **Field:** the chapters, their numbers and comparisons, the charts' series, and the forming state.
- **Crosses at:** `page.forming` (Contract.swift:548), `forming_note` (:549), `forming_workdays` (:550), `forming_of` (:551) ->
  `InsightsDto.Forming`, `FormingNote`, `FormingWorkdays`, `FormingOf`.
- **Test:** none of those four is named in any C# test. `Range` and `Chapters` are.
- **Sheet:** the forming state draws its own sentence, and the sheet that requires that sentence would go red; the counts inside
  `FormingWorkdays`/`FormingOf` are drawn as numbers no requirement names, so a dropped one would stay green. **A hole in the numbers, a gap
  in the sentence.**

### Settings - the source sheet, tickets and data (CORE-UI-127, CORE-UI-128, CORE-UI-130, UI-SET-10)

- **Field:** the sources list, the ticket classes, the log folder, its size and the latest backup.
- **Crosses at:** the settings writer -> the config DTOs; the folder, size and backup time arrive on the same payload.
- **Test:** the settings panes' rows are built by the harness from a preferences object, and no test binds the keys `folder_display`,
  `encrypted_at_rest` or `every_minutes`, all of which are on the uncovered list.
- **Sheet:** the panes require their row labels, which the harness supplies, so a dropped value draws a row with a blank value and stays
  green. **Holes, and the largest of them, because a blank folder path or backup time is a person seeing nothing where a fact should be.**

## What this pass does not claim

Rows whose subject is a *drawing* are not in this list at all, and for them a read picture is the right evidence. And for the rows above,
"test?" is about the C# binding only: a key the Swift side stops emitting is invisible to every test here, and the only instrument for that
is a run whose data makes the difference visible - which is what the sheets are for.
