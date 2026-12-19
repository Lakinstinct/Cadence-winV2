# Phase 2 plan: the Swift core behind the bridge

Written before any Phase 2 code, so the work starts from the owner's gap list rather than from a fresh reading of the
plan. Every claim below is either a file path read in the earlier Windows port (`Cadence-win-main`, head `f6923f3`) or
marked as still to check.

## What the owner requires on the core side

None of these is optional, and none counts as done because a class with the right name exists:

1. **Canonical JSON (C14N) and ULID ids.** Without both, a proof rebuilt on Windows cannot match a macOS proof byte for
   byte, and the ledger claim is not real.
2. **Envelope ingest.** The schema tables are not enough; the envelope has to be ingested.
3. **The real findings engine**: missing logout, GenAI mismatch, plan overflow. Not a one-rule placeholder.
4. **Real presence**: PowerLog and a presence machine with a real scan behind them, not empty classes.
5. **Notification horizon and plan**, including the 17:30 wrap-up. Not a single balloon helper.
6. **A doctor** that actually checks the collector agent and the MCP server instead of printing ok.

And one rule about shape: the earlier WPF port added 16 screen components, marked them done, and nothing ever
instantiated them. If a component is added here, something calls it in the same commit.

## Where the earlier port stands, read today

| Requirement | What exists | State |
|---|---|---|
| C14N | `Sources/CadenceCore/C14N/{Canonical,JSONParser,JSONValue}.swift` | Present. Not yet compared against the Mac's canonical form byte for byte; that comparison is the acceptance test. |
| ULID | `ULIDGenerator` used throughout the CLI (`Sources/cadence/CLIContext.swift:54`, `ImportCommands.swift:43`, `CollectCommands.swift:31`, `DemoCommands.swift:31`) | Present. Needs a cross-platform id test: same clock and same seeded random source must produce the same ULID on macOS, Linux and Windows. |
| Envelope ingest | `Sources/CadenceIngest/CadenceIngest.swift` | Present as one file. Whether it covers every envelope the Mac writes is unchecked; that is the first read of Phase 2. |
| Findings | `Sources/CadenceCore/Findings/Findings.swift` | One file, and a search for the three named rules (missing logout, GenAI mismatch, plan overflow) found only GenAI percentage arithmetic. Treat as a partial port until each rule is found or written. |
| Presence | `Sources/CadenceCore/Presence/{PowerLog,PresenceEngine,PresenceMachine,PresenceSpool}.swift` | Four files, so not empty classes. Whether the scan behind them is real is unchecked. |
| Notification horizon and plan | `CadenceLogic` (`NotificationHorizon.swift`, `MilestoneTracker.swift` seen compiling) | Present. The 17:30 wrap-up specifically is unchecked. |
| Doctor | `Sources/cadence/AdminCommands.swift`, `Cadence.swift` | A `doctor` command exists. Whether it checks the collector agent and the MCP server, rather than printing ok, is unchecked. |

Nothing in this table is `VERIFIED`. Each row becomes `IMPLEMENTED` when the code is in this repository and its tests
pass, and `VERIFIED` only with a recorded run.

## How Phase 2 is built and checked

- **Local build loop.** A Swift 6.2 Linux toolchain runs on the build machine, and `CadenceCore` compiles there in about
  95 seconds from a clean `.build`. That gives a real compile and test loop for the core without waiting for a runner.
  The package is already Linux-and-Windows safe: vendored SQLite, a Credential Manager shim for Windows, Crypto from
  swift-crypto.
- **What only the runner can prove.** Anything that touches Windows: the named pipe transport, Credential Manager, the
  AppContainer work in Phase 9, and the shell itself.
- **Transport.** The bridge speaks JSON-RPC 2.0, one object per line, over a named pipe on Windows. The same line
  protocol over stdio lets the C# tests drive a real core process on Linux, so the contract is proven against the real
  core rather than against the test double.
- **Cross-platform proof.** The acceptance test for Phase 2 is the one the owner named: the same scripted sequence of
  operations, run on macOS and on Windows, must produce identical ledger hashes and identical proof files.

## Order of work

1. Bring the Swift package into this repository as `core/`, unchanged where it already works, with the vendored SQLite
   and the Windows shims.
2. Read the Mac's envelope, findings and presence sources against the port and write down every difference before
   changing anything.
3. Add the `bridge` command: JSON-RPC over the named pipe, the 50 contract calls, cancellation, the change stream.
4. Fill the findings rules, the notification plan and the doctor against the Mac's behaviour, each with tests.
5. Prove the contract against the real core from the C# side, and record the cross-platform comparison.
