#!/usr/bin/env python3
"""The trace code on a commit message, computed rather than guessed.

The rule, in the form the parent corrected it to: take the seven characters after `TRC-`, read each as base36 (A=10 to
Z=35, digits as themselves), multiply by its position counting from 1, sum, take the remainder mod 26, and the check
letter is A plus that remainder.

    python3 tools/trace-code.py CAD0033      # prints G, the letter a commit numbered 0033 ends with
    python3 tools/trace-code.py --audit      # checks every commit's code against the rule

The audit reads the history, so it works on a commit that is already written. It exits 1 if any code does not compute,
which is what happened five times before this script existed: the letters were being continued as a pattern, and a
pattern breaks whenever the number's last digit rolls over.
"""
import subprocess
import sys

DIGITS = {str(n): n for n in range(10)}
for i, letter in enumerate("ABCDEFGHIJKLMNOPQRSTUVWXYZ", start=10):
    DIGITS[letter] = i


def check_letter(seven: str) -> str:
    if len(seven) != 7 or any(c not in DIGITS for c in seven):
        raise SystemExit(f"{seven!r} is not seven base36 characters")
    total = sum(DIGITS[c] * position for position, c in enumerate(seven, start=1))
    return chr(ord("A") + total % 26)


def commits(since: str | None = None):
    # A range narrows the audit to the commits a handover is about to carry. The whole history has 36 codes that do not
    # compute, written before this script existed and before anybody ran it; failing on those every time would make the
    # check one more thing to ignore. What a bundle can be stopped for is a code written now, in the commits it carries.
    span = [f"{since}..HEAD"] if since else ["-200"]
    log = subprocess.run(
        ["git", "log", "--format=%h%x1f%s%x1f%B%x1e", *span],
        capture_output=True, text=True, check=True).stdout
    for record in log.split("\x1e"):
        parts = record.strip().split("\x1f")
        if len(parts) < 3:
            continue
        sha, subject, body = parts[0].strip(), parts[1], parts[2]
        code = None
        for line in reversed(body.strip().split("\n")):
            line = line.strip()
            if line.startswith("TRC-"):
                code = line[4:].strip()
                break
        if code:
            yield sha, subject, code


def audit(since: str | None = None) -> int:
    bad = 0
    for sha, subject, code in commits(since):
        if not code.startswith("CAD"):
            # Another lane's code (the push agent's GHO, for one). This audit is the CAD lane's own.
            continue
        seven, given = code[:7], code[7:]
        try:
            expected = check_letter(seven)
        except SystemExit as failure:
            print(f"{sha} {code}: {failure}")
            bad += 1
            continue
        if given != expected:
            print(f"{sha} {code}: the rule gives {seven[:-1]}{expected}  {subject[:60]}")
            bad += 1
    print(f"{bad} code(s) do not compute" if bad else "every code computes")
    return 1 if bad else 0


if __name__ == "__main__":
    if "--audit" in sys.argv:
        rest = sys.argv[sys.argv.index("--audit") + 1:]
        sys.exit(audit(rest[0] if rest else None))
    if len(sys.argv) != 2:
        raise SystemExit("usage: trace-code.py CAD0033 | --audit [since]")
    print(check_letter(sys.argv[1]))
