# Core parity audit

What the Swift core in `core/` has, compared against the macOS source itself rather than against a description of it.

## The reference

`ashwingopalsamy/Cadence`, the public macOS repository, Apache-2.0. Cloned at
`b720f224d4eee5b8f86fed16e295df8359684be5` ("T4.17, T4.18: tick"). Fetched again on 20 December 2026: the remote's head
is the same commit, and the working tree is clean, so the comparison is against the real current source.

## Method

`diff -rq` of `Sources/CadenceCore` between the two trees, then a per-file diff line count and a count of platform
references (`Windows`, `PlatformFS`, `#if os(Windows)`, `Win32`, `CredMan`) in the port's copy of each file. A file with
differences and no platform reference is a candidate for a real divergence and was read by hand.

## Result

31 differences. Two files are identical where it matters most: **`Store/Schema.swift` and `Store/Schema.sql` are
byte-identical**, so the store's schema, tables and columns are the Mac's, which is what item 9 asks for at the schema
level.

| Diff lines | Platform refs | File | Reading |
|---:|---:|---|---|
| 97 | 17 | `Integration/ClaudeCodeIntegration.swift` | Platform shim: hook paths and transcript locations per platform. Needs a read for the hook behaviour itself. |
| 62 | 6 | `Integration/FileVaultCheck.swift` | Platform shim: the Mac's FileVault check has no Windows twin yet. |
| 55 | 6 | `Store/SQLite.swift` | Platform shim: SQLite linkage and open flags per platform. |
| 50 | 5 | `Collectors/CollectorRunner.swift` | Platform shim: process launch per platform. |
| 37 | 9 | `Support/PrivateFile.swift` | Platform shim: owner-only file creation per platform. |
| 35 | 3 | `Integration/AgentChecks.swift` | Platform shim. |
| 30 | 4 | `Spool/HookSpool.swift` | Platform shim. |
| 28 | 0 | `Journal/Journal.swift` | **Additions, not omissions**: the port has `previewCapture` (the capture bar's chips) and `note` (day notes such as on call) beyond the Mac's file. Documented deviation, item 19. |
| 22 | 1 | `Store/StoreObserver.swift` | Platform shim: file watching per platform. |
| 19 | 7 | `Backup/Backups.swift` | Platform shim only: `unlink`/`rename`/`fsync` become `PlatformFS` calls. Behaviour identical. |
| 17 | 1 | `Integration/ClaudeCodeSetup.swift` | Platform shim. |
| 10 | 1 | `Proof/ProofExport.swift` | Compiler workaround: the compound `isListed` expression crashed the Swift release optimizer on Windows, so it is a switch. Same result. |
| 9 | 1 | `Config/ConfigStore.swift` | Platform shim. |
| 6 | 5 | `Collectors/CollectScheduler.swift` | Platform shim. |
| 6 | 1 | `Support/FileRoots.swift` | Platform shim: `%LOCALAPPDATA%` instead of `~/Library`. |
| 5 | 1 | `Ledger/EventPayload.swift` | Deviation: `GMT` is accepted as a zone name because Windows reports UTC that way. Validation only; the stored string is unchanged. |
| 4 | 0 | `Config/ConfigValidation.swift` | **Deviation**: the absolute-path check accepts a Windows path, not only a leading `/`. Without it no collector could be configured on Windows. Item 19. |
| 2 | 0 | `Collectors/GitHub/GitHubGraphQL.swift` | Same deviation: `gh` may be a Windows absolute path. |

Files only in the port, all platform work with no Mac counterpart: `Collectors/FolderWatcher.swift`,
`Integration/WindowsStartupTask.swift`, `Presence/PresenceSpool.swift`, `Support/AccessControl.swift`,
`Support/AppIdentity.swift`, `Support/AppLog.swift`, `Support/PlatformFS.swift`, `Support/PlatformInfo.swift`,
`Support/SecretStore.swift`, `Support/SystemProcessRunner+Posix.swift`, `Support/SystemProcessRunner+Windows.swift`. The
Mac's `Support/SystemProcessRunner.swift` is replaced by the two platform files.

## Item 9 and 10, checked against the code

- **Schema parity**: `Store/Schema.swift` and `Store/Schema.sql` identical. Migrations: `Store/Migrations.swift`
  identical. Nothing to change.
- **Backups**: `Backup/Backups.swift` line 43-44 sets `dailyKept = 14` and `weeklyKept = 8`; `list(verify:)` at line 137
  and `verify(_:)` at line 147 open each file read-only and check it, and line 234 verifies a copy's chain. Present,
  unchanged from the Mac.
- **Ledger, hashing, proofs, day mechanics, witness**: the directories exist in `core/Sources/CadenceCore/` with the
  Mac's file names, and the only differences are the two deviations above.

## What is not yet verified

Everything above is a source comparison. None of it is a run. The next step is behavioural: build the CLI, produce a
proof on a seeded demo store, and verify it with the Mac's own `tools/verify_proof.py`. That needs the CLI target built
on this machine, which is blocked by a build-loop problem recorded in `core/README.md`: a second `swift build` in a warm
`.build` hangs at planning with no output, so each target must be built from a fresh `.build`, and the whole package does
not fit in one build window here.
