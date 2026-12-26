# Continuation

Where this port stands and what a next run must know. Read the ledgers first (`UI-PARITY.csv`, `FEATURE-PARITY.csv`); this page is the part they
cannot carry.

## The Mac's reference repository is gone

`https://github.com/ashwingopalsamy/Cadence` answers **404**, to the API and to codeload alike, as of 26 Dec 2026. That account still exists and its
sixteen public repositories no longer include `Cadence`, so it was deleted or made private. The pinned commit is `b720f224d4eee5b8f86fed16e295df8359684be5`.

Do not chase it: it is not a rename. `Lakinstinct/Cadence`, `Lakinstinct/cadence-mac`, `Lakinstinct/Cadence-mac` and `lakshanmodules/Cadence` all
answer 404, and the pinned commit is not in either of our public repositories (422).

What this cost: both Swift jobs fetched that repository before compiling anything, so every run from 26 Dec until the fix reported **no Swift
verdict at all** - the failure was a `git clone` exit 128 and a codeload 404, not a compiler error. The fix is in `.github/workflows/windows-build.yml`
(commit `4ec5642`):

- The core job only ever used the clone for `tools/verify_proof.py`. Those bytes are byte-identical to `core/tools/verify_proof.py`, which this tree
  already carries, so the proof step runs the verifier from here and a small step prints its sha256.
- The tempo job needs the 196 reference snapshots, which exist only in that repository. A 404 there is now a warning naming the URL, and the
  comparison is skipped rather than failing a step for a measurement it cannot make.

If the reference snapshots are ever needed again, they have to come from a copy of that repository somebody holds - not from GitHub.

## Local boxes

- The workspace box has **no Swift toolchain**. Every Swift change is unbuilt until a run compiles it, which is why rows that changed only Swift sit at
  `BUILT_UNVERIFIED` with that reason written into the row. The C# gate (`tools/gate.sh`) does not see the core at all.
- `.git/info/exclude` in the working copy excludes `Cadence.Contracts/` and `Cadence.Contracts.Tests/`. A new file in either folder is silently left
  out of a commit while every local check passes, because the gate builds the working tree. This cost run `51900002187` (missing `ExportDataDto` and
  `DeleteAllDataDto`) and is fixed by force-adding the file. Two older untracked files are still under that rule: `Cadence.Contracts.Tests/DayPayloadTests.cs`
  and `Cadence.Contracts.Tests/MetricPictureTests.cs`. They have never been in CI either.
- No saved GitHub credential works: all four vault entries marked sandbox-accessible answer `401 Bad credentials`. Pushes are routed through main.

## What is built and waiting on a run

`F-064` export and delete of all data, `F-097` doctor logon task and app-log line, `F-090` inbox accept and dismiss asserted through the bridge,
`F-066` notification payload inspected for titles. All four are `BUILT_UNVERIFIED`; the first run that compiles the core is what moves them, and
nothing should move them before that verdict exists.

## The 47 unverified UI rows are held, not neglected

47 rows in `UI-PARITY.csv` sit at `BUILT_UNVERIFIED`, and none of them is waiting on a run, a sheet or a missing assertion. Each is held on a fact
CI cannot produce: a toast actually appearing at the planned time, a pointer resting on the tray icon so its tooltip rises, a Windows file picker
returning a path, a tooltip raised by a real shell. Gate check 16 pins the calls behind every one of them so they cannot quietly disappear, and the
delivery tests name what a real machine would have to prove.

That is the honest state, and it is deliberate. A sheet that drew a picture of a toast would prove the picture, not the toast, and a row moved on
one would be worse than a row left open. They close when there is a real desktop to try them on, not before.

## What is left

`F-098` update check is the only row in the ordered list not started. `F-029`, `F-031`, `F-038` and `F-060` are held deliberately until something can
prove them.
