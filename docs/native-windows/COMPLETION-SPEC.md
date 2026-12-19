# What 100% parity means, item by item

This is the definition the work is measured against. It is reported against item by item, never as a percentage, and a
status line is written only when the evidence behind it exists: a green run id, a capture committed under
`docs/screenshots`, or a passing named test.

The reference is the public macOS repository `ashwingopalsamy/Cadence` (Apache-2.0) at a pinned commit, cloned and read.
Never from memory, never from the older port's description.

## Screens and UI

1. **Eleven screens with every state wired.** Today, Log, Insights, Proof, Recap, Inbox, Settings, Panel, Tempo,
   WindowRoot, and the sheets. Each one carries its empty, first-run, failure and populated states, and each state is
   reachable through the app rather than drawn in a capture only.
2. **Tempo as a real view.** 49 poses, the hold-still gesture, and the Reduce Motion behaviour.
3. **76 sub-components present and bound to real store data.** No placeholders, no sample data. A component exists in the
   app because a screen instantiates it.
4. **Screenshots per screen at 100, 125, 150, 175 and 200 percent, in light and dark, committed under
   `docs/screenshots`.** This is evidence in the repository, not a report.
5. **`UI-PARITY.csv` rows move to done only when the screenshot comparison for that row exists.**

## Shell and platform

6. Tray icon; global hotkey Ctrl+Shift+C; the floating panel; open at login; notifications; housekeeping; sound cues from
   real files rather than placeholders.
7. Windows presence through `GetLastInputInfo` idle detection; day seal validation; day reopen with its history.
8. The first-run wizard's six steps walked end to end, and the `cadence doctor` equivalent.

## The order of work

The capture bar, the mark and the tray, the ten charts, first run, the five handlers - then the screens with all their
states, then the platform behaviours. Each piece is wired into its screen in the commit that adds it, each is captured,
and each parity row moves only with its capture.

## What "done" will look like in this repository

- Every one of the eight items above with its evidence named: a run id, a committed capture, or a named passing test.
- No row in `UI-PARITY.csv` marked done without a screenshot comparison behind it.
- No component in the tree without a screen that instantiates it.
