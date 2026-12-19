# Development status

## Phase
Phase 0, complete repository intelligence. Frontend half: every screen, component, token, mark state, animation and
visual risk. Backend half (core documents, solution foundation and later phases) belongs to the other agent.

## Objective
Account for every discovered macOS feature in the interface before a line of Windows code is written, so that parity can
be measured rather than claimed. The owner's instruction for this pass: "First with Phase 0 complete parity then report me
a to z nook and corner."

## Implementation completed
- Both repositories cloned and read: `ashwingopalsamy/Cadence` at `b720f224` (1301 files, 736 snapshots) and
  `lakshanir8/Cadence-win` (2426 files).
- `docs/SPEC.md`, 2214 lines, read end to end; `Sources/CadenceUI` (21,706 lines) and `Sources/CadenceApp` (2,141 lines)
  read for components, states, geometry and motion.
- 193 parity rows across 15 surfaces, each with its macOS source and Windows equivalent.
- 54 components mapped to native WinUI replacements.
- Every token transcribed with exact values, including the 40 screen type roles that are not in the shared token file.
- The menu-bar palette computed from the source's own OKLCH algorithm, because Windows has no OKLCH, with the contrast
  ratio of each of the 36 values stated.
- The dark-mode colour worlds computed from the source's 16% mix rule.
- 24 tray mark states, 22 motion behaviours, 27 glyphs, and a risk list that separates what is impossible from what is
  merely hard.
- The first cut of `Cadence.Contracts`, at the backend agent's request, which is Phase 1 work done early: 51 calls,
  `Cancel`, the change stream, the eight errors, the closed sets and the DTOs, compiled and tested here (10 tests), with
  the four open points answered and the seven disagreements listed in `CONTRACT-DECISIONS.md`.
- A recording harness for the reference itself, since his instruction is that the reference be the app running, not
  stills: a macOS workflow that builds the app from source, redraws every screen and state, renders filmstrips for the
  mark and Tempo animations frame by frame, probes real window and video capture on the runner, and fails with evidence
  if the runner cannot show a window.

## Files created
- `docs/native-windows/README.md`
- `docs/native-windows/UI-PARITY.csv`
- `docs/native-windows/COMPONENT-MAPPING.csv`
- `docs/native-windows/DESIGN-TOKENS.md`
- `docs/native-windows/MOTION-INVENTORY.csv`
- `docs/native-windows/TRAY-MARK-STATES.csv`
- `docs/native-windows/ICON-MAPPING.csv`
- `docs/native-windows/UI-RISKS.md`
- `docs/native-windows/DEVELOPMENT-STATUS.md`
- `.github/workflows/capture-macos-reference.yml`
- `tools/mac-capture/Frames.swift`
- `tools/mac-capture/probe-gui.sh`
- `tools/mac-capture/manifest.py`
- `tools/mac-capture/README.md`

## Files modified
None. This phase adds documents only; no source of either reference repository was changed.

## Tests executed
No application code exists yet, so there is no test suite to run. Three checks were run on the work itself:
1. The OKLCH to sRGB algorithm was reimplemented from `Tokens/CadenceColor.swift:200-234` and run for all nine hues on all
   four bars; the results are the table in `DESIGN-TOKENS.md` section 4.
2. The dark-mode world colours were computed from the 16% mix rule in `Tokens/CadenceColor.swift:120-127`.
3. Every CSV was parsed back with a CSV reader to confirm a uniform column count and no broken quoting.

## Passed tests
1. Passed. The computed light-bar contrast lands at 3.49 to 4.01, against the spec's claim of "3.5 to 4.0"
   (`docs/SPEC.md` 4.1). Dark bars land at 7.63 to 8.31, against "about 8". The one deviation, green at 3.49, is
   recorded rather than rounded away.
2. Passed. Twelve worlds computed, four of them night worlds left unchanged.
3. Passed. `UI-PARITY.csv` 193 rows by 10 columns, `COMPONENT-MAPPING.csv` 54 by 11, `MOTION-INVENTORY.csv` 22 by 11,
   `TRAY-MARK-STATES.csv` 24 by 12, `ICON-MAPPING.csv` 30 by 8, every row the same width.

## Failed tests
None.

4. `probe-gui.sh` and `manifest.py` were syntax-checked here (`bash -n`, `ast.parse`); neither can run without macOS, so
   their first real run is on the runner.

## Skipped tests and reasons
No interface test was run because there is no Windows interface yet, and none can run on the machine this report was
prepared on: it is Linux with no Windows toolchain, and WinUI 3's build refuses there (`MrtCore.PriGen.targets` needs
`Microsoft.Build.Packaging.Pri.Tasks.dll`, which ships only with the Windows SDK). Compilation and screenshots are
deferred to a windows-latest runner.

