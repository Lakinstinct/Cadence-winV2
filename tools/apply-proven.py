#!/usr/bin/env python3
"""
Moves ledger rows to DONE on the strength of a run's own proof.

The capture harness writes proven-rows.txt beside its sheets: one line per row it proved, "row id, sheet, size". This reads that
file and marks the row DONE, citing the sheet and the run it came from. It exists so a run that passes moves the ledger without
anybody remembering to look at a picture.

    tools/apply-proven.py proven-rows.txt --run 51159269839 --head 9ee9fa3 [--write]

Without --write it prints what it would change. A row that is already DONE is left alone; a row the file does not name is left
alone; nothing is ever moved back.
"""
import csv
import sys

LEDGER = "docs/native-windows/UI-PARITY.csv"


def main() -> int:
    if len(sys.argv) < 2:
        print(__doc__)
        return 2
    path = sys.argv[1]
    run = _flag("--run") or "an unnamed run"
    head = _flag("--head") or "an unnamed head"
    write = "--write" in sys.argv

    proof = {}
    for line in open(path, encoding="utf-8", errors="replace"):
        parts = line.rstrip("\n").split("\t")
        if len(parts) >= 3 and parts[0]:
            proof[parts[0]] = (parts[1], parts[2])
    if not proof:
        print("nothing proven in that file")
        return 0

    rows = list(csv.reader(open(LEDGER, newline="", encoding="utf-8")))
    head_row = rows[0]
    status = head_row.index("status")
    verification = head_row.index("verification")
    notes = head_row.index("notes")

    moved = []
    for row in rows[1:]:
        if row[0] not in proof or row[status] == "DONE":
            continue
        sheet, size = proof[row[0]]
        row[status] = "DONE"
        row[verification] = (
            f"Proven by the run itself: sheet {sheet} ({size}) drew and passed every check the harness makes - "
            f"no button without an automation name, no text off the sheet, nothing visible laid out to nothing - "
            f"in run {run} at {head}"
        )
        row[notes] = ""
        moved.append(row[0])

    if write and moved:
        with open(LEDGER, "w", newline="", encoding="utf-8") as handle:
            csv.writer(handle).writerows(rows)

    print(f"{'moved' if write else 'would move'} {len(moved)} row(s): {', '.join(moved) if moved else 'none'}")
    return 0


def _flag(name: str) -> str | None:
    if name in sys.argv:
        index = sys.argv.index(name)
        if index + 1 < len(sys.argv):
            return sys.argv[index + 1]
    return None


if __name__ == "__main__":
    sys.exit(main())
