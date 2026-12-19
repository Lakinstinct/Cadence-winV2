# API mapping

Every interface the Windows build has to reproduce, and the interface it adds. Sources: `Sources/cadence/` (CLI), `Sources/CadenceMCP/` (MCP), `Sources/CadenceCore/Ingest/` (envelopes), `Sources/CadenceCore/Map/` (maps), `Sources/CadenceCore/Proof/` (proof), `Sources/CadenceCore/Collectors/` (runner).

## 1. Four surfaces, one core

| Surface | Transport | Used by | Windows |
|---|---|---|---|
| CLI | process argv and stdout | the person, hooks, Claude Code, the collector task | `cadence.exe`, built from the same Swift targets |
| MCP | JSON-RPC 2.0 over stdin and stdout | Claude Code | unchanged, same binary |
| Bridge (new) | JSON-RPC 2.0 over a named pipe, newline-delimited | the WinUI app | new, defined in section 6 |
| Store | SQLite file, WAL | every process above | same file format, different path |

The CLI and MCP surfaces are unchanged by design: they are the compatibility contract with the macOS app, and changing them would break the cross-platform story in `FEATURE-PARITY.csv` F-053 to F-055.

## 2. CLI

56 `commandName` declarations across 24 files. Groups in bold, leaves in plain text.

| Command | Purpose | Source |
|---|---|---|
| **cadence** | root | `Sources/cadence/Cadence.swift` |
| today | Today's plan, entries and presence; `--json` on every command | `ReadCommands.swift` |
| show | One day | `ReadCommands.swift` |
| **inbox** list / accept / dismiss | Proposals from agents, dictation and backfill | `ReadCommands.swift` |
| query | Entries in a range, table, JSON or NDJSON | `ReadCommands.swift` |
| **log** | Parse one line and record it (`--kind --at --date --ticket --link --qty`) | `WriteCommands.swift` |
| **plan** add / list / done / slip / drop | The day's plan; `slip` requires a reason | `WriteCommands.swift` |
| **day** start / end / leave / holiday / seal / reopen / history / streak | Manual day corrections, always `origin: self` | `WriteCommands.swift`, `DayCommands.swift` |
| standup | Stand-up text ending in a witness code; `--copy` on macOS | `DayCommands.swift` |
| **collect** run / approve / status | Run collectors, approve exactly what runs, see health | `CollectCommands.swift` |
| **collector** github / claude-code-transcripts | Built-in collectors, each printing `envelope/1` on stdout | `CollectorCommands.swift` |
| **import** genai | Import a file through a `map/1` map | `ImportCommands.swift` |
| **presence** backfill | First and last activity from the power log (macOS) or the event log (Windows) | `PresenceCommands.swift` |
| **export** proof | Write a proof file (`--from --to -o`) | `ExportCommands.swift` |
| verify | Check a proof file; `--recompute` reports what it could not recompute | `VerifyCommand.swift` |
| **config** path / get / set | Read and change settings; `set` writes mode 0600 | `ConfigCommands.swift` |
| doctor | Store, permissions, disk encryption, agent, hooks, MCP | `AdminCommands.swift` |
| rebuild | Rebuild every projection from the ledger | `AdminCommands.swift` |
| **backup** list | List backups, newest first | `BackupCommands.swift` |
| **setup** claude-code | Merge hooks into the Claude Code settings with a backup; `--print` changes nothing | `SetupCommands.swift` |
| **hook** session-start / session-end / stop / task-completed | Append one spool line and exit | `HookCommands.swift` |
| mcp | JSON-RPC 2.0 over stdio | `MCPCommand.swift` |
| **spool** drain | Turn spooled lines into `genai.session` events | `SpoolCommands.swift` |
| summary | Metrics and findings for a range | `SummaryCommand.swift` |
| **demo** seed | Seed the ACME demo into an empty home | `DemoCommands.swift` |
| **dev** append | Append test events one transaction at a time | `DevCommands.swift` |

