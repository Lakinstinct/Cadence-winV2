# The DONE rows whose subject is data arriving

The division that matters, from SHEET-INPUTS.md: a capture sheet proves that a view draws what it is given. For a row whose subject is a
value arriving from the core, that is half the proof, and the other half is a test on the crossing. This file is that list.

Each row says what the field is, where it crosses - the Swift member that writes it and the C# member that binds it - whether a test covers
the crossing, and what the sheet would do if the field were dropped. **A sheet that would stay green with the field dropped is a hole; one
that would go red is a gap that the run closes on its own.** Only the first kind needs a test written for it.

## Traced

### UI-TODAY-27 - the band's usual range, split at the median

- **Field:** the median of the usual range, per counted workday and for today.
- **Crosses at:** `UsualRange.median` (CadenceCore/Journal/Rhythm.swift:7), written as `"usual_median"` for each history point and for
  today's range (CadenceBridge/Contract.swift, the band function), bound by `BandPointDto.UsualMedian` and `TodayBandDto.UsualMedian`
  (Cadence.Contracts/DayDtos.cs:125 and :146).
- **Test:** yes - `WireTests.TheBandsMedianCrossesTheWire`, which also pins that an absent median binds null rather than zero (CAD0511W).
- **The sheet would stay green:** the harness builds its points with a median by hand, so a dropped field draws a flat ribbon and
  `today-band-chart` passes. The test is the only instrument, which is why it exists.

### UI-TODAY-15 - the picture under a metric card

- **Field:** the closed set of three pictures a card draws (blocks, a span bar, counts by family).
- **Crosses at:** `TodayMetric.picture`, written as `"picture"` (CadenceBridge/Contract.swift:117), bound by `DayMetricDto.Picture`
  (Cadence.Contracts/DayDtos.cs:85).
- **Test:** none. No C# test names `Picture`; the key `picture` appears in one test file for an unrelated reason.
- **The sheet would stay green:** the harness builds the card's DTO with its picture, so a dropped field leaves the card without its
  picture and the sheet's required words still pass. **This is a hole.**

### UI-TODAY-16 - the table twin of every card

- **Field:** the rows a card prints when it is read as a table.
- **Crosses at:** `card.rows`, written as `"table_rows"` (CadenceBridge/Contract.swift:115), bound by `DayMetricDto.TableRows`
  (Cadence.Contracts/DayDtos.cs:83).
- **Test:** none. No C# test names `TableRows`.
- **The sheet would stay green:** the harness writes the rows itself and `today-band-table` requires words that come from them, so a
  dropped field would draw an empty table under the heads - and the requirement names the heads, not the rows. **This is a hole.**

## Candidates, crossing not yet traced

These rows were picked because their subject is a value arriving from the core. Each needs the same three facts filled in before it can be
called a gap or a hole. Listed so the work is bounded rather than rediscovered.

- CORE-UI-030, CORE-UI-032, CORE-UI-033, CORE-UI-038, CORE-UI-040 (panel: the day's counts, a source behind, a tick)
- CORE-UI-043, CORE-UI-047 (capture bar: the parser's chips and the duplicate offer)
- CORE-UI-069, CORE-UI-075, CORE-UI-076, CORE-UI-077, CORE-UI-078 (Today hero states)
- CORE-UI-081, CORE-UI-082 (Today cards: day length, beyond the plan)
- CORE-UI-090 (Log: the filter chips' counts)
- CORE-UI-107, CORE-UI-109 (Insights: the AI chapter, the table twin)
- CORE-UI-127, CORE-UI-128, CORE-UI-130 (Settings: the source sheet, tickets, data)
- UI-PANEL-13 (the tick's count and undo)
- UI-INSIGHT-03, UI-INSIGHT-07, UI-INSIGHT-08, UI-INSIGHT-09, UI-INSIGHT-10, UI-INSIGHT-12 (chapters and charts)
- UI-SET-10 (the log folder, its size, the latest backup)
