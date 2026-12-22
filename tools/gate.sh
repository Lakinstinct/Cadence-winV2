#!/usr/bin/env bash
# The gate a commit has to pass, in one command, so no step of it is remembered rather than run.
#
# It exists because of a real failure: a commit changed a sentence in a pane and left the test that asserts that sentence
# behind, and it went up red because the build and the harness check passed while the test suites were never run. The build
# cannot catch a stale expectation; only the suites can. Run this before every commit, not before every bundle.
#
#   ./tools/gate.sh            the whole gate
#   ./tools/gate.sh --quick    everything but the suites (for a commit that touches only comments or docs)
#
# Exits non-zero on the first thing that fails, and prints which step it was.
set -uo pipefail
cd "$(dirname "$0")/.." || exit 1

QUICK=0
for argument in "$@"; do
  [ "$argument" = "--quick" ] && QUICK=1
done

export PATH="$HOME/.dotnet:$PATH"

step() { printf '\n== %s\n' "$1"; }

step "the interface builds"
dotnet build Cadence.UI/Cadence.UI.csproj -c Release -v q --nologo \
  -p:EnableWindowsTargeting=true -p:AppxGeneratePriEnabled=false -p:EnableMsixTooling=false || {
  echo "FAILED: the interface did not build"; exit 1; }

if [ "$QUICK" -eq 0 ]; then
  for suite in Cadence.DesignSystem.Tests Cadence.Contracts.Tests Cadence.Tests; do
    step "$suite"
    dotnet test "$suite/$suite.csproj" -c Release --nologo -v q || {
      echo "FAILED: $suite"; exit 1; }
  done
fi

step "the capture harness compiles"
./tools/harness-check.sh || { echo "FAILED: the harness did not compile"; exit 1; }

step "the trace and shape checks"
python3 tools/pre-bundle-check.py || { echo "FAILED: pre-bundle checks"; exit 1; }

printf '\nthe gate passed\n'
