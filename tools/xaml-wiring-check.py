#!/usr/bin/env python3
"""Checks that every handler named in XAML exists as a method in the C# beside it.

tools/app-check.sh compiles the app's C# with the XAML generator stubbed out, which is what lets the gate see the shell at all.
The cost of the stub is that a handler renamed in the markup and not in the code compiles in the gate and fails on the runner.
This closes that one gap without the XAML compiler: it reads the attribute values out of the markup and looks each one up in the
partial class's source. It does not check bindings, names or anything the generator itself would write; app-check's stub covers
the names, and this covers the handlers.
"""
import pathlib
import re
import sys

HANDLER = re.compile(r'\b(Click|Checked|Unchecked|Toggled|SelectionChanged|TextChanged|Loaded|SizeChanged|'
                     r'PointerPressed|PointerReleased|PointerEntered|PointerExited|Expanded|Collapsed|'
                     r'ValueChanged|DragItemsCompleted|ItemClick|DoubleTapped|KeyDown|GotFocus|LostFocus)="([A-Za-z_][A-Za-z0-9_]*)"')

root = pathlib.Path(__file__).resolve().parent.parent
failures = []
checked = 0

for markup in sorted(root.glob("**/*.xaml")):
    if any(part in {"obj", "bin"} for part in markup.parts):
        continue
    source = markup.with_suffix(".xaml.cs")
    if not source.exists():
        continue
    code = source.read_text(encoding="utf-8")
    for event, handler in HANDLER.findall(markup.read_text(encoding="utf-8")):
        checked += 1
        if not re.search(rf'\b{re.escape(handler)}\s*\(', code):
            failures.append(f"{markup.relative_to(root)}: {event}=\"{handler}\" has no method {handler} in {source.name}")

for failure in failures:
    print(f"xaml-wiring: {failure}", file=sys.stderr)
print(f"xaml-wiring: {checked} handler(s) across {len(list(root.glob('**/*.xaml')))} sheet(s), {len(failures)} missing")
sys.exit(1 if failures else 0)
