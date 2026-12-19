# Database compatibility

The store is the product. Everything else can be rebuilt from it, and the proof format is only as strong as the ledger inside it. This document lists the schema exactly as shipped, the rules that must not drift, and every compatibility risk the Windows build takes on.

Sources: `CadenceCore/Store/Schema.swift` (the DDL and the only migration), `CadenceCore/Store/Schema.sql` (must stay identical to the Swift copy; a test enforces it), `CadenceCore/Store/Migrations.swift`, `CadenceCore/Store/SQLite.swift`, `CadenceCore/Store/SchemaTests.swift`.

## 1. Version

| Fact | Value |
|---|---|
| Schema version | `PRAGMA user_version` = 1 |
| Migrations shipped | 1 (`Schema.v1`); `Schema.currentVersion == migrations.count` |
| Newer schema handling | A binary refuses to write and reports `schemaTooNew` (`Migrations.checkWritable`) |
| Migration transaction | `BEGIN IMMEDIATE`, so two processes cannot both migrate |
| Projection tables (emptied and refilled by `cadence rebuild`) | `entries`, `plan_tasks`, `presence_spans`, `genai_sessions`, `genai_usage`, `days` |

The Windows core must ship the same `Schema.v1` byte for byte and the same migration runner. A Windows binary that opens a macOS store at version 1 must not migrate it, and a macOS binary that opens a Windows store at version 1 must not migrate it either. That is the whole compatibility contract: version 1 today, additive migrations later, never an in-place rewrite of a shipped migration.

## 2. Tables

### 2.1 `events` (the ledger, append-only)

| Column | Type | Constraints |
|---|---|---|
| `seq` | INTEGER | PRIMARY KEY, 1, 2, 3 … no gaps |
| `id` | TEXT | NOT NULL UNIQUE (ULID) |
| `v` | INTEGER | NOT NULL DEFAULT 1 |
| `at` | TEXT | NOT NULL, RFC 3339 UTC with milliseconds |
| `actor` | TEXT | NOT NULL: `app`, `cli`, `mcp`, `hook`, `collector:<name>`, `import:<name>` |
| `type` | TEXT | NOT NULL, one of the 20 event types |
| `subject` | TEXT | nullable |
| `data` | TEXT | NOT NULL, canonical JSON |
| `data_digest` | TEXT | NOT NULL, SHA-256 of canonical data |
| `prev` | TEXT | NOT NULL, hash of `seq-1` or 64 zeros for genesis |
| `hash` | TEXT | NOT NULL UNIQUE, SHA-256 of the canonical event envelope |

Triggers: `events_no_update`, `events_no_delete`, both `RAISE(ABORT, 'ledger is append-only')`.
Indexes: `events_subject(subject)`, `events_type_at(type, at)`.

The 20 event types (`Ledger/EventPayload.swift` `allTypes`): `ledger.genesis`, `day.started`, `day.ended`, `presence.span`, `day.declared`, `day.noted`, `plan.added`, `plan.updated`, `plan.resolved`, `plan.committed`, `entry.created`, `entry.updated`, `entry.status`, `day.sealed`, `day.reopened`, `witness.checkpoint`, `genai.session`, `genai.usage`, `ingest.run`, `config.classifier`.

### 2.2 `days`

