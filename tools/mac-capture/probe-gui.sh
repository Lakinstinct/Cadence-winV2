#!/bin/bash
# No longer run by the workflow: screen capture needs a screen-recording consent click that a hosted runner
# cannot give, proven on the runner. The reference is drawn by the app's own views instead. Kept as the record of
# what was tried and what it returned.
# Probes whether a macOS CI runner can really show and capture the app's windows.
#
# It launches the bundled app against a throwaway CADENCE_HOME, waits for it, captures the display with `screencapture`,
# records a few seconds of video, and then checks the results rather than trusting the exit codes: a capture that is
# all one colour is a failed capture, which is what a runner without a screen-recording grant returns. Every result,
# including the errors, is written to PROBE.md with a single verdict line.
#
#   probe-gui.sh <path to Cadence.app> <output directory>
set -uo pipefail

APP="${1:?usage: probe-gui.sh Cadence.app out-dir}"
OUT="${2:?usage: probe-gui.sh Cadence.app out-dir}"
mkdir -p "$OUT"
REPORT="$OUT/PROBE.md"
HOME_DIR="$(mktemp -d)/cadence-home"
mkdir -p "$HOME_DIR"

say() { printf '%s\n' "$*" >> "$REPORT"; }
run() { printf '$ %s\n' "$*" >> "$REPORT"; "$@" >> "$REPORT" 2>&1; printf 'exit=%s\n\n' "$?" >> "$REPORT"; }

: > "$REPORT"
say "# GUI capture probe"
say ""
say "Runner: $(sw_vers -productVersion) $(uname -m), session: $(launchctl managername 2>/dev/null || echo unknown)"
say ""
say "## Display"
run system_profiler SPDisplaysDataType
run osascript -e 'tell application "Finder" to get bounds of window of desktop'

say "## Launch"
CADENCE_HOME="$HOME_DIR" "$APP/Contents/MacOS/Cadence" > "$OUT/app-stdout.log" 2>&1 &
APP_PID=$!
say "pid $APP_PID, waiting 8 s"
sleep 8
if kill -0 "$APP_PID" 2>/dev/null; then say "app still running"; else say "app exited early, see app-stdout.log"; fi
run osascript -e 'tell application "System Events" to get name of every process whose background only is false'

say "## Full screen capture"
run screencapture -x -t png "$OUT/screen-full.png"

say "## Window capture"
# The app is an accessory app with a menu-bar item, so its own windows are only there once one is opened.
run osascript -e 'tell application "System Events" to tell process "Cadence" to get name of every window'
run screencapture -x -o -t png "$OUT/screen-windows.png"

say "## Video capture, 5 s"
run screencapture -v -V 5 -x "$OUT/screen.mov"

say "## Menu-bar item, driven by AppleScript"
run osascript -e 'tell application "System Events" to tell process "Cadence" to click menu bar item 1 of menu bar 2'

say "## Verdict"
VERDICT=$(python3 - "$OUT" <<'PY'
import os, struct, sys, subprocess, tempfile
out = sys.argv[1]

def mean_luma(path):
    """Mean luminance 0-255 of a PNG, via sips to an uncompressed BMP so nothing but the standard library is needed."""
    if not os.path.exists(path) or os.path.getsize(path) == 0:
        return None
    bmp = os.path.join(tempfile.mkdtemp(), "small.bmp")
    r = subprocess.run(["sips", "-s", "format", "bmp", "--resampleWidth", "64", path, "--out", bmp],
                       capture_output=True)
    if r.returncode != 0 or not os.path.exists(bmp):
        return None
    data = open(bmp, "rb").read()
    offset = struct.unpack_from("<I", data, 10)[0]
    width = struct.unpack_from("<i", data, 18)[0]
    height = abs(struct.unpack_from("<i", data, 22)[0])
    bits = struct.unpack_from("<H", data, 28)[0]
    if bits not in (24, 32):
        return None
    stride = ((width * bits // 8) + 3) // 4 * 4
    total, count = 0, 0
    for y in range(height):
        row = offset + y * stride
        for x in range(width):
            p = row + x * (bits // 8)
            b, g, r = data[p], data[p + 1], data[p + 2]
            total += 0.2126 * r + 0.7152 * g + 0.0722 * b
            count += 1
    return total / count if count else None

lines = []
blocked = False
for name in ("screen-full.png", "screen-windows.png"):
    path = os.path.join(out, name)
    size = os.path.getsize(path) if os.path.exists(path) else 0
    luma = mean_luma(path)
    lines.append(f"{name}: {size} bytes, mean luminance {'n/a' if luma is None else round(luma, 1)}")
    if size == 0 or luma is None or luma < 1.0 or luma > 254.0:
        blocked = True

mov = os.path.join(out, "screen.mov")
if os.path.exists(mov) and os.path.getsize(mov) > 1000:
    lines.append(f"screen.mov: {os.path.getsize(mov)} bytes")
else:
    lines.append("screen.mov: missing or empty")
    blocked = True

print(("BLOCKED" if blocked else "USABLE") + ": " + "; ".join(lines))
PY
)
say "$VERDICT"
printf '%s\n' "$VERDICT" > "$OUT/verdict.txt"

kill "$APP_PID" 2>/dev/null
wait "$APP_PID" 2>/dev/null
cat "$REPORT"
