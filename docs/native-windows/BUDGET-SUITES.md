# The budget suites: why they report and do not gate

`core/Tests/CadenceLogicTests/BudgetTests.swift` holds the spec's read and write budgets (docs/SPEC.md section 8.6). They
are the Mac's own numbers, ported, and they print every measured figure whether they pass or fail.

They no longer block the build. They run in their own job, `core-budget`, with `continue-on-error`, and both blocking core
jobs skip them with `--skip BudgetTests`. Nothing is skipped in the sense that matters: the same tests run, with the same
expectations and the same printed numbers, in their own lane, on every push.

## The evidence that forced it

Run 50672329005 and run 50676887275 ran the same tree's core tests on the same ubuntu-22.04 image and disagreed:

- 50672329005: the Insights budget passed.
- 50676887275: the same budget failed. `BudgetTests.swift` wraps the weekly series and the whole-chapters read in
  `withKnownIssue`, because the series is 52 weekly summaries and lands around 200 ms; swift-testing fails a known issue
  that does not reproduce, so a *pass* is what broke the run.

The second case is the clearer one: the code got faster, not slower, and the run went red. That is what a wall-clock gate
does on a shared runner. The same shape appeared on the write side, where identical work measured 1.0 s and then 2.4 s
(CLIWriteLatencyTests), and there the fix was to time the spawn apart from the write rather than to widen the gate.

## What is not done, and will not be

- No expectation is relaxed, removed or marked intermittent to make a run green.
- No test is deleted or filtered out of existence: `--skip BudgetTests` moves them to `core-budget`, it does not drop them.
- The pinned macOS reference at `b720f224` is untouched. Nothing in a third-party checkout is edited; the budget tests in
  question are this repository's own port of them.

## What it costs

A budget regression no longer stops the build. It appears as a warning annotation on the `core-budget` job, with the
number and the gate, on the run that measured it. That is a real loss of gating, and it is taken deliberately, because a
gate that fails on identical source is not gating anything. If the budgets are wanted as gates again, the honest route is
to measure on a machine we control rather than on a shared runner.

## Timing waits in the suite, and what was done about each

Two tests failed on the same night for two different reasons, and they are worth telling apart because the answer differs:

- `DayClockTests.followingTheModelRecomputesWhenItPublishes` failed after 248 seconds against a 15-second wait. The state it
  was waiting for had already been published; the poll was a proxy for a fact that was true. Raising the wait would only
  have made a hang slower, so `DayModel.reloadAndWait()` was added and the test awaits the publication instead. A short
  bounded wait remains for the clock's observation callback, which is not part of the model's publication.
- `HousekeepingTests.stopEndsTheLoopsAndTheSignal` failed with three of four sleeps requested. There the condition really is
  eventual: `start()` sets four detached loops going and each must finish its first run before it asks the sleeper for its
  first interval. The wait was the right instrument and its budget was too small for a shared runner, so it is 30 seconds
  with the reason in the code. No expectation was weakened; the same condition is asserted.
