#!/usr/bin/env python3
"""
Moves ledger rows to DONE on the strength of a run's own proof.

The capture harness writes proven-rows.txt beside its sheets: one line per row it proved, "row id, sheet, size". This reads that
file and marks the row DONE, citing the sheet and the run it came from. It exists so a run that passes moves the ledger without
anybody remembering to look at a picture.

    tools/apply-proven.py proven-rows.txt --run 51159269839 --head 9ee9fa3 [--write] [--ledger FILE]

Without --write it prints what it would change. A row that is already DONE is left alone; a row the file does not name is left
alone; nothing is ever moved back.
"""
import csv
import os
import subprocess
import sys
import tempfile

LEDGER = "docs/native-windows/UI-PARITY.csv"


def main() -> int:
    if "--self-test" in sys.argv:
        return self_test()
    if len(sys.argv) < 2:
        print(__doc__)
        return 2
    path = sys.argv[1]
    ledger = _flag("--ledger") or LEDGER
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

    rows = list(csv.reader(open(ledger, newline="", encoding="utf-8")))
    head_row = rows[0]
    status = head_row.index("status")
    verification = head_row.index("verification")

    moved = []
    for row in rows[1:]:
        if row[0] not in proof or row[status] == "DONE":
            continue
        sheet, size = proof[row[0]]
        row[status] = "DONE"
        # What was already written in the row is kept. A picture somebody read at full resolution - "530 rows of bare
        # ground, zero pixels" - is stronger evidence than the sentence this script can write, and the first version
        # overwrote it and cleared the notes beside it, so a run could quietly downgrade the best line in the ledger.
        written = row[verification].strip()
        if written:
            row[verification] = f"{written} Run {run} at {head} also proved it: sheet {sheet} ({size})."
        else:
            row[verification] = (
                f"Proven by the run itself: sheet {sheet} ({size}) drew and passed every check the harness makes - "
                f"no button without an automation name, no text off the sheet, nothing visible laid out to nothing - "
                f"in run {run} at {head}"
            )
        moved.append(row[0])

    if write and moved:
        with open(ledger, "w", newline="", encoding="utf-8") as handle:
            csv.writer(handle).writerows(rows)

    print(f"{'moved' if write else 'would move'} {len(moved)} row(s): {', '.join(moved) if moved else 'none'}")
    return 0


def self_test() -> int:
    """Two rows, one carrying a picture read and one carrying nothing.

    The defect this holds down: the first version of this script wrote its own sentence over whatever the row already said
    and cleared the notes beside it, so a run could downgrade "530 rows of bare ground, zero pixels" - the strongest line
    the ledger has - to a description of what the harness checks in general. A row moves on evidence; the strongest
    evidence in the row is not the script's to overwrite.
    """
    header = ["id", "surface", "screen", "state", "when_it_shows", "mac_source", "spec", "windows_control",
              "status", "verification", "frontend_id", "source", "notes"]
    read = "Read at full resolution: rows 310 to 839, 530 rows of bare ground, zero pixels at 1,800 columns"
    with tempfile.TemporaryDirectory() as room:
        ledger = os.path.join(room, "ledger.csv")
        proven = os.path.join(room, "proven.txt")
        with open(ledger, "w", newline="", encoding="utf-8") as handle:
            csv.writer(handle).writerows([
                header,
                ["CORE-UI-001", "s", "sc", "st", "w", "m", "1", "c", "BUILT_UNVERIFIED", read, "", "", "kept note"],
                ["CORE-UI-002", "s", "sc", "st", "w", "m", "1", "c", "BUILT_UNVERIFIED", "", "", "", ""],
            ])
        with open(proven, "w", encoding="utf-8") as handle:
            handle.write("CORE-UI-001\tsheet-a\t1800x1120\nCORE-UI-002\tsheet-b\t1800x1120\n")
        run = subprocess.run(
            [sys.executable, __file__, proven, "--run", "1", "--head", "abc1234", "--write", "--ledger", ledger],
            capture_output=True, text=True)
        if run.returncode != 0:
            print(f"FAILED: apply-proven did not run: {run.stdout}{run.stderr}")
            return 1
        rows = list(csv.reader(open(ledger, encoding="utf-8")))[1:]
        problems = []
        if rows[0][8] != "DONE":
            problems.append("the row it proved was not moved to DONE")
        if not rows[0][9].startswith(read):
            problems.append(f"the picture read was overwritten: {rows[0][9][:80]}")
        if "also proved it" not in rows[0][9]:
            problems.append("the run that proved it is not cited")
        if rows[0][12] != "kept note":
            problems.append(f"the note beside it was cleared: {rows[0][12]!r}")
        if rows[1][8] != "DONE" or "Proven by the run itself" not in rows[1][9]:
            problems.append("an empty row did not get the sentence it should")
    if problems:
        for problem in problems:
            print(f"FAILED: {problem}")
        return 1
    print("apply-proven keeps what the row already said and cites the run that proved it")
    return 0


def _flag(name: str) -> str | None:
    if name in sys.argv:
        index = sys.argv.index(name)
        if index + 1 < len(sys.argv):
            return sys.argv[index + 1]
    return None


if __name__ == "__main__":
    sys.exit(main())
