# The core process and the bridge

The design for the piece that turns `Cadence.CoreBridge` from a client talking to nothing into a client talking to the
Mac's own code. Written before the code so the code has somewhere to be checked against.

## Why a separate process

On macOS the core is a library inside the app. On Windows the shell is C# and the core is Swift, so the core runs as its
own process and the contract is the boundary. That process is also the natural home for the long-running work the Mac's
app does in-process: housekeeping, the collector schedule and presence sampling.

## Transport

`Cadence.CoreBridge/PipeTransport.cs:72` opens a `NamedPipeClientStream`, so the C# side is the client and the core is
the server. The core process therefore creates the pipe and serves it, which is the opposite of the usual "app hosts,
helper connects" arrangement and is deliberate: the shell already owns the pipe name and the ACL
(`Cadence.Security/PipeAcl.cs:39`), so the core only has to open what it is told.

- Windows: a named pipe, name passed as `--pipe <name>`, created with the ACL the shell expects.
- Everywhere else, and for tests: `--stdio`, the same protocol on standard input and output. That is how the protocol is
  tested on a machine with no Windows, and it is the same code path.

## Framing

JSON-RPC 2.0, one object per line, exactly what `Cadence.CoreBridge/Wire.cs` speaks: string ids, `params` objects with
snake_case keys, `result` carrying the contract's own shape, `error` carrying one of the eight kinds the contract names.
A `$/cancel` notification with a request id cancels that request. Unknown methods answer `-32601`; a line that is not
JSON answers `-32700`. The core never writes anything but a protocol line to the transport; logs go to the store's log.

## The method table

49 calls, from `Cadence.CoreBridge/CoreBridge.cs`. Each one is answered by code that already exists; the bridge only
marshals. The Mac source named here is the file the work is already in, so the bridge adds no second implementation.

| Methods | Answered by |
|---|---|
| `day.get`, `day.state`, `day.story`, `day.history`, `day.streak`, `day.seal`, `day.reopen`, `day.declare`, `day.note.set`, `day.oncall.set` | `Sources/CadenceCore/Journal/{Journal,DayMechanics}.swift` — the same calls `Sources/cadence/DayCommands.swift` (`seal`, `reopen`, `history`, `streak`, `standup`) and `WriteCommands.swift` (`day`, `note`) make |
| `entry.log`, `entry.query`, `entry.history`, `entry.status`, `entry.update`, `entry.parse`, `inbox.list`, `inbox.accept`, `inbox.dismiss` | `Sources/CadenceCore/Journal/Journal.swift` (`log`, `dayView`), `Sources/CadenceCore/Parse/`, as `WriteCommands.swift` (`log`) and `ParseCommand.swift` use them |
| `plan.add`, `plan.list`, `plan.commit`, `plan.resolve`, `plan.suggest` | `Sources/CadenceCore/Journal/` plan calls, as `WriteCommands.swift` (`plan add|list|done|slip|drop`) uses them |
| `proof.export`, `proof.verify`, `proof.coverage`, `proof.witnesses` | `Sources/CadenceCore/Proof/{ProofExport,ProofVerifier}.swift`, as `ExportCommands.swift` (`export proof`) and `VerifyCommand.swift` use them |
| `backups.list`, `backups.restore` | `Sources/CadenceCore/Backup/Backups.swift` (`list`, `verify`), as `BackupCommands.swift` uses it |
| `config.get`, `config.set` | `Sources/CadenceCore/Config/ConfigStore.swift`, as `ConfigCommands.swift` uses it |
| `collectors.approve`, `collectors.run`, `collectors.status` | `Sources/CadenceCore/Collectors/`, as `CollectCommands.swift` (`run`, `approve`, `status`, `watch`) uses it |
| `presence.import`, `presence.sample`, `presence.spans`, `pause.get`, `pause.set` | `Sources/CadenceCore/Presence/`, as `PresenceCommands.swift` and `AppActionCommands.swift` use it |
| `findings.get`, `insights.get`, `summary.get`, `recap.get`, `recap.list`, `notifications.plan`, `day.story` | `Sources/CadenceCore/Findings/Findings.swift`, `Sources/CadenceLogic/` (the notification horizon and plan), the Mac's own projections |
| `store.facts`, `privacy.facts`, `housekeeping.run` | The store and the privacy model; `housekeeping.run` runs one `Housekeeping` pass, the same object the app starts at launch |
| the change stream | `Sources/CadenceCore/Store/StoreObserver.swift` and `StoreChangeDetector.swift`, which the Mac's app already uses to know when the store changed |

## Housekeeping gets its caller here

`CadenceLogic/Housekeeping/Housekeeping.swift` is in the port with tests and no product caller, which is the pattern the
owner warned about. On macOS it is started in `Sources/CadenceApp/main.swift:253`:

```swift
let housekeeping = Housekeeping(work: appWriter, agent: SMAppServiceAgentStatus(), clock: SystemClock())
housekeeping.start()
```

The Windows core process starts it the same way, with the Windows agent-status reader the port already has
(`CadenceLogic/Housekeeping/WindowsAgentStatus.swift`) in place of `SMAppServiceAgentStatus`. That is the whole change:
the same object, the same schedule, the platform's own agent check.

## What runs

Every one of the contract's 49 calls answers, and the two notifications the change stream needs are the transport's. The
check is the package's own `BridgeHarness` target (`core/Sources/BridgeHarness/main.swift`): it drives the real method table
through the real protocol against a real store, in the contract's own field names, and reads the answer the C# side would
read. It runs in CI on both platforms, `swift run --package-path core BridgeHarness` in the Linux core job and in the Windows
core job, and `core/scripts/build-harness.sh` builds and runs it on a box where the package manager will not do a second build.

44 checks, all passing on this build box: the day (get, state, story, declare, seal, reopen, history, streak), the plan
(add, list, resolve, commit, suggest), entries (log, query, update, history, parse), the Inbox, proofs (export with its own
seven checks, verify by path, witnesses, coverage), the summary, findings, insights and recaps, config read and written back,
pause, the notification plan, presence spans and a sample, backups, housekeeping, the store's facts, privacy, collectors, a
rebuild, and the protocol's own answers for an unknown method, a bad parameter and the restore this build refuses.

Two of those checks found real faults the type checker could not: an entry's events carry the subject `entry:<id>`, so
`entry.history` was asking for the wrong subject and answering nothing; and `proof.verify` wanted bytes when the shell sends a
path. Both are fixed, and both were found by running it rather than reading it.

## What is not built yet

Everything above is a design. The order it will be built in:

1. The protocol layer and its tests over stdio (framing, ids, cancellation, the three error codes).
2. The method table, area by area, each area landing with the C# test that exercises it against a real core process.
3. The named-pipe server, which only the Windows runner can prove.
4. Housekeeping started in the same process, with the doctor's `agent` check reading the same status.
