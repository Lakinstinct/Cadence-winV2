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
                # `$null = ...` is how PowerShell discards output, not an attempt to overwrite the automatic variable, so it is
                # the one name on the list that is allowed on the left of an assignment.
                if variable == "null":
                    continue
                if variable in READ_ONLY:
                    print(f"FAIL: {name}:{number} assigns ${match.group(1)}, which PowerShell will not allow")
                    problems += 1
    problems += check_permissions(folder)

    if problems:
        return 1
    print("ok: no workflow assigns a read-only PowerShell variable, and every job that pushes can write")
    return 0


def jobs_of(lines):
    """The job name each line belongs to, from the `  name:` headers under `jobs:`."""
    found = []
    in_jobs = False
    for index, line in enumerate(lines):
        if line.startswith("jobs:"):
            in_jobs = True
            continue
        if not in_jobs:
            continue
        match = re.match(r"^  ([A-Za-z0-9_-]+):\s*$", line)
        if match:
            found.append((match.group(1), index))
    return found


def job_at(jobs, index):
    owner = None
    for name, start in jobs:
        if start < index:
            owner = name
    return owner


def check_permissions(folder) -> int:
    """
    A permission belongs to the job whose step uses it. The captures branch push sat in a job that did not carry `contents: write`
    while the write sat on another job, so the push was refused with "Permission denied to github-actions[bot]" and the branch
    froze for hours. That is not a mistake a reader of the YAML catches, so this checks it: every job containing a step that pushes
    must carry `contents: write`, and no job without one may.
    """
    problems = 0
    for name in sorted(os.listdir(folder)):
        if not name.endswith((".yml", ".yaml")):
            continue
        path = os.path.join(folder, name)
        lines = open(path, errors="replace").read().split("\n")
        jobs = jobs_of(lines)
        if not jobs:
            continue

        writing = set()
        pushing = set()
        for index, line in enumerate(lines):
            stripped = line.strip()
            if re.match(r"^permissions:", stripped):
                job = job_at(jobs, index)
                if job is not None and "contents: write" in "\n".join(lines[index:index + 3]):
                    writing.add(job)
            if re.search(r"git\s+push", stripped):
                job = job_at(jobs, index)
                if job is not None:
                    pushing.add(job)

        for job in sorted(pushing - writing):
            print(f"FAIL: {name}: job '{job}' runs git push but has no 'permissions: contents: write'")
            problems += 1
        for job in sorted(writing - pushing):
            print(f"FAIL: {name}: job '{job}' has 'permissions: contents: write' but nothing in it pushes")
            problems += 1
    return problems


if __name__ == "__main__":
    sys.exit(main())
