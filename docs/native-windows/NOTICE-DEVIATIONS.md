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

## Additions in the bridge, for fields the core has no source for

The shell's contract (`Cadence.Contracts`, on the `ui` branch) asks for some fields the Mac's ledger does not record. Each
one is filled from the nearest thing the core does have, or comes back null, and never invented:

| Contract field | What the bridge answers | Why |
|---|---|---|
| `DayStateDto.on_call` (`OnCallRangeDto`) | The day's own boundary-to-boundary span when the day is flagged on call, null otherwise. | The Mac records on call as a flag on the day (`Day.onCall`), not as a range. A range is what the day is, so it is the day's own span. |
| `StreakDto.last_sealed` | The most recent sealed day at or before the day asked for, read from the ledger's own day reads, up to 60 days back. | The Mac computes a streak count (`Streak.current`), and does not keep a last-sealed fact. |
| `WeekSealsDto.sealed` (the dates) | This week's sealed days, Monday to the day asked for, read the same way. | The core keeps this week's sealed and workday counts, not the dates. `week_start` is the Monday of the day asked for. |
| `PresenceSpanDto.id` | The span's own start. | A ledger presence span is its day, start, end and source (`PresenceSpanPayload`), so its start is the only identity it has within a day. |
| `PresenceSpanDto.locked`, `idle_seconds`, `session_event` | `false`, `0`, null. | The ledger records no lock, idle or session state on a span. The Windows presence sampler holds those, in the shell's own presence store; the core never sees them. |
| `GenAiDayDto.prompts` | null. | The core counts GenAI sessions per day; it does not record a prompt count. `source` is `ledger`. |
| `DayContextDto.findings` | An empty list. | The Mac's findings are a range projection (`Findings`), not a day one; the day area will answer it when `findings.get` lands, and until then an empty list is what the day has. |
| `EntryDto.links[].title` | null. | A ledger link is its kind and its URL. A title is what a collector saw, and it is not in the entry. |
| `ConfigDto.hotkey_capture`, `hotkey_quick_note`, `hotkey_discreet` | Empty strings. | Hotkeys are Windows settings and live in the shell's own `windows.json` (`Cadence.Platform/WindowsSettings.cs`), which the core does not read. The shell fills these three from the file it owns. |
| The bridge pipe's security descriptor | A descriptor built from the SDDL `D:P(A;;GA;;;OW)`: a DACL with no inherited entries that allows everything to OWNER RIGHTS, which the kernel resolves to the user who started the core, so no other account on the machine can open the pipe. `PIPE_REJECT_REMOTE_CLIENTS` is set on it as well. | There is no equivalent to compare against: the Mac's UI links `CadenceCore` in process, so the Mac has no IPC at all and nothing to protect. The pipe exists because the shell is C# and the core is Swift, and the only account with business on it is the one running both. Built in `Sources/CadenceBridge/NamedPipe.swift`; the run whose "The bridge answers a call on Windows" step passes is the one that proves it. |
| `backups.restore` | Refuses, with the reason in its message. | The Mac has no restore: its Settings sheet says "Core has no restore yet" and never replaces the log (`Sources/CadenceUI/Settings/SettingsSheets.swift:91`). Overwriting a live store is not something to invent past the reference product. |
| `CaptureChipDto.editable`, `detail`, `family`, `is_figure`; `duplicate_offers` | `true`, null, null, false; an empty list. | The chips' type, text and value are the core's own parse tokens (`ParsedCapture.tokens`). Whether a chip can be edited, what it draws beside itself and whether it counts as a figure are the shell's capture bar, and the Mac's parser detects no duplicates. |
| `PrivacyFactsDto.network_summary`, `isolation_detail`, `fonts`; `isolated` | Empty strings; false. | The About pane's words. What the app talks to is answered as a fact: the enabled collectors and the executable each runs. Whether the process is isolated is something the shell measures about itself. |
| `ProofCoverageDto.preview` | An empty list. | The proof reader's rows, which the shell ports. The counts (entries by export policy, days sealed and open) are the core's and are answered. |
| `InsightsDto.chapters` | An empty list. | The nine chapters, their labels, claims, comparison lines and chart figures are the Mac's Insights page in `CadenceUI`; the shell ports that page. `forming` is the core's own answer: under ten counted workdays, the same threshold the Mac calls learning. |
| `RecapFrameDto.level` | A string such as `"0.500"`. | Canonical JSON carries no floating point (docs/SPEC.md section 7.3), so a level travels as text; the shell reads numbers from strings (`Cadence.CoreBridge/Wire.cs`, `AllowReadingFromString`). |
| `SummaryDto.dropped` | Counted from the `plan_tasks` projection for the range. | The Mac's `Summary` counts slips by reason and does not carry dropped tasks, and the shell's summary asks for them. |
| `FindingDto.comparison`, `is_caution` | null and false. | The Mac's findings are one computed sentence each, with the figures they were written from; it has no separate comparison line and no caution kind. |
| `CollectorStatusDto.title`, `reads`, `state_text` | Empty strings. | These are the words of the Mac's Sources pane, which lives in `CadenceUI`; the shell ports that pane and owns them. The core answers what it owns: the plan's executable, argv and env keys, whether that plan is approved, the failures in a row and the last run. |
| `BackupDto.weekly` | True for the newest backup of each week. | The Mac keeps this week's newest backup as the one retention holds beyond the last fourteen days; it does not store a weekly flag, so the flag is that same rule rather than a second copy of the retention numbers. |

`config.set` applies each patch field through the Mac's own `Config.setting(_:to:)`, so the whole config is re-validated as
the CLI validates it and an invalid patch is refused instead of written; `wrap_times` is the wrap reminders, which are the one
list the config has for them.

`Journal.note(_:focus:note:onCall:actor:)` is an overload the port adds: the Mac's `day.noted` event carries the focus
line, the note and the on-call flag, and the Mac's `Journal.note` writes only the flag because the app writes the rest from
its interface. The Windows shell has no interface to write them from, so the bridge writes all three in the one event,
which is the D-04 addition `note` already was.

## What is not a deviation

The Swift core's own files are the Mac's, and the store schema, migrations and CLI output type are byte-identical. Where
a file differs, the reason is one of the entries above or a platform shim listed in `CORE-PARITY-AUDIT.md`.