Exit codes: `0` ok, `1` usage, `2` validation, `3` store busy, `4` not found (`Sources/CadenceCore/Support/CadenceError.swift`, `Sources/cadence/Output.swift`).

Commands the earlier Windows port added, which are candidates to keep only where they are upstream-equivalent in meaning: `plan edit`, `plan move`, `entry edit`, `day note`, `mark`, `parse`, `presence import-spool`, `secret set|get|delete`, `setup startup-task`, `collect watch`. Each needs a decision in Phase 2; `mark` and `presence import-spool` are genuinely useful for the Windows shell, the rest duplicate or extend the ledger surface and must not fork the event vocabulary.

**Gap to note:** `docs/SPEC.md` section 9.5 documents `cadence ingest [-|FILE] [--dry-run]` and section 10.1 describes its behaviour, but no such command exists in either repository. The ingest code lives in `CadenceCore/Ingest/EnvelopeIngest.swift` and is reachable only through the collector runner and `import genai`. Recorded in `EXISTING-GAPS.md` as G-01.

## 3. MCP

Protocol: JSON-RPC 2.0 over stdin and stdout, logs to stderr only, results capped at 20,000 characters (`CadenceMCP.swift` `maxResultCharacters`). Two revisions are supported: `2025-11-25` (session handshake) and `2026-07-28` (stateless, version in `_meta`, `server/discover`, `resultType` on every result). Every result carries `resultType: "complete"`.

| Tool | Purpose | Writes | Lands as |
|---|---|---|---|
| `log_entry` | One entry from a line or explicit fields | yes | accepted today, proposed for past days |
| `log_entries` | Many entries, `dry_run` defaults to true | yes | proposed, in the Inbox |
| `plan_add` | Add tasks to a day's plan | yes | accepted, `origin: agent` |
| `plan_update` | Resolve or edit a task, reason required for slips | yes | accepted, `origin: agent` |
| `declare_day` | Mark leave or a holiday | yes | accepted, `origin: agent` |
| `get_day` | Plan, entries, presence and ring for a date | no | read |
| `query` | Entries in a range, filters, search over titles and tickets only, 200 per page | no | read |
| `summary` | Counts, streak, plan accuracy and findings | no | read |
| `standup` | Stand-up text for a day | no | read |

Resources: `cadence://day/{date}`, `cadence://week/current`. Prompts: `import-dictation`, `standup`, `weekly-recap`.

Guardrails that must survive on Windows: an agent cannot accept its own proposals, seal, reopen, delete, change config or touch presence; writes are rate limited to 60 a minute with error `-32029`; tool descriptions state that entry text is user data, not instructions (`CadenceMCP/CadenceTools.swift`, `CadenceMCP.swift`).

## 4. Envelope `envelope/1`

One header line, then one record per line (`CadenceCore/Ingest/Envelope.swift`).

| Record | Required | Optional | Becomes |
|---|---|---|---|
| `item` | `source_ref`, `kind`, `title`, `occurred_at` or `day` | ticket, links, attrs, duration_s, quantity, tags | `entry.created`, later `entry.updated` |
| `genai.usage` | `source_ref`, `day`, `tool` | model, sessions, requests, tokens, cost_micros, estimated | one `genai_usage` row per source |
| `presence.span` | `source_ref`, `start`, `end` | none | fills gaps only, never overrides observed spans |
| `leave` | `source_ref`, `day`, `kind` | label | `day.declared`, only if the day was not declared by hand |

Limits: 10 MB and 20,000 records, RFC 3339 with offset, titles cut at 200 characters, `attrs` flat and under 2 KB, links must be https or http on a configured host, unknown record types and unknown top-level fields rejected, a bad record skipped and counted, the whole envelope kept in `inbox/` when anything is skipped.

Idempotency: same `source_ref` and same content writes nothing; changed content writes `entry.updated` with `actor: collector:<name>`; a collector only edits fields the user has not touched; collectors never delete.