## Runtime verification evidence
None yet, and none claimed. What exists is source evidence: 736 reference snapshots at known sizes per screen, which is
the material the visual comparison will run against once there is a Windows build to capture.

## Remaining gaps
- No Windows build exists, so no row is `IMPLEMENTED` or `VERIFIED`; every row is `NOT_STARTED` by definition.
- The four decisions are answered and recorded, and they override my recommendations: the icons are the repository's own
  artwork redrawn where needed (not Lucide); the type is the Mac's faces with a bundled open rounded default and a
  setting, stated plainly as a substitute when it is one; high contrast keeps the palette and thickens strokes, against
  the Windows default; and the tray keeps the Mac's motion through a layered overlay rather than falling back to a still
  mark. `UI-RISKS.md` is now a list of mechanisms, and no row ends at "impossible".
- The macOS reference has no captures above 100% or below 200% scaling, so those comparisons must be captured on
  Windows and reviewed by eye.
- The recording harness has not run yet: it needs a push to a repository with Actions, which this machine cannot do. Its
  first run reports what a macOS runner can and cannot capture, and that result is evidence either way.
- The backend half of Phase 0 (feature parity, API mapping, database compatibility, security model, test matrix) is the
  other agent's.

## Functional parity
Not started. 0 of 193 interface rows implemented, 0 verified. The inventory is complete, the implementation is not
begun, and no claim of parity is made.

## Visual parity
Not measured. No Windows pixels exist to compare. The measurement plan is fixed: the 736 reference images, matched by
state, theme and width, with component geometry, text alignment, colour, spacing, icon geometry and conditional states
measured separately, and large blank backgrounds excluded so similarity is not inflated.

## Next phase
Phase 3, the design system. The four decisions are answered, so the face and the icons are settled in principle: the
first Phase 3 step is the font measurement in `FONT-STRATEGY.md` (weight coverage, tabular figures, metrics against the
references, per-face tracking corrections) and the icon set drawn from the repository's own artwork, because both decide
how every screen looks.

## Phase 3, in progress: what is drawn, what is proven
The design system has two halves, and they are at different stages. The half that can be tested anywhere is done and
tested here; the half that needs WinUI is written but has never been compiled, because this machine has no Windows
toolchain and WinUI's build needs the Windows SDK.

Tested on Linux, 63 design-system tests and 10 contract tests:
- The token layer: 11 base type roles and 40 screen roles, colour worlds, bar hues, motion curves, the mark's geometry.
- The icon set: 27 glyphs generated from `assets/icons/*.svg` into `IconSet.cs`, with the path parser (`SvgPath`) that
  turns those strings into commands, including the arc flags and the smooth-curve mirroring.
- The mark: `MarkDrawing` builds every state on every bar, and `MarkGeometry` holds the arc maths both renderers use.
  Its arc endpoints are asserted against the numbers in the reviewed previews, so the Windows renderer starts from
  points that have already been seen.
- The capture pipeline's non-UI half: `PngWriter` writes a real PNG (checked chunk by chunk, and decoded by an
  independent decoder), and `PixelCheck` fails a flat, transparent or nearly-empty render so a blank capture cannot
  pass as a drawing.

Written, not yet compiled anywhere: `Cadence.UI` (theme brushes, the typeface resolution, `GlyphView`, `MarkView`) and
`Cadence.UI.CaptureHarness`, which draws the mark on both bars and both high-contrast variants, the glyph set at 24 and
16, and a specimen of every type role, then writes `verdict.txt` beside the images. The windows-latest workflow is the
only place these compile; until it is green, none of this half is claimed as built.

Two facts worth recording: Windows App SDK 1.7.250606001 and SDK BuildTools 10.0.26100.1742 are both real, published
versions (checked against nuget.org, not assumed), and the harness carries the Windows App SDK runtime beside its own
executable (`WindowsAppSDKSelfContained`) so the runner needs nothing installed.

## The macOS reference is drawn, not photographed
Screen capture on a hosted macOS runner is blocked by a consent click no workflow can make, proven on the runner rather
than assumed. The reference is therefore produced by the app's own XCTest snapshot target
(`Tests/CadenceUITests/Snapshots`), which draws every view through SwiftUI's ImageRenderer and, for the few controls
ImageRenderer cannot draw, through a window that is never shown. No display, no permission, and the real views doing the
drawing rather than a reimplementation.

