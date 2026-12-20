#!/bin/bash
# Runs the macOS snapshot comparison and decides, honestly, whether a failure is the code's or the runner's.
#
# The comparison refuses to run when the machine has Reduce Motion, Reduce Transparency, Increase Contrast, Differentiate
# Without Colour or Invert Colours on, because every view draws differently under them and the references were recorded
# with all five off. That refusal is a failed test, so a run that cannot turn the settings off must say so out loud
# rather than letting a skipped comparison look like a pass.
#
# Usage: check-snapshots.sh <log-file> <exemption-file> <settings-clean: yes|no>
# Exit 0 only when the comparison passed, or when the single failure is the display-settings guard and that is written
# down as an exemption. Any other failure exits 1 with the failing test names.
set -uo pipefail

log=${1:?log file}
exemption=${2:?exemption file}
settings_clean=${3:-no}

mkdir -p "$(dirname "$log")" "$(dirname "$exemption")"
make snapshots-check >"$log" 2>&1
status=$?
cat "$log"

if [ "$status" -eq 0 ]; then
    echo "comparison passed: every drawn surface matches its committed reference"
    rm -f "$exemption"
    exit 0
fi

# Only the per-test result lines count: the run's own summary line also starts with the same mark.
failures=$(grep -c '^✘ Test "' "$log" 2>/dev/null || true)
settings_failures=$(grep '^✘ Test "' "$log" 2>/dev/null | grep -c 'theMachineShowsItsDefaultDisplaySettings' || true)

if [ "$settings_clean" != "yes" ] && [ "${failures:-0}" -gt 0 ] && [ "${failures:-0}" -eq "${settings_failures:-0}" ]; then
    {
        echo "# Comparison exemption"
        echo
        echo "The snapshot comparison could not run on this runner. Its only failure was the display-settings guard:"
        echo "the machine has one or more of Reduce Motion, Reduce Transparency, Increase Contrast, Differentiate Without"
        echo "Colour and Invert Colours on, and the references were recorded with all five off."
        echo
        echo "The workflow tried to turn them off before comparing, and the result is in \`display-settings.txt\`:"
        echo
        echo '```'
        cat "$(dirname "$log")/display-settings.txt" 2>/dev/null || echo "no display-settings.txt was written"
        echo '```'
        echo
        echo "So the drawings in \`stills/\` are real renders of the real views, but they have **not** been compared with the"
        echo "committed references on this run. Treat them as new evidence, not as a proven match."
    } >"$exemption"
    echo "::warning::Snapshot comparison could not run: the runner's display settings could not be turned off. Written to $(basename "$exemption")."
    exit 0
fi

echo "::error::Snapshot comparison failed for reasons other than the display settings."
grep '^✘ Test "' "$log" 2>/dev/null | sed 's/^/  /' || true
exit 1
