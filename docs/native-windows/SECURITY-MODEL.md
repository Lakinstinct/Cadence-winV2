# Security and privacy model

Cadence's security is three promises, not a feature list. This document records how macOS keeps them today, with file references, and what Windows must implement and prove. Nothing here is claimed as achieved: every row in section 5 is a test that has not been run.

## 1. The three promises

| Promise | Meaning | Where it is enforced today |
|---|---|---|
| Nothing leaves the Mac | The app runs sandboxed with no network entitlement, so the OS blocks connections. The CLI and the collector agent contain no networking code; network happens only in commands the user approved | `App/Cadence.entitlements`, `tools/check_entitlements.sh`, `tools/check_symbols.sh` |
| Every claim carries its source | Each entry has one immutable origin, plus a source reference and links, and the proof file states which is which | `CadenceCore/Model/Entry.swift`, `Ledger/EventPayload.swift`, `Proof/ProofExport.swift` |
| Minimal daily interaction | Presence and collectors fill the day; the person plans and confirms | `CadenceCore/Presence/`, `Collectors/`, `Journal/` |

## 2. How macOS keeps them, in the code

| Control | Implementation | File |
|---|---|---|
| Sandbox with no network keys | `com.apple.security.app-sandbox` and a home-relative read/write exception for `/Library/Application Support/Cadence/`; no `network.client`, no `network.server` | `App/Cadence.entitlements` |
| Entitlement gate | Exact-equality check against the entitlements file, refusal of any network key, no entitlements on the helper, hardened runtime required, no extra binaries in the bundle | `tools/check_entitlements.sh` |
| No networking symbols | Fails on socket, connect, getaddrinfo, `Network.framework`, `CFNetwork`, `URLSession`, `libcurl` in the built binaries | `tools/check_symbols.sh` |
| No employer data in the repo | Forbidden-term guard with a private list outside the repo, failing with file and line without printing the term; runs as a pre-commit hook, in `make check`, and over the history before publishing | `tools/guard.sh`, `.githooks/` |
| No data files in git | `.gitignore` covers `*.db`, `*.cadence-proof.json`, `maps/`, local config; the guard rejects files whose content starts with `cadence.proof/1`, `envelope/1` or the SQLite header | `.gitignore`, `tools/guard.sh` |
| Collector approval | First run of a command, or any change to it, needs an explicit approval of the exact argv and env keys; a digest of what was approved is stored and anything else is refused | `CadenceCore/Collectors/CollectorRunner.swift` |
| Fixed environment for collectors | `PATH=/usr/bin:/bin:/usr/sbin:/sbin`, `HOME`, `LANG`, `TZ`, plus the collector's declared keys; stdin closed; 60 s limit; 10 MB stdout cap; argv never a shell | `CollectorRunner.swift` |
| Config and job files | `config.json` must be owned by the user and mode 0600, otherwise collectors are disabled and `doctor` says why; job files are user-owned 0600 | `Config/ConfigStore.swift`, `Collectors/CollectScheduler.swift` |
| Store privacy | Folder 0700, files 0600, outside iCloud and outside any app container | `Support/PrivateFile.swift`, `Support/FileRoots.swift` |
| Agent limits | MCP cannot accept its own proposals, seal, reopen, delete, change config or touch presence; writes limited to 60 a minute | `CadenceMCP/CadenceTools.swift`, `CadenceMCP.swift` |
| Redaction by default | Notifications show counts, never titles, unless the user opts in; working folders become project aliases; proofs can carry entries as digests or exclude them | `Config/Config.swift`, `Proof/ProofExport.swift` |
| Discreet mode | Titles become "Task 1", keys and Tempo hidden, mark reduced to the ring | `CadenceUI/Store/AppState.swift`, `Mark/MarkForm.swift` |
| No telemetry | No analytics, no update check, no crash upload; crashes stay in the local DiagnosticReports folder | absence in `Sources/`, `SPEC.md` 13.1 |
| Local export and deletion | Proof export, JSON query, and deletion of local data from Settings Data | `Sources/cadence/ExportCommands.swift`, `CadenceUI/Settings/` |

## 3. What is never collected

Keystrokes, key counts, pointer movement; app names, window titles, URLs, browser history, screenshots; message or email content; prompts, AI responses, code, diffs, PR bodies (read for an AI marker, then dropped); other people's names or logins. Presence is idle seconds and session events only (`SPEC.md` 13).

## 4. Windows: what changes, and what must replace it