`tools/mac-capture/coverage.py` is the contract: 710 renders across 11 surfaces, each in light and dark at 1x and 2x, and
a run that draws fewer fails instead of passing quietly. `probe-gui.sh` stays in the tree as the record of what was tried
and is no longer run.

## The reference run, and what it exposed
The first green run drew 710 renders across 11 surfaces. Three things it found, all now fixed:

- **Filmstrips drew nothing.** `Frames.swift` was written against an older shape of the Mac's Tempo API: the beat period
  is whole milliseconds per beat there, so `beat * period / 1000` was a `Double` times an `Int`, and `TempoSpec` no
  longer takes a `moves` argument because the pose alone decides how it moves. Both are corrected against the pinned
  commit's own source, and every other symbol the file uses was checked against that source too.
- **A missing filmstrip read as green.** The step piped `swift test` into `tee`, so the pipeline's status was the tee's,
  and the filter named the suite `Snapshots.frames` while the suite is `Snapshots.Frames`, so no test ran at all. The
  step now runs without a pipe, fails on a non-zero exit, and fails on zero frames.
- **The comparison refused to run.** The runner has Reduce Motion and Reduce Transparency on, and every view draws
  differently under them. The workflow now writes the five display settings off, restarts `cfprefsd`, and then asks
  NSWorkspace - the same source the app's own guard reads - whether it worked. `check-snapshots.sh` decides honestly: a
  real difference fails the run, and a comparison that could not run because of the runner's settings is written to
  `EXEMPTION.md` and warned about, never counted as a match. All three branches were exercised against stand-in logs
  here: settings-only failure exempts, any other failure exits 1, and a clean-settings failure exits 1.

## Why Today is the only surface with an uneven scale split
Today is 184 renders at 1x against 46 at 2x. That is deliberate and comes from the Mac repository's own suite: the 23 day
states at full width are drawn at 1x and 2x (46 files each, both themes), while the three narrower widths - wide, narrow
and compact - are drawn at 1x only, which is where the 138 extra 1x files come from. The narrower renders exist to prove
the layout at each width, and a 2x render of a narrow layout is the same layout at twice the pixels, which the full-width
2x renders already prove. Nothing is missing from the evidence; the split is uneven because the question each group
answers is different.

## A compile check that runs here
Three rounds of WinUI errors reached the runner before this existed: a namespace that did not hold the type, a member that
did not exist, a name that meant two things. Each cost a full CI run to discover, which is the wrong way round.

`tools/winui-check/compile.sh` closes that loop. The Windows App SDK's own build step cannot run on a non-Windows host
(its resource-index task is a Windows binary), but its reference assemblies are ordinary .NET assemblies, so the script
calls the C# compiler directly and type-checks `Cadence.UI` and the capture harness against the real SDK surface. It
restores the packages, builds the three projects that build anywhere, and then compiles both WinUI projects, printing
each error with its file and line.

It was checked against the errors it is meant to catch: with the two faults the runner found put back in, it reports
`CS1061 'UISettings' does not contain a definition for 'HighContrast'` and `CS0103 The name 'FontWeights' does not exist`,
exactly as the runner did. With them fixed it passes both projects. It also found one error of its own before the runner
saw it: `Program.cs` named its lambda parameter `_`, so `_ = new HarnessApp();` was an assignment to the parameter rather
than a discard, and the callback's return type no longer matched.

Run it before every package: `tools/winui-check/compile.sh`.

## The SDK is pinned, and the gate checks more than the compiler
The first Windows build that got past the C# failed in MSBuild instead: the runner picked SDK 11.0.101 out of the twelve on
the image, and Windows App SDK 1.7's resource-index task looks for its tasks in a path that only exists in the 10.x layout.
`global.json` now pins 10.0.405 with `rollForward: latestPatch`, so a newer patch of the same band is allowed and a newer
band is not, and the workflow fails immediately with a plain message if the pin did not take effect rather than failing
later inside a package.

`tools/winui-check/project-checks.py` widens the gate past type-checking, to the three project-level things a compiler
cannot see:
- the SDK pin exists, is `latestPatch`, and is the version actually resolved here;
- every project evaluates, with the properties it is supposed to have (`UseWinUI`, `WindowsPackageType`, `OutputType`,
  `WindowsAppSDKSelfContained`, the framework), checked with `dotnet msbuild -getProperty`, which works on any host;
- the gate's own restore project asks for the same Windows App SDK version the real projects ask for, so the gate cannot
  drift into passing things the real build would reject.

Each check was tested against the failure it exists for: a wrong pin, a framework that drifted, and a package version
bumped in one project but not the others are all reported and fail the gate.
