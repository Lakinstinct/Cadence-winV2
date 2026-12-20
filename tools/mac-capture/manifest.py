#!/usr/bin/env python3
"""Writes the manifest for a capture run: every file, what it shows, and what the run proved.

Reads the output directory the workflow built and prints Markdown to stdout. Nothing is inferred: a section says what the
log beside it says, and a missing log is reported as missing.
"""
import os
import re
import sys
from collections import Counter, defaultdict

root = sys.argv[1] if len(sys.argv) > 1 else "capture"
out = []
say = out.append

def count(path, pattern=".png"):
    n = 0
    for _, _, files in os.walk(path):
        n += sum(1 for f in files if f.endswith(pattern))
    return n

def log_line(name):
    path = os.path.join(root, name)
    if not os.path.exists(path):
        return f"{name}: missing"
    text = open(path, errors="replace").read()
    tail = [l for l in text.strip().splitlines() if l.strip()]
    return f"{name}: {tail[-1] if tail else 'empty'}"

say("# Capture manifest\n")
say(f"Source: `ashwingopalsamy/Cadence` at the commit the workflow pins. Runner: macOS.\n")

stills = os.path.join(root, "stills")
say("## Stills, drawn by the app's own renderer\n")
say("Every screen and state at 1x and 2x in both themes, rendered by the app's views rather than photographed from a\nwindow. These are the references the parity documents point at.\n")
if os.path.isdir(stills):
    per_surface = Counter()
    for name in sorted(os.listdir(stills)):
        surface = os.path.join(stills, name)
        if os.path.isdir(surface):
            per_surface[name] = count(surface)
    say("| Surface | Files |")
    say("|---|---:|")
    for name, n in sorted(per_surface.items()):
        say(f"| {name} | {n} |")
    say(f"| **total** | **{count(stills)}** |")
else:
    say("_No stills were produced._")
say("")

frames = os.path.join(root, "frames")
say("## Frame-by-frame filmstrips\n")
say("The mark and Tempo take a time value, so their motion is drawn frame by frame. Named `<animation>/<state>-<percent>`\nfor the mark, and `<pose>-beat<beat>` for Tempo, each in light and dark.\n")
if os.path.isdir(frames):
    groups = Counter()
    for dirpath, _, files in os.walk(frames):
        rel = os.path.relpath(dirpath, frames)
        groups[rel if rel != "." else "(root)"] += sum(1 for f in files if f.endswith(".png"))
    say("| Filmstrip | Frames |")
    say("|---|---:|")
    for name, n in sorted(groups.items()):
        say(f"| {name} | {n} |")
    say(f"| **total** | **{count(frames)}** |")
else:
    say("_No filmstrips were produced._")
say("")

say("## Coverage\n")
coverage = os.path.join(root, "coverage.md")
if os.path.exists(coverage):
    say(open(coverage, errors="replace").read().strip())
else:
    say("_No coverage table was written, so coverage is unproven._")
say("")

say("## Real windows on the runner\n")
say("Nothing is claimed here. Screen capture needs a screen-recording consent click that a hosted runner cannot give,")
say("so the reference is drawn by the app's own views instead of photographed from a window. See the workflow comment.")
say("")

say("## Logs\n")
for name in ("build.log", "bundle.log", "snapshots.log", "snapshots-check.log", "frames.log"):
    say(f"- {log_line(name)}")

print("\n".join(out))