| macOS control | Windows reality | Replacement | Cannot be claimed until |
|---|---|---|---|
| App Sandbox with no network entitlement | WinUI 3 and Windows App SDK run full trust; AppContainer is not a documented WinUI 3 host | First choice: AppContainer packaging if a prototype proves WinUI 3 runs in it. Otherwise: outbound-block firewall rule for the app package, no network code in the app or the core, collectors in a separate process | The packaged app is shown failing a connection attempt, with the method recorded |
| No networking symbols | Different binary format and import table | `dumpbin /imports` check for `ws2_32`, `winhttp`, `wininet`, `urlmon`, `mswsock`, `dnsapi` in the app and the core; CI fails on a hit | The check runs on the built binaries in CI |
| POSIX mode 0600 | NTFS ACLs | Owner-only DACL on the store folder, `config.json`, approvals and job files; `doctor` reads the ACL with `icacls` and reports inherited extra access | An ACL test with an inherited ACE is refused, and one without passes |
| Darwin notification for store changes | No equivalent broadcast | Named-pipe event stream from the core, restricted to the current user | A second local user cannot open the pipe |
| Collector approval digest | Same concept, different file protection | Same digest scheme, file in the store folder with an owner-only ACL | A changed argv is refused on Windows |
| Claude Code hooks on a POSIX path | Hooks run a command line | Hooks invoke `cadence.exe` with the same arguments; settings file is `%USERPROFILE%\.claude\settings.json` | `setup claude-code --apply` merges and `doctor` reads it back |
| Credential-free design | Same design: no token is stored by Cadence; `gh` and `curl` own their credentials | If a secret must be stored (endpoint header), use Windows Credential Manager through the bridge, never a file in the store | A credential round trip leaves nothing in the store file |
| Force-quit and process trees | Different process model | Job Objects with kill-on-close for collector children; the app restarts the core if it exits | A killed collector leaves no orphan |
| Code signing | SmartScreen | Optional signing; unsigned builds warn, which must be stated in the installer and the About pane | The warning text matches reality |

## 5. Guarantees that need runtime evidence before any claim

| ID | Guarantee | Test that settles it | Status |
|---|---|---|---|
| S-01 | The app cannot open a network connection | Packaged build attempts TCP and HTTPS; both fail; the failure is captured | NOT_STARTED |
| S-02 | The core binary has no networking imports | CI import-table check on `cadence.exe` and on the shell's `Cadence.exe` | **PASS, run [50615551729](https://github.com/Lakinstinct/Cadence-winV2/actions/runs/50615551729)** on `8f52531`: job "The Swift core on Windows" step "The core imports no networking symbols" green on `cadence.exe`, and job "The native shell" step "The shell imports no networking symbols" green on `Cadence.exe`. Both run `dumpbin /imports` and fail on `ws2_32`, `winhttp`, `wininet`, `urlmon`, `mswsock`, `dnsapi`, `httpapi` or `websocket`; neither found one. |
| S-03 | Only the current user can open the IPC pipe | Second local user (or a restricted token) tries to connect; refused | NOT_STARTED |
| S-04 | The store folder is owner-only | `icacls` readback plus an inherited-ACE test | NOT_STARTED |
| S-05 | Collectors run only approved commands | Changed argv refused; unchanged approved command runs | NOT_STARTED |
| S-06 | Pausing stops collection everywhere | Pause in the UI, assert presence sampling and collector runs both stop; resume restores | NOT_STARTED |
| S-07 | Notifications leak no titles by default | Inspect the toast payload for a task title | NOT_STARTED |
| S-08 | Discreet mode hides titles and keys everywhere | UI automation across panel, window, log and mark | NOT_STARTED |
| S-09 | No telemetry | Dependency list plus a network capture over a full session | NOT_STARTED |
| S-10 | Export and deletion work locally | Export a proof and a JSON dump; delete; app returns to first run | NOT_STARTED |
| S-11 | A proof cannot be silently edited | The 23 tampered fixtures fail the Windows verifier | NOT_STARTED |
| S-12 | An agent cannot accept, seal, reopen or delete | MCP calls for each are refused with the documented error | NOT_STARTED |

The rule from the prompt applies: **do not claim network isolation until it is independently tested.** S-02 now has its recorded run (50615551729, above). S-01, the packaged build's own isolation, does not: until it does, every status file says "network isolation: not verified" for the packaged form, and the About pane must not print "Network calls by this app: None" on Windows.

## 6. Threat model, adapted

| Threat | macOS mitigation | Windows mitigation | Residual risk |
|---|---|---|---|
| Work data leaves the machine | Sandbox without network entitlement; symbol checks; approved collectors only | Firewall rule or AppContainer, import-table checks, approved collectors only | An approved collector can send whatever it is pointed at, on both platforms |
| Employer names land in the public repo | Guard with a private term list, pre-commit, history scan | Same guard, ported to run in CI and as a hook; terms file kept outside the repo | Terms the owner forgets to list |
| The log ends up in git | Store outside the repo; ignore rules; content-signature guard | Same, with Windows path rules | Data pasted into an issue by hand |
| Collector command abuse | argv only, absolute path, fixed env, approval digest, config ownership check | Same, plus ACL instead of mode | Malware running as the same user can edit anything the user can |
| Prompt injection through PR titles or entries | Entries returned as data fields; tool descriptions say so; no destructive MCP tools; agent writes labelled and rate limited | Same code, same limits | An agent can still log a misleading entry, labelled `agent` |
| Screen sharing | Counts not titles; discreet mode | Same, plus Windows notification privacy settings | A shared window with discreet mode off |
| Stolen laptop | FileVault, 0700/0600 | BitLocker (checked by `doctor`, reported as unknown when it cannot read it), owner-only ACLs | An unlocked, unattended machine |
| Rewritten history | Hash chain, witnesses, edit counts after seal, stated limits in the proof | Same | A full rebuild before the first witness |
| Supply chain | Two Apple packages, pinned; sounds generated in-repo | Pinned NuGet packages, committed lock file, SBOM in the installer, no binaries downloaded at build time | Toolchain trust |
| Local attacker with the user's token | Not in scope upstream: the store is the user's | Same | Same |