| Column | Type | Constraints |
|---|---|---|
| `date` | TEXT | PRIMARY KEY (YYYY-MM-DD in the day's zone) |
| `tz` | TEXT | NOT NULL, the zone in force that day |
| `kind` | TEXT | NOT NULL DEFAULT `workday`: `workday`, `weekend`, `holiday`, `leave_planned`, `leave_unplanned` |
| `label` | TEXT | nullable |
| `first_activity` | TEXT | nullable |
| `last_activity` | TEXT | nullable |
| `focus` | TEXT | nullable |
| `note` | TEXT | nullable |
| `on_call` | INTEGER | NOT NULL DEFAULT 0 |
| `sealed_at` | TEXT | nullable |
| `seal_event` | TEXT | nullable, the event id of the current seal |
| `updated_seq` | INTEGER | NOT NULL |

### 2.3 `entries`

| Column | Type | Constraints |
|---|---|---|
| `id` | TEXT | PRIMARY KEY |
| `day` | TEXT | NOT NULL REFERENCES `days(date)` |
| `kind` | TEXT | NOT NULL, one of 20 entry kinds |
| `family` | TEXT | NOT NULL, one of 7 families |
| `title` | TEXT | NOT NULL |
| `occurred_at` | TEXT | nullable |
| `duration_s` | INTEGER | nullable |
| `quantity` | INTEGER | NOT NULL DEFAULT 1 |
| `ticket_key` | TEXT | nullable |
| `ticket_class` | TEXT | nullable: `assigned`, `self` |
| `links` | TEXT | NOT NULL DEFAULT `[]`, JSON array |
| `tags` | TEXT | NOT NULL DEFAULT `[]`, JSON array |
| `attrs` | TEXT | NOT NULL DEFAULT `{}`, JSON object |
| `origin` | TEXT | NOT NULL: `observed`, `collected`, `agent`, `self`; never changes |
| `source` | TEXT | nullable |
| `source_ref` | TEXT | UNIQUE, the collector idempotency key |
| `status` | TEXT | NOT NULL DEFAULT `accepted`: `proposed`, `accepted`, `dismissed`, `deleted` |
| `backfilled` | INTEGER | NOT NULL DEFAULT 0 |
| `after_seal` | INTEGER | NOT NULL DEFAULT 0 |
| `export` | TEXT | NOT NULL DEFAULT `include`: `include`, `digest`, `exclude` |
| `created_seq` | INTEGER | NOT NULL |
| `updated_seq` | INTEGER | NOT NULL |

Indexes: `entries_day(day)`, `entries_kind_day(kind, day)`.

### 2.4 `plan_tasks`

| Column | Type | Constraints |
|---|---|---|
| `id` | TEXT | PRIMARY KEY |
| `day` | TEXT | NOT NULL REFERENCES `days(date)` |
| `position` | INTEGER | NOT NULL |
| `title` | TEXT | NOT NULL |
| `ticket_key` | TEXT | nullable |
| `ticket_class` | TEXT | nullable |
| `estimate_min` | INTEGER | nullable |
| `origin` | TEXT | NOT NULL: `self`, `suggested`, `carried` |
| `carried_from` | TEXT | REFERENCES `plan_tasks(id)` |
| `status` | TEXT | NOT NULL DEFAULT `open`: `open`, `done`, `slipped`, `dropped`, `moved` |
| `reason` | TEXT | nullable |
| `reason_note` | TEXT | nullable |
| `linked_entries` | TEXT | NOT NULL DEFAULT `[]` |
| `planned_at` | TEXT | NOT NULL |
| `resolved_at` | TEXT | nullable |
| `created_seq` | INTEGER | NOT NULL |
| `updated_seq` | INTEGER | NOT NULL |

### 2.5 `presence_spans`

| Column | Type | Constraints |
|---|---|---|
| `id` | INTEGER | PRIMARY KEY (rowid) |
| `day` | TEXT | NOT NULL |
| `start_at` | TEXT | NOT NULL |
| `end_at` | TEXT | NOT NULL |
| `source` | TEXT | NOT NULL: `input`, `wake`, `unlock`, `powerlog`, `manual`, `collected` |

### 2.6 `genai_sessions`

| Column | Type | Constraints |
|---|---|---|
| `session_id` | TEXT | PRIMARY KEY |
| `tool` | TEXT | NOT NULL |
| `day` | TEXT | NOT NULL |
| `started_at` | TEXT | nullable |
| `ended_at` | TEXT | nullable |
| `end_reason` | TEXT | nullable |
| `project_alias` | TEXT | nullable |
| `models` | TEXT | NOT NULL DEFAULT `[]` |
| `turns` | INTEGER | nullable |

### 2.7 `genai_usage`

| Column | Type | Constraints |
|---|---|---|
| `day` | TEXT | NOT NULL |
| `tool` | TEXT | NOT NULL |
| `model` | TEXT | NOT NULL DEFAULT `*` |
| `source` | TEXT | NOT NULL |
| `sessions` | INTEGER | nullable |
| `requests` | INTEGER | nullable |
| `tokens_in` | INTEGER | nullable |
| `tokens_out` | INTEGER | nullable |
| `tokens_cache_read` | INTEGER | nullable |
| `tokens_cache_write` | INTEGER | nullable |
| `cost_micros` | INTEGER | nullable |
| — | — | PRIMARY KEY (`day`, `tool`, `model`, `source`) |

### 2.8 `meta`

`key` TEXT PRIMARY KEY, `value` TEXT NOT NULL.

## 3. Connection settings

Applied when a connection opens (`Store/SQLite.swift`): `journal_mode = WAL`, `foreign_keys = ON`, `busy_timeout = 3000`. A write that cannot take the lock within 3 s surfaces as exit code `3` and the "Your log is busy right now" card.

## 4. What "compatible" means here, precisely

| Property | Required on Windows | How it is proved |
|---|---|---|
| Same DDL | Identical tables, columns, defaults, indexes and triggers | Compare `sqlite3 .schema` output from a macOS-created and a Windows-created store; the schema text is also checked against `Schema.sql` by a test |
| Same `user_version` | 1 | Read from both stores |
| Same event hashes | Identical `data_digest` and `hash` for the same input | Scripted sequence run on both, hashes compared |
| Same canonical JSON | `cadence-c14n/1`, ASCII keys sorted, no floats, `\u00xx` for control characters, raw UTF-8 otherwise | `Tests/Vectors/c14n.json` (335 lines) passes on both |
| Same rebuild | `cadence rebuild` reproduces every projection byte for byte | Rebuild twice and diff; then diff macOS rebuild against Windows rebuild |
| Same refusal | A newer schema is refused with no writes | Open a version 2 store with both binaries |
| Same proof | A proof exported on either platform verifies with the other's verifier | 25 fixtures plus a round trip |

## 5. Compatibility risks, ranked

| ID | Risk | Why it matters | Mitigation | Test |
|---|---|---|---|---|
| D-01 | Divergent SQLite builds produce different query or collation behaviour | Search results and ordering could differ between platforms, and a projection diff would look like a bug | macOS links the system `libsqlite3` (`Sources/CSQLite/module.modulemap`), whose version varies with the OS; the earlier Windows port bundled SQLite 3.54.1 (`Sources/CSQLite/sqlite3.c`, `sqlite3.h`). Keep the bundled, pinned build on Windows and record its version in `BUILD-GUIDE`; keep `LIKE` usage as-is and assert search results on both | Search fixtures compared across platforms, with both SQLite versions printed |
| D-02 | WAL sidecar files (`-wal`, `-shm`) and Windows file locking | Antivirus, backup tools and OneDrive-style sync can break WAL; a network or synced folder is unsupported upstream | Data folder under `%LOCALAPPDATA%`, never a synced folder; `doctor` warns if the folder looks synced or network-mapped | Open the store in a synced folder and assert the doctor warning |
| D-03 | `VACUUM INTO` availability for backups | Backups are the recovery path | The bundled SQLite 3.54.1 supports it (3.27+); assert in CI | Create and restore a backup |
| D-04 | Time zone identifiers differ (`Asia/Kolkata` vs `India Standard Time`) | `days.tz` stores the zone; day boundaries, DST and the grace window depend on resolving it | Keep IANA ids in storage exactly as macOS writes them; .NET 6+ resolves IANA ids on Windows; assert resolution for every id a profile could hold | Time zone table test plus a DST transition day |
| D-05 | Path length and reserved names | Deep `%LOCALAPPDATA%` paths plus long profile names can exceed 260 characters | Keep the folder short, enable long path awareness in the manifest, test a long user name | Path test with a 200-character user profile |
| D-06 | ACL versus POSIX modes | Upstream checks mode 0600 on config, approvals and job files; Windows has ACLs | Store one rule: owner-only ACL, verified by `icacls`; `doctor` reads the ACL instead of the mode; the 7 mode-only tests get Windows twins (see `TEST-MATRIX.md`) | ACL tests, plus `doctor` on a folder with an inherited extra ACE |
| D-07 | Case-insensitive file system | Two paths differing only in case would collide; upstream never relies on that | No file name in the store folder is case-sensitive by design; assert with a test | Folder listing test |
| D-08 | Text encoding at the edges | Storage is UTF-8; console output on Windows can be code page dependent, which changes CLI output but not the store | Set UTF-8 output explicitly in the CLI on Windows; assert the bytes of `--json` output | CLI output byte comparison |
| D-09 | Integer precision in JSON | Cost and token values must stay exact; the canonical form forbids floats | Values stay integers within ±2^53; assert with the largest values in fixtures | Fixture with boundary integers |
| D-10 | Two writers appending at once | The chain is only safe if appends serialise | `BEGIN IMMEDIATE` around read-prev-then-append, as upstream; never append outside a transaction | Concurrency test: 5 processes, 200 appends, verify chain and rebuild |
| D-11 | Clock changes and DST | Recorded times and day boundaries shift | Store UTC `at` and per-day `tz`; recompute boundaries from the zone, never from the current offset | DST spring-forward and fall-back day tests |
| D-12 | Migration added later on one platform only | The other platform refuses the store, or worse, writes to it | Every migration lands in the shared Swift core, versioned once, tested on both platforms in the same CI matrix | A deliberately added v2 migration test on both |
| D-13 | Demo data reaching a production store | Sample data in a production path is a hard rule violation | `cadence seed` only writes to a home it created for the demo and refuses an existing non-empty store; the app never seeds | Test that seeding a real store is refused |
| D-14 | Store path inside a packaged app container | A packaged app cannot write `%LOCALAPPDATA%\Cadence` if it is virtualised | Decide packaging model in Phase 9; if virtualisation applies, keep the store outside the package and grant access explicitly | Write from the packaged app and read from the CLI |
| D-15 | Backup retention counts drifting | Recovery expectations and disk use | Reuse `Backups` unchanged: 14 daily, 8 weekly | Retention test with 22 backups |

## 6. Data the app must never touch outside the contract

* Nothing outside the seven subfolders (`cadence.db`, `config.json`, `spool/`, `jobs/`, `inbox/`, `exports/`, `backups/`, `logs/`).
* No second database, no second pause file, no shadow state file. The earlier port had two pause files (`state\capture-paused.json` and presence-win's `jobs\pause.json`) that were not synchronised; that is exactly the failure this rule prevents.
* The ledger is written only by the Swift core. The C# app has no SQLite package reference at all, and CI fails if one appears.
