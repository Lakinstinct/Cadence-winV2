#!/bin/sh
# Compile the capture harness's C# on a machine that is not Windows.
#
# `dotnet build Cadence.Tests` does not reference Cadence.UI.CaptureHarness, and the harness project itself cannot build
# here - its XAML compiler, MakePri and mt.exe are Windows binaries. A mistake in Harness.cs therefore reaches a run and
# is reported as a failed build, which is what happened to b945328 (run 51273544069). This builds a mirror of the harness
# project instead: same sources, same packages, same project references, no XAML, no manifest, no PRI.
#
# It proves the C# compiles. It does not prove the markup, the manifest or the packaged app work - those need Windows.
set -e
cd "$(dirname "$0")/.."
python3 tools/harness-compile-check/check-mirror.py
dotnet build tools/harness-compile-check/Cadence.UI.CaptureHarness.CompileCheck.csproj \
  -c Release -p:Platform=x64 -p:EnableWindowsTargeting=true \
  -p:AppxGeneratePriEnabled=false -p:ShouldComputeInputPris=false "$@"
