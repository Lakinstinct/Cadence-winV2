# Decisions

One page per decision that changes how the Windows build is made. Each names what was decided, why, the evidence it rests
on, and what it constrains later. Append only: a decision that is superseded gets a new entry that says so, and the old
one stays so the reasoning survives.

Owners: backend (core, database, presence, collectors, proof, security, installer) and frontend (design system, tray,
screens, contracts). Where a decision spans both, the entry says which half implements it.

| ID | Decision | Date | State |
|---|---|---|---|
| D-01 | The contract carries whole objects computed in Swift, not raw rows | 19 Dec 2026 | Settled |
| D-02 | The AppContainer is prototyped before the architecture depends on it | 19 Dec 2026 | Settled, unproven until Phase 9 |
| D-03 | Every skipped Windows test gets a twin; none is accepted as a platform difference | 19 Dec 2026 | Settled |
| D-04 | Four Windows-only commands are kept, six are dropped, `parse` is a bridge call only | 19 Dec 2026 | Settled |
| D-05 | `config.json` keeps the macOS shape exactly; Windows-only settings live in `windows.json` | 19 Dec 2026 | Settled, implemented in Phase 1 |
| D-06 | Visual parity means replicating the Mac, with the closest mechanism where a Mac API does not exist | 19 Dec 2026 | Settled |

## D-01 The contract carries whole objects computed in Swift

**Decided.** `Cadence.Contracts` carries the day state with its 23-state story, the panel facts and the nine insight
chapters, computed once in the core and handed to the interface. The C# layer renders what it receives rather than
recomputing it from raw rows.

**Why.** The rules behind those objects already exist once, in `CadenceCore/Day/DayStory.swift`,
`CadenceCore/Journal/Rhythm.swift` and `CadenceCore/Findings/Findings.swift`, with 1,167 tests behind them. A second
implementation in C# is the only way the two interfaces could disagree about the same database.

**Evidence.** The earlier port had already moved the UI-agnostic half of the Mac's interface into `CadenceLogic`
(41 files, 5,720 lines, 188 tests) because it kept getting out of step with the SwiftUI half.

**Constrains.** The bridge methods return typed objects, never table rows; `GetDayAsync` carries context and
`GetDayStateAsync` does not (D-01's follow-up in the contract cut).

## D-02 The AppContainer is prototyped before the architecture depends on it

**Decided.** Phase 9 starts with a packaged WinUI 3 app in an AppContainer and a real connection attempt. If the UI
framework will not run there, the product ships full trust with an outbound firewall rule, no network code in either
process, and collectors in a separate process, and the About pane names the mechanism in use.

**Why.** The product's first promise is that nothing leaves the machine. On macOS the OS enforces it through a sandbox
with no network entitlement. WinUI 3 and the Windows App SDK are documented as full trust, and AppContainer is not a
documented host for them, so the guarantee has to be tested rather than assumed.

**Evidence.** `App/Cadence.entitlements` and `tools/check_entitlements.sh` on the Mac side; the earlier port proved an
AppContainer blocks a test app's connection but never ran the real UI inside one.

**Constrains.** No status file may say "network calls by this app: none" until the packaged build has been shown failing
a connection, with the method recorded. The About pane reports the mechanism, not a slogan.

## D-03 Every skipped Windows test gets a twin

**Decided.** The tests the earlier port skipped on Windows are replaced with twins that assert the same intent with
Windows mechanisms: an access control list instead of a POSIX mode, a Task Scheduler XML instead of a launchd plist, a
Python child instead of a POSIX tool, a Job Object instead of a process group. None is accepted as a platform difference.

**Why.** Seven of the skips are the access-control checks that make the security claim real, and ten are the
process-tree and timeout behaviour a native Windows app depends on. Accepting them would leave the platform's weakest
points untested.

**Evidence.** `docs/WINDOWS-SKIPPED-TESTS.md` in `lakshanir8/Cadence-win`: 33 enumerated with a reason each, 27 reported
after the port's own replacement rounds, without saying which six went. The figure to quote is 27 reported against 33
enumerated.

**Constrains.** `TEST-MATRIX.md` lists every one with its twin. A test may be absent because its subject is absent, never
because the platform is inconvenient.

## D-04 Four Windows-only commands are kept, six are dropped

**Decided.** Keep `mark` (the tray needs it), `presence import-spool`, `setup startup-task` and `secret` (Credential
Manager). Drop `plan edit`, `plan move`, `entry edit`, `day note` and `collect watch`, because each one forks the command
and event surface the two platforms share. `parse` survives only as a bridge method, since the capture bar needs it.

**Why.** The command line and the MCP server are the compatibility contract with the macOS app. A Windows-only command
that writes ledger events the Mac does not know how to produce breaks the cross-platform story for a convenience the
interface already offers.

**Evidence.** The port's `Sources/cadence/` adds ten command names the Mac does not have.

**Constrains.** Phase 2's CLI parity table lists the Mac's 56 names and the four additions, and nothing else.

## D-05 `config.json` keeps the macOS shape exactly; Windows-only settings live in `windows.json`

**Decided.** The Windows build reads and writes `config.json` in exactly the shape the macOS app writes and validates.
Settings that exist only on Windows (the three shortcuts, the font choice, the isolation mode, the last version) go in
`windows.json` beside it. A patch keeps every key this build does not understand, so a config written by a newer Mac
survives.

**Why.** The Mac's validator rejects an unknown key: `CadenceCore/Config/ConfigValidation.swift` fails with
"unknown key" for anything not in its allowed set. Adding a `hotkeys` object to `config.json` would make the Mac refuse
the file, which would turn a Windows convenience into a macOS outage.

**Evidence.** `ConfigValidation.swift` lines 13 to 14, and the allowed-key check it runs on every object. Found while
writing the Phase 1 config store, and confirmed before implementing rather than after.

**Constrains.** No Windows setting may ever be added to `config.json`. A future setting that both platforms need belongs
in the Mac's own schema first, in the shared Swift core, with a migration, not in a Windows-only key.

## D-06 Visual parity means replicating the Mac

**Decided.** Where a Mac mechanism has no Windows equivalent, the build finds the closest mechanism and states the
difference as a measured number, rather than substituting a native Windows convention. Specifically: the Mac's faces are
used when they are installed, under the user's own licence, with a bundled open rounded fallback and a font setting; the
27 glyphs are redrawn as original filled vectors from the Mac's rendered shapes; the app keeps the Mac's high-contrast
behaviour rather than letting Windows contrast themes replace the colour worlds; the tray mark animates in the tray at a
frame rate measured on the target machine; haptics become sound plus a visual pulse; glass becomes Acrylic or Mica plus
a specular gradient, with the refraction band measured on its own.

**Why.** The owner's instruction: replicate the Mac at 100 percent parity, do not invent, and find an alternative rather
than say something cannot be done.

**Evidence.** `docs/native-windows/REPORT-PHASE-0.md` section 4, which lists each Mac mechanism, its Windows
replacement, the difference that remains and how it is measured.

**Constrains.** Two licensing facts are part of it: SF Pro and SF Pro Rounded are detected and used when present, never
shipped inside the app, and the glyphs are drawn from the Mac's rendered output, not extracted from the symbol font.
High contrast diverging from Windows system behaviour is a real accessibility trade and must be stated in Settings and in
the known limitations.
