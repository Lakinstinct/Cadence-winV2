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

# The tests run in UTC, which is the runner's zone. Two tests compared a clock time built at a fixed offset with one the code
# converted to the machine's zone, so they passed here and failed on the runner: a green gate that only holds in one timezone
# is not a gate. TZ is set for the test processes only, and an explicit TZ in the environment still wins.
if [ "$QUICK" -eq 0 ]; then
  for suite in Cadence.DesignSystem.Tests Cadence.Contracts.Tests Cadence.Tests; do
    step "$suite"
    TZ=${TZ:-UTC} dotnet test "$suite/$suite.csproj" -c Release --nologo -v q || {
      echo "FAILED: $suite"; exit 1; }
  done
fi

step "the capture harness compiles"
./tools/harness-check.sh || { echo "FAILED: the harness did not compile"; exit 1; }

# The app itself. `dotnet build Cadence.App` cannot run here - its XAML makes the XAML compiler run, and that crashes on Linux -
# so for a long time nothing in this gate compiled the shell, and five errors in App.xaml.cs reached the runner while every suite
# was green. This compiles the app's C# against its references with the generated members stubbed. It does not compile the XAML.
step "the app's C# compiles"
./tools/app-check.sh || { echo "FAILED: the app's C# did not compile"; exit 1; }
# The full type check: every Cadence assembly the tree has built plus every projection the SDK ships, against the real compiler.
# app-check compiles the app against its projects; this one compiles each project's sources with the whole reference set, so a
# type that resolves in a project's own csproj but not in the tree is caught here.
./tools/winui-check/compile.sh || { echo "FAILED: a project did not type-check against the full reference set"; exit 1; }
# app-check stubs the XAML generator, so a handler renamed in the markup and not in the code would compile there and fail on the
# runner. This reads the handlers out of the markup and looks each one up in the partial class.
python3 tools/xaml-wiring-check.py || { echo "FAILED: XAML names a handler the C# does not have"; exit 1; }
# The workflow's own mistakes, which no compiler sees: a read-only PowerShell variable assigned, or a permission on the wrong job
# from the one whose step uses it. Both cost a run tonight.
python3 tools/winui-check/workflow-lint.py . || { echo "FAILED: a workflow would fail for a reason the log would not show"; exit 1; }

step "the trace and shape checks"
python3 tools/pre-bundle-check.py || { echo "FAILED: pre-bundle checks"; exit 1; }
# The script that moves rows on a run's proof used to write its own sentence over the strongest line a row can hold - a
# picture somebody read - and clear the note beside it. The self-test holds that down, and it runs here so the fix is not a
# comment: without this line the next edit to apply-proven could quietly downgrade the ledger again.
python3 tools/apply-proven.py --self-test || { echo "FAILED: apply-proven would overwrite a stronger line"; exit 1; }

printf '\nthe gate passed\n'
