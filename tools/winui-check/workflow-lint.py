#!/usr/bin/env python3
"""Checks the workflows for the PowerShell mistakes that fail a run for reasons nobody can see.

PowerShell's automatic variables are read-only and case-insensitive, so `$isWindows = ...` throws "Cannot overwrite
variable IsWindows because it is read-only or constant" and the step exits 1 with no compiler output to read. That cost a
run. This lint reads every workflow and fails on an assignment to one of them.

Usage: workflow-lint.py <repo-root>
"""
import os
import re
import sys

READ_ONLY = [
    "iswindows", "islinux", "ismacos", "iscoreclr", "pid", "host", "error", "input", "args",
    "psversiontable", "myinvocation", "pwd", "shellid", "stacktrace", "this", "psitem",
    "true", "false", "null", "executioncontext", "home",
]


def main() -> int:
    root = sys.argv[1] if len(sys.argv) > 1 else "."
    folder = os.path.join(root, ".github", "workflows")
    if not os.path.isdir(folder):
        print(f"no workflows at {folder}")
        return 0

    problems = 0
    for name in sorted(os.listdir(folder)):
        if not name.endswith((".yml", ".yaml")):
            continue
        path = os.path.join(folder, name)
        for number, line in enumerate(open(path, errors="replace"), start=1):
            for match in re.finditer(r"\$([A-Za-z_][A-Za-z0-9_]*)\s*=[^=]", line):
                variable = match.group(1).lower()
                if variable in READ_ONLY:
                    print(f"FAIL: {name}:{number} assigns ${match.group(1)}, which PowerShell will not allow")
                    problems += 1
    if problems:
        return 1
    print("ok: no workflow assigns a read-only PowerShell variable")
    return 0


if __name__ == "__main__":
    sys.exit(main())
