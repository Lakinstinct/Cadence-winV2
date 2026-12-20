# Roadmap

The phase order the owner set, with what is actually true of each phase today. A phase is only marked done when the
evidence for every line of it exists; the evidence is named here and lives in the document or run it points at.

One tree: the interface's projects and the engine's are in this repository together and one workflow builds both from
one checkout. This record covers the data, integrations, quality and release half plus the shell and platform work; the
screens, tray, design system and charts are measured in `docs/native-windows/UI-PARITY.csv` and `COMPONENT-MAPPING.csv`,
which are now single files rather than one cut per branch.

| Phase | Items | State |
|---|---|---|
| 1, foundation | the native shell builds and launches | **Verified.** Run `50547089177`: the shell compiles on Windows, starts, shows its window (`hwnd=0x3008C visible=True`) and stays up, with no browser payload shipped. |
| 2, shell and platform | 6 to 8: presence and idle detection, day seal, day reopen, housekeeping, a doctor that checks the collector agent and the MCP server | **Partly.** Day seal and reopen are verified with a run (`CORE-PARITY-AUDIT.md`). The doctor's six integration checks have a run (`DOCTOR.md`): on an empty home they warn, and registering the MCP server flips that check to ok; the collector agent is checked through `schtasks` on Windows and says it does not apply elsewhere. Idle detection is `Cadence.Presence/IdleClock.cs` with unit tests but no run on a real session. Housekeeping is the Mac's code, present, not yet exercised. |
| 3, data and core | 9 to 11: store, backups, ledger, hashing, proofs, canonical JSON, ULIDs, `verify_proof.py` | **Items 9 and 11 verified, both directions.** Store at `%LOCALAPPDATA%\Cadence` (run `50547089177`), schema byte-identical, backups write/list/verify/retain with a run. A proof written by this core passes the Mac's own `tools/verify_proof.py`, and the Mac's 25 proof fixtures are accepted or rejected here exactly as they should be — two valid accepted, 23 tampered rejected with the reason each was tampered with (`PROOF-COMPATIBILITY.md`). Item 10's ledger, hashing and witness are the Mac's own files; seal, reopen and streak have a run. The CI job now does the same thing on a clean machine: it makes a proof with this core and verifies it with the Mac's `tools/verify_proof.py` at the pinned commit, which passes on run `50559326563` (step 10 of the core job), so item 11 has its CI half. Byte-identical proofs for the same store on both platforms is still open. The ledger has an outside check now: the conformance kit's three digests, computed from the contract in Python rather than from this tree, all match (`PROOF-COMPATIBILITY.md`), and the binary's import table carries no networking library (run `50615551729`, S-02). |
| 2b, the bridge | the contract between the C# shell and the Swift core: 49 calls and the change stream | **Answered end to end.** Every call answers, and the change stream pushes `store.changed` on the same connection with the sequence and time the shell's `ChangeStream.cs` already reads. The proof is the package's own `BridgeHarness`: 44 checks against a real store, `ALL PASS` in run `50563898673` (core job, step "The bridge harness") and on this box. On Windows the core now builds, answers a real bridge call and passes the same harness: run `50566984657`, job "The Swift core on Windows" on `windows-2022`, steps 6 to 9 all green. What is not done: the pipe's DACL is still the process default (`NOTICE-DEVIATIONS.md`), and `backups.restore` refuses because the Mac has no restore to port. |
| 4, screens | items 1 and 3 | **Not started.** 343 UI rows and 268 component rows are recorded, every one `NOT_STARTED`. No screen exists in the tree yet; six shared controls and the design system do. |
| 5, charts and Tempo | item 2 | **Not started.** The Tempo model is ported into `core/Sources/CadenceLogic`; nothing draws it. |
| 6, integrations | 12 to 14: collectors, `setup claude-code`, MCP over stdio, CLI with `--json` | **Source parity done, runs pending.** All 54 Mac command names exist, `Output.swift` is byte-identical, `setup claude-code --print/--apply` is the Mac's file (`CLI-PARITY.md`). The CI job builds the CLI and exercises it; the 117 CLI tests run there. |
| 7, quality | 15 to 17: 140+ tests, CI with the macOS reference job, README that agrees with state | **Mostly.** 1,412 Swift tests (the Mac's own) run in CI on a clean machine, plus 88 C# tests on `windows-latest`; the macOS reference is cloned at the pinned commit in the same job and its verifier is used. Run `50617469428` on `8eeae30` is the first to include the ledger conformance kit's three independently computed digests (`PROOF-COMPATIBILITY.md`). The Swift suite itself had only ever run on Linux; a step now runs it on Windows too, in commit `54d5f4a`, and it is waiting for its run. This file and `README.md` carry a state per line with its evidence. |
| 8, release | 18 and 19: signed installer, tag `v1.0` pinned to a Cadence commit, NOTICE | **Item 19 done**, `NOTICE-DEVIATIONS.md`. Item 18 is blocked on a code-signing certificate, which the owner is handling. Phase 12's installer is built and proven: run `50600787732`, job "The installer", every step green - it publishes the shell self-contained, builds the NSIS installer, installs it silently, checks both executables are present and distinct, runs the installed shell's own `--diagnostics` startup chain, and uninstalls. Nothing is signed; signing waits on the certificate. An upgrade and rollback exercise runs in the same job (run `50611533576`): 1.0.0, then 1.0.1 over it, then back to 1.0.0, with the store's marker surviving each move and the uninstall keeping it. Still open in this phase: the MSIX decision, which waits on Phase 9's isolation facts. |

## What is blocked, and on what

- **The signed release (18)**: a code-signing certificate. Everything up to signing can be built, and the installer work
  is Phase 12 of the master prompt.
- **Byte-identical proofs for the same store on both platforms**: needs the cross-platform fixture comparison, which
  needs a store built by the Mac's own code as a fixture. The Mac repository's test vectors are the starting point.

## What is a known nuisance, not a blocker

The Swift package manager will not do a second build in a warm `.build` on this project's build box, so the CLI is built
and tested on the CI runner instead (`core/README.md`). The core itself compiles here, and the harnesses link against its
object files, which is how the proof and behaviour runs were produced.
