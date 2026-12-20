# Native Windows: the parity record

The interface inventory and the engine audit are one set of documents now, because the two halves are one tree. Where a
file here was written for one branch and the other branch had its own cut of the same thing, the two were merged rather
than chosen between, and each row says which cut it came from:

- `UI-PARITY.csv` has **343 rows**: the 154 surfaces and states measured against the nineteen parity items, plus the 189
  per-element rows from the interface inventory that were not already covered. The `source` column says which is which.
- `COMPONENT-MAPPING.csv` has **268 rows**: the 214 components mapped from the Mac's source, plus the 54 from the
  interface inventory. The `source` column says which is which.

Nothing in either file is `DONE`. A row moves only with a capture or a named passing test, which is the rule
`COMPLETION-SPEC.md` sets.

# Native Windows: UI parity inventory (Phase 0)

This folder is the Phase 0 record for the native Windows frontend. It is built only from the two repositories:
`ashwingopalsamy/Cadence` at `b720f224d4eee5b8f86fed16e295df8359684be5` (the macOS reference, "Cadence-main" in the
prompt) and `lakshanir8/Cadence-win` (the existing Windows attempt). Every row names the file that proves it.

## Files

| File | What it holds |
|---|---|
| `UI-PARITY.csv` | Every screen, surface, element and state, with its macOS source and its Windows equivalent |
| `COMPONENT-MAPPING.csv` | Every reusable component: SwiftUI primitives, inputs, states, the native XAML replacement |
| `DESIGN-TOKENS.md` | Every token with its exact value, plus the per-screen type roles and metrics |
| `MOTION-INVENTORY.csv` | Every animation: token, duration, curve, where it runs, and its Reduce Motion end state |
| `TRAY-MARK-STATES.csv` | The 24 menu-bar mark states and the exact geometry that draws them |
| `ICON-MAPPING.csv` | Every glyph the interface uses, and the vector replacement on Windows |
| `UI-RISKS.md` | Every difference from the Mac, and the mechanism that closes it. Nothing ends at "impossible" |
| `FONT-STRATEGY.md` | The faces: a bundled open rounded default, the Mac's faces when installed, a setting, and why a lookalike is labelled as one |
| `TRAY-MOTION.md` | How the mark's rise, seal, crossfade and breath run in the Windows tray, and the frame rate to expect |
| `CONTRACT-DECISIONS.md` | `Cadence.Contracts` first cut: the four answers, the settled points, and what the contract carries |
| `WORKFLOWS.md` | The two macOS workflows: the automatic capture, and the manual interactive session |
| `DEVELOPMENT-STATUS.md` | The phase status in the format the master prompt requires |

Two folders outside this one hold the recording harness that produces the reference the documents point at:
`.github/workflows/capture-macos-reference.yml` and `tools/mac-capture/` (see `tools/mac-capture/README.md`).

## How the inventory was made

1. Both repositories were cloned and read in full: 1301 files in the macOS repo, 2426 in the Windows repo.
2. `docs/SPEC.md` (2214 lines) was read end to end. It is the binding design document, and where it and the approved
   prototype differ the spec wins (`docs/SPEC.md`, section 4).
3. Every file under `Sources/CadenceUI` (1.4 MB, 21,706 lines) and `Sources/CadenceApp` (2,141 lines) was read for its
   components, states, geometry and motion.
4. Numbers here are read from the source, not estimated. Where a value is computed (the menu-bar palette's sRGB values,
   the dark-mode colour worlds), the algorithm is the source's own and the output is stated as computed.

## Counts

| Thing | Count | Source |
|---|---:|---|
| Day states | 23 | `Sources/CadenceCore/Day/DayStory.swift:9-29` |
| Menu-bar mark states | 24 (23 states plus discreet) | `Sources/CadenceUI/Mark/MarkForm.swift:147-195` |
| Surfaces | 7 (tray, panel, capture bar, window, sheets, notifications, first run) | `docs/SPEC.md` section 4 |
| Window sections | 7 (Today, Log, Insights, Recap, Proof, Inbox, Settings) | `Sources/CadenceUI/Window/WindowRoot.swift:9-12` |
| Settings panes | 8 | `Sources/CadenceUI/Settings/SettingsRows.swift:7-15` |
| Insights chapters | 9 | `Sources/CadenceUI/Insights/InsightsModel.swift` |
| Tempo poses | 49 | `Sources/CadenceUI/Tempo/TempoPose.swift:8-18` |
| Motion tokens | 11 | `Sources/CadenceUI/Tokens/CadenceMotion.swift` |
| Colour tokens | 19 neutrals and roles, 12 worlds, 9 bar hues, 6 work colours | `Sources/CadenceUI/Tokens/CadenceColor.swift` |
| Type tokens | 11 base, 40 screen roles | `Sources/CadenceUI/Tokens/CadenceType.swift` and the per-screen style files |
| Distinct SF Symbols | 27 | see `ICON-MAPPING.csv` |
| Distinct localised strings | 854 | counted over `Sources/CadenceUI` |
