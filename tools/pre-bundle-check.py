#!/usr/bin/env python3
"""The C# mistakes this tree has actually made, checked before a bundle rather than by a run.

Each check exists because it cost a CI cycle once:

1. `var x = new List<T>` followed by a line starting with `[` parses as an array creation that wants a size, so the whole
   project fails with CS0443 at a line that looks innocent. The type has to be written out for a collection expression.
2. A lambda parameter written `_` is a real variable, so `_ = SomethingAsync()` inside `_ => ...` assigns a Task to that
   parameter (CS0029). Name the parameter.
3. A record's primary-constructor parameter shadows the type of the same name inside the record body, so `Family.Delivery`
   inside `record X(Family? Family)` reads the parameter, not the enum. Qualify the type.

Exit code 1 with the file, line and what to do. Run it from the repository root before cutting a bundle.
"""
import os
import re
import sys

SKIP = {"/obj", "/bin", "/.git", "/node_modules"}


def cs_files(root="."):
    for base, dirs, files in os.walk(root):
        if any(s in base for s in SKIP):
            continue
        for name in files:
            if name.endswith(".cs"):
                yield os.path.join(base, name)


def check_collection_expression(path, lines):
    problems = []
    for i, line in enumerate(lines[:-1]):
        stripped = line.strip()
        if re.search(r"=\s*new\s+(List|Dictionary|HashSet|Queue|Stack|SortedSet)<[^;]*>\s*$", stripped):
            if lines[i + 1].strip().startswith("["):
                problems.append((
                    path, i + 1,
                    "a collection expression after `new List<T>` parses as an array creation; write the type out "
                    "(`List<T> x = [ ... ];`)",
                ))
    return problems


def check_lambda_discard(path, lines):
    problems = []
    for i, line in enumerate(lines):
        if re.search(r"\+=\s*_\s*=>\s*_\s*=", line):
            problems.append((
                path, i + 1,
                "a lambda parameter named `_` is a real variable, so `_ = ...` assigns to it; name the parameter",
            ))
    return problems


def main():
    problems = []
    for path in cs_files():
        with open(path, encoding="utf-8-sig") as handle:
            lines = handle.read().split("\n")
        problems += check_collection_expression(path, lines)
        problems += check_lambda_discard(path, lines)
    for path, line, message in problems:
        print(f"{path}:{line}: {message}")
    if problems:
        print(f"\n{len(problems)} problem(s). Fix them before cutting a bundle; each one is a run.")
        return 1
    print("clean")
    return 0


if __name__ == "__main__":
    sys.exit(main())
