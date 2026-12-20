# Proof compatibility: the Mac's own verifier accepts a proof made by this core

Item 11, with a run behind it rather than a reading.

## What was run

1. `core/` was built on the build machine with the Swift 6.2 Linux toolchain (see `core/README.md` for why this is done
   by hand rather than through `swift build`).
2. `core/scripts/proof-harness.swift` opened a real store in a throwaway `CADENCE_HOME`, logged two entries through
   `Journal.log`, and exported a proof through `ProofExporter.export` — the same calls the CLI's `export proof` command
   makes.
3. The macOS repository's own verifier was pointed at the file:

```sh
cd ~/src/cadence-mac          # ashwingopalsamy/Cadence at b720f224
python3 tools/verify_proof.py /tmp/proof.json
```

## The output

```
cadence.proof/1  2026-12-20 .. 2026-12-20  (Asia/Kolkata)
chain   3 events, head 43f796cc7c0c0b20
items   2: self 2
links   0 items carry a source link to check
witness 0 codes, all found in chain
RESULT  PASS: the chain is complete and in order, and every item, seal and witness matches it
```

The exporter reported the same file as: day 2026-12-20, 3 events, 2 items, 0 witnesses, export digest
`b8dff65a76407e7c55bfe216498c7449ca54ff4c23dc84a5a083a0455c085a71`, 15,611 bytes.

## What this proves, and what it does not

Proves: a proof written by the Windows core's code is in the macOS format, its hash chain is complete and in order, and
the Mac's own verifier — not ours — accepts it. That is the claim item 11 makes, for a store built from nothing by this
code.

Does not prove: byte-identical output for a *given* store compared with macOS, because the two runs would have to be the
same store on both platforms, which needs the cross-platform fixture comparison in item 16. Nor does it cover witness
codes (this store had none) or private events.

## The reverse direction: the Mac's own fixtures, verified here

`core/scripts/proof-verify-harness.swift` runs this core's `ProofVerifier` over the macOS repository's proof fixtures
(`Tests/Vectors/proofs`, 25 files at `b720f224`): the two valid proofs must be accepted and each of the 23 tampered ones
must be rejected.

```
PASS  valid.json: accepted
PASS  valid-reopen.json: accepted
PASS  tampered-drop.json: rejected - event 8: sequence gap or reorder
PASS  tampered-item-fake.json: rejected - 2026-10-01: item a79f5adaa7e42292 does not cite an entry.created event
PASS  tampered-item-title.json: rejected - 2026-10-01: item 99b023119a02f072 title does not match its events
PASS  tampered-payload-redigested.json: rejected - event 5: payload changed after it was recorded
PASS  tampered-range.json: rejected - 2026-10-01: day is outside the range
PASS  tampered-sealed-at.json: rejected - 2026-10-01: sealed_at does not match the seal event
PASS  tampered-sentence.json: rejected - export_digest does not match the file: it was edited after export
PASS  tampered-witness.json: rejected - witness 0123456789abcdef (2026-10-01) matches no checkpoint for that day
  ... every one of the 25, no failures
ALL PASS (25 fixtures)
```

So both directions hold: a proof this core writes passes the Mac's verifier, and proofs the Mac wrote are accepted here
while every tampered variant of them is rejected with the reason it was tampered with.

The same 25 fixtures are in `core/Tests/Vectors/proofs`, identical to the Mac's (checked with `diff -rq`), so the ported
test suite covers this too and the CI core job will report it in its own right.

## The harness is an addition, and this is its reason

`core/scripts/proof-harness.swift` has no macOS counterpart. The Mac proves the same thing through its CLI, and this
repository will too once the CLI target builds on the build machine; the harness exists because the Swift package manager
cannot build the CLI target on this machine right now (the warm-`.build` problem in `core/README.md`). It calls only
public API the CLI's `export proof` calls, it is not shipped, and it is deleted the moment the CLI builds here.
