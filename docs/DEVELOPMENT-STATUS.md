# Development status

## Phase

Phase 0: complete repository intelligence.

## Objective

Read both reference repositories in full and account for every macOS feature, screen, component, command, integration, table, migration, test and privacy guarantee, so that the Windows build starts from facts rather than from the specification's prose. Exit criterion from the master prompt: every discovered macOS feature is accounted for.

Order change from the owner on 19 December 2026: Phase 0 is the only phase this round, and it must go wider than the prompt's minimum. Nothing from Phase 1 onwards is started.

## Implementation completed

- Read the macOS reference in full: 437 Swift files, 283 under `Sources/` (49,686 lines) and 154 under `Tests/` (32,611 lines); 1,730 `@Test` declarations; 0 `XCTSkip`; 0 `TODO`/`FIXME` in `Sources/`.
- Read the earlier Windows attempt in full: the Swift core port, `CadenceLogic` (41 files, 5,720 lines, 188 tests), `windows-shell` (Rust, 1,011 + 146 lines), `windows-ui` (Rust, rejected toolkit), `web` (59 TypeScript files, rejected web shell), `packaging/windows`, its 14 documents and its skipped-test register.
- Counted and recorded: 23 day states, 24 mark states, 20 entry kinds, 7 families, 20 ledger event types, 7 tables plus `meta`, 8 settings panes, 6 first-run steps, 9 insights chapters, 173 SwiftUI views, 9 MCP tools, 2 resources, 3 prompts, 56 CLI command names, 4 envelope record types, 25 proof fixtures.
- Wrote the ten documents the prompt requires, with 98 feature rows, 154 UI rows and 214 component rows.
- Recorded the divergences found between `docs/SPEC.md` and the code, and the unfinished work in the earlier port.

## Files created

```
docs/native-windows/
├── MASTER-PLAN.md
├── FEATURE-PARITY.csv          (98 features)
├── UI-PARITY.csv               (154 surfaces and states)
├── COMPONENT-MAPPING.csv       (214 components: 173 views, 41 supporting)
├── API-MAPPING.md
├── DATABASE-COMPATIBILITY.md
├── SECURITY-MODEL.md
├── EXISTING-GAPS.md            (29 gaps: 15 in macOS, 14 in the earlier port)
├── TEST-MATRIX.md
└── DEVELOPMENT-STATUS.md
```

## Files modified

None. No production code was written in this phase, and no file in either reference repository was changed.

## Tests executed

None. This phase produced documents only. The reference suites were counted, not run: no macOS, Swift or .NET toolchain exists in the build environment, and the reference repository has no CI (`.github/` holds only an issue-template placeholder).

## Passed tests

Not applicable to this phase.

## Failed tests

Not applicable to this phase.

## Skipped tests and reasons

The reference repository has none. The earlier Windows attempt skips 27 tests on Windows; all 27 are enumerated by category in `TEST-MATRIX.md` section 4, with the twin or replacement each needs.

## Runtime verification evidence

None yet. Every claim in the ten documents is a fact read from source at a named path, with the counting method stated in `MASTER-PLAN.md` section 1. Nothing is a runtime result, and nothing here is `VERIFIED` in the prompt's sense.

## Remaining gaps

- 98 features, 154 UI states and 214 components are `NOT_STARTED`; that is the whole of Phases 1 to 12.
- Four decisions need an owner before Phase 1 can be more than scaffolding:
  1. Whether the C# layer renders state computed in Swift (recommended in `EXISTING-GAPS.md` part C) or recomputes it from raw rows. This decides the contract shape, which the frontend agent owns.
  2. Which packaging model is attempted first, because it decides whether the no-network promise can be OS-enforced (`SECURITY-MODEL.md` S-01).
  3. Whether the 27 skipped Windows tests are fixed or formally accepted as platform differences.
  4. Whether the Windows-only CLI commands added by the earlier port (`plan edit`, `plan move`, `entry edit`, `day note`, `parse`, `secret`, `mark`, `presence import-spool`, `setup startup-task`, `collect watch`) are kept, since each one either extends the ledger surface or duplicates it.
- Two things cannot be verified from this environment at all: anything requiring macOS (the reference behaviour itself, the 736 snapshot baselines' provenance beyond the files) and anything requiring a real Windows machine (sign-in triggering startup, BitLocker state for a standard user, real tray behaviour after an Explorer restart).

## Functional parity

0 of 98 feature rows implemented on Windows in this repository. The Swift core does run on Windows in the earlier repository, with 1,413 tests passing there, but that is not this build and is recorded only as prior evidence in `FEATURE-PARITY.csv`.

## Visual parity

Not measured. The reference baselines exist (736 PNG in `docs/snapshots/`, 710 of them in `suite/` at 1x and 2x). The earlier attempt measured 87.8 to 99.7 percent per screen with a pixel harness whose caveats are recorded in `EXISTING-GAPS.md` G-29.

## Next phase

Phase 1: the native solution foundation, on the owner's word. Nothing starts before he has read this report, per his instruction of 19 December 2026.
