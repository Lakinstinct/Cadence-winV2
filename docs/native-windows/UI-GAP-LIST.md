# The gap list, and the rule that keeps it honest

An audit of the older WPF port against the macOS file tree found five things missing there. They are the five things this
port must have, and they are listed here with the Mac source each one comes from and what has to exist on Windows.

## The rule this document exists to enforce

That port added sixteen section components, marked them done in a parity sheet, and never instantiated one: the screens
kept their own inline markup, so the components were decoration in a document rather than parts of the app. The rule here
is the opposite and it is not negotiable:

- A component is added to a screen in the same commit that adds the component.
- A parity row is done only when the screen it names renders that component and a capture shows it.
- A component with no caller is not progress; it is a row that will have to be un-marked later.

## The five

1. **The capture bar as its own surface.** Mac: `Capture/CaptureBarView.swift` and its model. On Windows: a top-level
   floating surface with its own field, its own submit, and its own state machine (idle, typing, saving, saved, failed),
   summoned by a hotkey that shows the bar rather than toggling the main window. A hotkey that raises the whole window is
   not the same feature and does not count.

2. **All ten charts.** Mac: `Charts/` - ConsistencyCalendar, DayShapeChart, StreakRoad, WeekBars, SplitBar, Strata,
   CountTiles, RhythmBand, SlipReasons, and ChartSupport (axes, ticks, labels, the shared scale). On Windows: each drawn
   as geometry from the same inputs, each with its own capture in light and dark.

3. **The mark and a real tray icon.** Mac: `Mark/MarkRenderer.swift`, `MarkForm.swift`, `StatusItemController.swift`. The
   model and the on-screen view exist here already. What does not: the tray rasteriser that turns a `MarkDrawing` into an
   HICON at the tray's DPI, and the status item itself. `SystemIcons.Application` is not an answer to any part of this.

4. **First run.** Mac: `FirstRun/FirstRunSpecimens.swift` and the first-run screens. On Windows: the first-run flow
   constructed and shown on first launch, with its steps as real views, and its specimens used as the capture inputs.

5. **Five handlers that were placeholders there.** Settings restore-from-backup, the panel's day-off action, proof
   verify-file, inbox edit, and the recap story overlay. Each one is a real behaviour with a visible result, not a
   disabled control.

## Order

Capture bar, the mark and the tray, the ten charts, first run, the five handlers - each wired into its screen in the same
commit, each captured by the harness, each parity row moved only with its capture.
