#!/usr/bin/env python3
"""Checks that a render run covered every surface, theme and scale, and says so in a table.

The expected numbers are the committed references in the macOS repository: 24 mark states and 49 Tempo poses, each in
light and dark at 1x and 2x, plus every screen, panel, sheet and settings pane. A run that renders fewer is a shortfall
and fails here rather than passing quietly, and a run that renders more is reported as new coverage rather than an error.

Usage: coverage.py <stills-directory>
"""
import os
import sys
from collections import Counter, defaultdict

EXPECTED = {
    "first-run": 24,
    "insights": 8,
    "log-inbox": 12,
    "marks": 96,
    "panel": 48,
    "proof": 8,
    "recap": 24,
    "settings": 32,
    "sheets": 32,
    "tempo": 196,
    "today": 230,
}

THEMES = ("light", "dark")
SCALES = ("@1x", "@2x")


def main() -> int:
    if len(sys.argv) < 2:
        print("usage: coverage.py <stills-directory>", file=sys.stderr)
        return 2
    root = sys.argv[1]
    if not os.path.isdir(root):
        print(f"FAIL: no stills directory at {root}", file=sys.stderr)
        return 1

    counts = Counter()
    themes = defaultdict(Counter)
    scales = defaultdict(Counter)
    for dirpath, _, files in os.walk(root):
        surface = os.path.relpath(dirpath, root).split(os.sep)[0]
        for name in files:
            if not name.endswith(".png"):
                continue
            counts[surface] += 1
            for theme in THEMES:
                if f"-{theme}" in name:
                    themes[surface][theme] += 1
            for scale in SCALES:
                if scale in name:
                    scales[surface][scale] += 1

    problems = []
    print("| Surface | Files | Expected | Light | Dark | 1x | 2x |")
    print("|---|---:|---:|---:|---:|---:|---:|")
    for surface in sorted(set(counts) | set(EXPECTED)):
        got = counts.get(surface, 0)
        want = EXPECTED.get(surface)
        light = themes[surface].get("light", 0)
        dark = themes[surface].get("dark", 0)
        one = scales[surface].get("@1x", 0)
        two = scales[surface].get("@2x", 0)
        print(f"| {surface} | {got} | {want if want is not None else 'new'} | {light} | {dark} | {one} | {two} |")
        if want is not None and got < want:
            problems.append(f"{surface}: {got} files, expected {want}")
        if got and not light:
            problems.append(f"{surface}: no light renders")
        if got and not dark:
            problems.append(f"{surface}: no dark renders")
        if got and not one:
            problems.append(f"{surface}: no 1x renders")
        if got and not two:
            problems.append(f"{surface}: no 2x renders")

    print()
    if problems:
        print("FAIL: the run did not cover everything it must.")
        for problem in problems:
            print(f"  - {problem}")
        return 1
    print(f"OK: {sum(counts.values())} renders across {len(counts)} surfaces, every theme and both scales.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