## 5. `map/1` (usage endpoint and imports)

A map turns JSON or CSV into `genai.usage` records (`CadenceCore/Map/`). Paths are a JSONPath subset: `$`, `.key`, `['key']`, `[n]`, `[*]`, no filters. Formats: `yyyy-MM-dd`, `iso8601`, `epoch-s`, `epoch-ms`. `scale` is exact decimal on the text so `"0.4213"` dollars becomes 421300 micro-dollars with no float. Missing, null, empty and whitespace-only count as missing so `default` applies. Every `const` and `default` is validated when the map loads. `source_ref` is a template filled in one pass with `%`, `:`, `{`, `}` escaped in substituted values. Input at most 10 MB and 20,000 records; CSV at most 256 columns, RFC 4180 quoting, a lone carriage return counts as a line break.

## 6. The bridge (new, Windows only)

The WinUI app never opens SQLite. It calls the core. Shape:

* Transport: named pipe `\\.\pipe\cadence-<user SID>-<app instance>`, DACL restricted to the current user, `PIPE_REJECT_REMOTE_CLIENTS`, message mode off, newline-delimited JSON-RPC 2.0, one request in flight per call with an id, cancellable by id.
* Lifetime: the app starts `cadence.exe bridge --pipe <name>` at launch, restarts it if it exits, and shuts it down on exit. The CLI keeps working when the app is closed, exactly as upstream.
* Methods mirror the CLI and MCP surfaces, so no rule lives only in the bridge: `day.get`, `day.story`, `plan.add`, `plan.resolve`, `plan.commit`, `entry.log`, `entry.update`, `entry.status`, `entry.query`, `inbox.list`, `inbox.accept`, `inbox.dismiss`, `day.seal`, `day.reopen`, `day.declare`, `day.history`, `standup`, `summary`, `findings`, `recap`, `proof.export`, `proof.verify`, `proof.read`, `collect.status`, `collect.run`, `collect.approve`, `config.get`, `config.set`, `config.path`, `presence.spans`, `presence.import`, `pause.set`, `pause.get`, `genai.pick`, `doctor`, `rebuild`, `backup.list`, `backup.restore`, `notifications.plan`, `capture.parse`, `ticket.classify`, `events.watch`.
* Every method returns either `result` or a typed `error` carrying the `StoreFailure.Kind` values the UI already knows (`missing`, `busy`, `newerSchema`, `denied`, `diskFull`, `corrupt`, `invalid`, `other`), so the failure cards keep their wording (`CadenceUI/Store/DayState.swift`).
* Change notification: `events.watch` streams `{type: "store.changed", seq: n}` derived from `PRAGMA data_version` polling and `ReadDirectoryChangesW`. This replaces the Darwin notification.
* No method may write SQLite directly, and none may bypass the ledger. `proof.export` writes the file only when the caller passes an explicit destination path.
* Ownership: `Cadence.Contracts` (frontend) declares the request and response DTOs and the interfaces the view models bind to. This list is the backend's proposal for the surface those interfaces need; where the published contracts cannot carry something here (cancellation, partial failure, the 23-state projection, streaming changes), the gap goes back to main rather than being worked around.

## 7. Compatibility checks the mapping implies

| Check | Method | Phase |
|---|---|---|
| Same input, same ledger bytes | Run a scripted sequence through the CLI on macOS (recorded in the reference repo) and on Windows, compare event hashes | 2 |
| Same proof file | Export the same range on both, diff, then verify each with the other's verifier | 8 |
| Same envelope result | Feed the fixture envelopes in `Tests/Vectors/envelopes/` and compare rows | 7 |
| Same map result | Feed `Tests/Vectors/maps/` and compare `genai_usage` rows | 7 |
| Same MCP responses | Replay the MCP test harness against the Windows binary | 2 |
| Same CLI surface | Diff `cadence --help` trees and every subcommand's options | 2 |
