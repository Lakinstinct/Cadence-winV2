#!/usr/bin/env python3
"""Fail if the compile mirror has drifted from the project it mirrors.

The mirror exists so Harness.cs meets a compiler before a run does. It is a hand-written copy of the real project's
inputs, and a copy that drifts is worse than no copy: a file added to Cadence.UI.CaptureHarness and not to the mirror
leaves the check green while the real project breaks, which is the same failure it was built to prevent, one step
further from the cause.

So this reads the real csproj's compile inputs - the default glob of *.cs under the project when EnableDefaultItems is
on, its explicit <Compile Include> items either way - subtracts the removals the mirror declares with their reasons, and
compares the result with what the mirror compiles. Either side having something the other does not is an exit 1 that
names the files.

What it cannot do: the mirror has no XAML, no manifest and no PRI, so a new .xaml file is invisible to it. That is
reported as a note, not a failure, because the answer is "the mirror will not cover this", not "the mirror is wrong".
"""
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REAL = ROOT / "Cadence.UI.CaptureHarness" / "Cadence.UI.CaptureHarness.csproj"
MIRROR = Path(__file__).resolve().parent / "Cadence.UI.CaptureHarness.CompileCheck.csproj"
NS = "{http://schemas.microsoft.com/developer/msbuild/2003}"


def items(csproj, name):
    """Every <Compile>/<Page> item in a project, with the path resolved against that project's directory."""
    tree = ET.parse(csproj)
    out = []
    for el in tree.iter():
        tag = el.tag.replace(NS, "")
        if tag == name:
            inc = el.get("Include")
            if inc:
                out.append((csproj.parent / inc.replace("\\", "/")).resolve())
    return out


def default_items_on(csproj):
    tree = ET.parse(csproj)
    for el in tree.iter():
        if el.tag.replace(NS, "") == "EnableDefaultItems":
            return (el.text or "").strip().lower() != "false"
    return True


def real_compiles():
    found = set(items(REAL, "Compile"))
    if default_items_on(REAL):
        for path in REAL.parent.rglob("*.cs"):
            if {"bin", "obj"} & set(path.parts):
                continue
            found.add(path.resolve())
    return found


def mirror_compiles():
    return set(items(MIRROR, "Compile"))


def main():
    real = real_compiles()
    mirror = mirror_compiles()
    # <Compile Remove> is read by items() only when it is an Include; parse the removals directly.
    tree = ET.parse(MIRROR)
    removed = set()
    for el in tree.iter():
        if el.tag.replace(NS, "") == "Compile" and el.get("Remove"):
            removed.add((MIRROR.parent / el.get("Remove").replace("\\", "/")).resolve())

    expected = real - removed
    missing = sorted(expected - mirror)
    extra = sorted(mirror - expected)
    unexplained = sorted(removed - real)

    def show(paths):
        return "\n".join("  " + str(p.relative_to(ROOT)) for p in paths)

    failed = False
    if missing:
        failed = True
        print("check-mirror: the real project compiles these and the mirror does not:")
        print(show(missing))
    if extra:
        failed = True
        print("check-mirror: the mirror compiles these and the real project does not:")
        print(show(extra))
    if unexplained:
        failed = True
        print("check-mirror: the mirror removes files the real project no longer has:")
        print(show(unexplained))
    if failed:
        print("\nAdd or remove the file in tools/harness-compile-check/Cadence.UI.CaptureHarness.CompileCheck.csproj,")
        print("or, if the real project has dropped it, drop it there too.")
        return 1

    xaml = sorted(p.name for p in REAL.parent.glob("*.xaml"))
    if xaml:
        print("check-mirror: %d .cs files match; note the mirror does not compile the XAML (%s), so markup errors"
              % (len(mirror), ", ".join(xaml)))
        print("             are still only caught by the runner.")
    else:
        print("check-mirror: %d .cs files match." % len(mirror))
    return 0


if __name__ == "__main__":
    sys.exit(main())
