# Deviations from the macOS app, and the additions

Item 19's list, and the record the owner's rule asks for: a place where this build reaches a different result by
different means is a deviation, and it is written down here or it does not exist. The macOS reference is
`ashwingopalsamy/Cadence` at `b720f224d4eee5b8f86fed16e295df8359684be5`, Apache-2.0.

## Behaviour that differs on purpose

1. **An absolute path may be a Windows path.** `Config/ConfigValidation.swift` and
   `Collectors/GitHub/GitHubGraphQL.swift` require a leading `/` on the Mac; here `PlatformInfo.isAbsoluteOrPosixStyle`
   accepts a Windows absolute path as well. Without it no collector could be configured on Windows. The Mac's rule still
   applies to Mac-shaped paths, so a `config.json` written here stays valid there.
2. **`GMT` is accepted as a zone name.** `Ledger/EventPayload.swift` accepts `UTC` or anything with a `/`; Windows reports
   the UTC zone as `GMT`, so that name is accepted too. Validation only: the zone string is stored as written, so the
   payload hash is unaffected.
3. **`ProofExport.isListed` is a switch, not a compound expression.** The one-line version crashed the Swift 6.4.3
   release optimizer (SimplifyCFG) on Windows. Same result, written differently.
4. **The log is opened per record and closed again.** On Windows a writer that holds the file blocks an ordinary reader,
   so `cadence.log` can be read while the app runs. Behaviour the Mac does not need because it does not share the file
   with a second process in the same way.
5. **Windows-only settings live in `windows.json`.** `config.json` keeps the macOS shape exactly, because the Mac's
   validator rejects an unknown key (`ConfigValidation.swift`). Decision D-05.
6. **No browser payload ships.** The Windows App SDK carries `WebView2Loader.dll` as a framework asset whether or not a
   WebView2 is used; `build/NoBrowserPayload.targets` drops it, and both a CI step and a UI test assert it is gone.
   Decision D-09.

## One directory that is deliberately not here

`docs/snapshots/` is not in this repository. It is 105 MB of PNG baselines (736 files) that the Mac repository uses for
its visual comparison tests, and it is the other half of this build's material for Phase 4 and Phase 5. Committing it
here would make every bundle over a hundred megabytes and every clone needlessly heavy, so it is taken from the Mac at
the pinned commit when a visual comparison needs it: the CI core job already clones that repository at `b720f224`. Every
other file in `docs/`, `tools/`, `integrations/` and `examples/` is here, byte for byte, because the Swift tests read
them.

## Files that exist only here, and why

| File | Why |
|---|---|
| `core/Sources/CadenceCore/Support/PlatformFS.swift` | The file operations the Mac writes with `unlink`, `rename` and `fsync` in one place, so the platform difference is one file instead of twenty. |
| `core/Sources/CadenceCore/Support/PlatformInfo.swift` | The platform's answers: the home folder, the zone, whether a path is absolute, private-folder preparation. |
| `core/Sources/CadenceCore/Support/SecretStore.swift`, `Sources/CCred` | Named secrets in the Windows Credential Manager, the Keychain twin. |
| `core/Sources/CadenceCore/Support/AccessControl.swift` | Owner-only access rules on Windows. |
| `core/Sources/CadenceCore/Support/AppIdentity.swift`, `AppLog.swift` | The product's names and the log file in one place each. |
| `core/Sources/CadenceCore/Support/SystemProcessRunner+Posix.swift`, `+Windows.swift` | The Mac's `SystemProcessRunner.swift`, split so each platform's launch is readable. |
| `core/Sources/CadenceCore/Integration/WindowsStartupTask.swift` | Task Scheduler registration, where the Mac uses a launch agent. |
| `core/Sources/CadenceCore/Collectors/FolderWatcher.swift`, `Presence/PresenceSpool.swift` | The presence spool, which the Mac drives from its own processes. |
| `Cadence.App`'s `--diagnostics <path> [--window]` | Runs the real startup chain, and with `--window` creates and shows the window, then writes what it found and exits. It exists so a build can be proven on a machine nobody sits in front of. Decision D-08. |
| `core/scripts/proof-harness.swift`, `core/scripts/behaviour-harness.swift` | Build-box harnesses for the runs recorded in `PROOF-COMPATIBILITY.md` and `CORE-PARITY-AUDIT.md`. The Mac proves the same things through its CLI; these call the same public API because the package manager will not build the CLI on this build box. Not shipped, and they go when it does. |

## Additions in the CLI

Eleven command names beyond the Mac's 54, each with its reason, in `CLI-PARITY.md`: `plan edit`, `plan move`,
`entry edit`, `note`, `parse`, `secret`, `setup startup-task`, `watch`, `import-spool`, `mark`, `delete`, `move`.

## What is not a deviation

The Swift core's own files are the Mac's, and the store schema, migrations and CLI output type are byte-identical. Where
a file differs, the reason is one of the entries above or a platform shim listed in `CORE-PARITY-AUDIT.md`.
