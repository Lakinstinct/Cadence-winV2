# CLI parity, items 13 and 14

Compared against `ashwingopalsamy/Cadence` at `b720f224`, by reading both trees' `Sources/cadence`.

## Command names

Every command name the Mac's CLI defines exists in `core/Sources/cadence`: 54 of 54, none missing. The check was
`grep -h 'commandName: "'` over both trees, sorted and compared, which leaves an empty "only in the Mac" list.

The port defines 11 names the Mac does not:

| Name | Why it exists |
|---|---|
| `plan edit`, `plan move` | The Mac's plan rows are edited in its interface; on Windows the CLI is the only place before Phase 4/5, so the earlier port added them. Kept by decision D-04. |
| `entry edit` | Same reason: no interface to edit an entry in yet. Kept by D-04. |
| `note` (day note, such as on call) | `Journal.note` in the core; the Mac sets the flag from its interface. Kept by D-04. |
| `parse` | The capture parser as a bridge call only, no ledger write. D-04. |
| `secret` | Named secrets in the Windows Credential Manager, the Keychain twin. No Mac counterpart because the Mac's Keychain needs no CLI. |
| `startup-task` (`setup startup-task --print/--apply/--remove`) | Task Scheduler registration; the Mac uses a launch agent. |
| `watch`, `import-spool`, `mark`, `delete`, `move` | The presence spool and the tray mark, which the Mac drives from its own processes. |

Each of these is an addition in the sense the owner set: it has no macOS counterpart, it is named here, and its reason
is recorded. D-04 in `docs/native-windows/DECISIONS.md` is the decision behind them.

## `--json`

`core/Sources/cadence/Output.swift` is byte-identical to the Mac's `Sources/cadence/Output.swift`. It defines the global
`--json` flag (`Output.swift:15`) and the canonical-JSON writer (`:34`), so every command that takes `OutputOptions`
prints one JSON object with `--json`, the same object the Mac prints. 17 of the 28 CLI source files take it; the rest are
support files (the context, the entry point, the output type itself).

## Item 13, in detail

- `cadence setup claude-code --print/--apply`: `Sources/cadence/SetupCommands.swift` is the Mac's file. The only
  difference in the file is that the port's `setup` command also lists `startup-task`, which the Mac has no use for.
- `cadence mcp`: `Sources/cadence/MCPCommand.swift` runs the server on stdin and stdout only, with no listener, opening
  the store per tool call — the Mac's design, and the same `CadenceMCP` target.

## What is not verified

None of these commands has run on this machine: the Swift package manager will not do a second build in a warm tree here
(`core/README.md`), so the CLI is built on the runner instead. The CI job "The Swift core and its tests" builds the CLI
and runs `cadence demo seed` and `cadence export proof` against a throwaway home, and the 117 `CadenceCLITests` run in the
same job. Until that job is green, this page is a source comparison and nothing more.
