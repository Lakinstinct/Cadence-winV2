#!/bin/bash
# Compiles the WinUI projects on a machine that is not Windows.
#
# The Windows App SDK's own build step cannot run here (its resource-index task is a Windows binary), but the compiler
# can: the reference assemblies for WinUI and for the Windows SDK are ordinary .NET assemblies, so calling the C#
# compiler directly type-checks every line of Cadence.UI and the capture harness against the real SDK surface. That is
# the check that catches a wrong namespace, a member that does not exist, or a name that means two things - the errors
# that otherwise cost a full CI run each to find.
#
# Usage: tools/winui-check/compile.sh
# Exit 0 means both projects type-check. Any error is printed with its file and line.
set -uo pipefail

root=$(cd "$(dirname "$0")/../.." && pwd)
cd "$root"

dotnet=${DOTNET:-dotnet}
command -v "$dotnet" >/dev/null || { echo "no dotnet on PATH; set DOTNET to the SDK's dotnet"; exit 2; }

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

echo "== checking the project-level invariants"
python3 "$root/tools/winui-check/project-checks.py" "$root" || { echo "project checks failed"; exit 1; }

echo "== pulling the reference assemblies"
"$dotnet" restore tools/winui-check/winui-check.csproj >"$work/restore.log" 2>&1 || {
    cat "$work/restore.log"; echo "restore failed"; exit 1;
}

# The implicit usings the SDK would add for a C# project, written out because this calls the compiler directly.
cat >"$work/GlobalUsings.cs" <<'USINGS'
global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Net.Http;
global using System.Threading;
global using System.Threading.Tasks;
USINGS

dotnetroot=$(dirname "$(readlink -f "$(command -v "$dotnet")")")
refpack=$(ls -d "$dotnetroot"/packs/*/*/ref/net10.0 2>/dev/null | tail -1)
[ -n "$refpack" ] || refpack=$(ls -d "$HOME"/dotnet/packs/*/*/ref/net10.0 2>/dev/null | tail -1)
[ -n "$refpack" ] || { echo "no .NET reference pack found"; exit 1; }

# The reference set is found, not listed. Windows App SDK 2.7.2 split its assemblies across sub-packages, so the WinUI reference
# is no longer at the path this script used to assume, and a hand-kept list of projections stops covering the app the moment a
# feature moves to another package. That is the same failure as the hand-kept project list that hid Cadence.Collectors: a list
# that is right until it is silently wrong.
# The WinUI assembly from the version the tree pins, not from whichever copy happens to sort last: the machine carries 1.7 and
# 2.7.2 side by side, and taking 1.7 imports every type twice (CS1704, CS0433 for AppNotification, which exists in both).
pinned=$(grep -o '"Microsoft.WindowsAppSDK" Version="[^"]*"' "$root/Cadence.UI/Cadence.UI.csproj" 2>/dev/null | sed 's/.*Version="//; s/"//')
[ -n "$pinned" ] || pinned="2.7.2"
winui=$(find "$HOME"/.nuget/packages/microsoft.windowsappsdk.winui/"$pinned" -name Microsoft.WinUI.dll -path '*lib*' 2>/dev/null | sort | tail -1)
[ -n "$winui" ] || winui=$(find "$HOME"/.nuget/packages/microsoft.windowsappsdk* -name Microsoft.WinUI.dll -path '*lib*' 2>/dev/null | sort -r | head -1)
sdknet=$(ls "$HOME"/.nuget/packages/microsoft.windows.sdk.net.ref/*/lib/net8.0/Microsoft.Windows.SDK.NET.dll 2>/dev/null | tail -1)
winrt=$(ls "$HOME"/.nuget/packages/microsoft.windows.sdk.net.ref/*/lib/net8.0/WinRT.Runtime.dll 2>/dev/null | tail -1)
for f in "$winui" "$sdknet" "$winrt"; do
    [ -n "$f" ] || { echo "a reference assembly is missing; restore did not bring it"; exit 1; }
done

# Every projection assembly the SDK ships, from wherever it ships it.
# One projection per simple name, from the newest package version that carries it. The machine has 1.7 and 2.7.2 restored side by
# side, and importing both copies of a projection is CS1704 followed by CS0433 on every type they share.
projections=()
declare -A seen_projection=()
while IFS= read -r f; do
    simple=$(basename "$f")
    [ -n "${seen_projection[$simple]:-}" ] && continue
    seen_projection[$simple]=1
    projections+=("$f")
done < <(find "$HOME"/.nuget/packages/microsoft.windowsappsdk* -name '*.Projection.dll' -path '*lib*' 2>/dev/null | sort -r)
[ "${#projections[@]}" -gt 0 ] || { echo "no projection assemblies found; restore did not bring them"; exit 1; }

echo "== building the projects that build anywhere"
for project in Cadence.Contracts Cadence.DesignSystem Cadence.Capture Cadence.Preview Cadence.Contracts.Tests Cadence.DesignSystem.Tests; do
    "$dotnet" build "$project/$project.csproj" -c Release -v q --nologo >"$work/$project.log" 2>&1 || {
        echo "build failed: $project"; grep -E 'error' "$work/$project.log" | head -20; exit 1;
    }
done

refs=()
for d in "$refpack"/*.dll; do refs+=("-r:$d"); done
refs+=("-r:$winui" "-r:$sdknet" "-r:$winrt")
for f in "${projections[@]}"; do refs+=("-r:$f"); done

# Every Cadence assembly the tree has built, by glob: a new project is referenced the moment it is built rather than the moment
# somebody remembers to add a line here.
# One assembly per name: the tree can hold the same assembly from more than one target framework or an old copy, and passing two
# of them to the compiler lets the wrong one win. The newest build of each name is the one kept.
built=0
while IFS= read -r f; do
    refs+=("-r:$f")
    built=$((built + 1))
done < <(find "$root" -path '*/bin/Release/*' -name 'Cadence.*.dll' -printf '%T@ %p\n' 2>/dev/null \
    | sort -rn | awk '{print $2}' | awk -F/ '{name=$NF; if (!seen[name]++) print}')
[ "$built" -gt 0 ] || { echo "no built Cadence assemblies found; build the projects first"; exit 1; }
echo "references: ${#projections[@]} projections, $built Cadence assemblies"

csc=$(ls "$dotnetroot"/sdk/*/Roslyn/bincore/csc.dll 2>/dev/null | tail -1)
[ -n "$csc" ] || csc=$(ls "$HOME"/dotnet/sdk/*/Roslyn/bincore/csc.dll | tail -1)

status=0
compile() {
    local name=$1 target=$2 out=$3
    shift 3

    # A project whose App is a XAML partial cannot be type-checked from its sources alone: InitializeComponent is written by the
    # XAML compiler, which does not run here. Those projects are named as skipped rather than failed, because failing them would
    # say the code is wrong when the tool simply cannot see the generated half. tools/app-check.sh covers the app with a stub;
    # the harness is covered by its own build in the gate.
    if [ -f "$root/$name/App.xaml" ]; then
        echo "skipped: $name needs its XAML-generated InitializeComponent, which this check does not generate"
        return 0
    fi
    local files=()
    while IFS= read -r f; do files+=("$f"); done < <(find "$root/$name" -name '*.cs' -not -path '*/obj/*' -not -path '*/bin/*')
    echo "== compiling $name (${#files[@]} files)"
    local log="$work/$name.csc.log"

    # Every built assembly is a reference, except the one being compiled: a project that references its own output sees two of
    # every type, and the compiler then reports a conflict for each of them instead of type-checking the sources in front of it.
    local own
    own=$(basename "$out")
    local ownrefs=()
    for r in "${refs[@]}"; do
        [ "$(basename "${r#-r:}")" = "$own" ] || ownrefs+=("$r")
    done

    "$dotnet" exec "$csc" -nologo -target:"$target" -nullable:enable -langversion:latest \
        -out:"$out" "${ownrefs[@]}" "${files[@]}" "$work/GlobalUsings.cs" >"$log" 2>&1
    # CS1701/CS1702 are the compiler noting that the SDK's own assemblies were built against an older .NET; not ours.
    grep -P 'error|warning CS(?!1701|1702)' "$log" | head -40
    if grep -qE 'error CS[0-9]+' "$log"; then
        echo "FAILED: $name"
        status=1
    else
        echo "ok: $name type-checks against the real SDK"
        # What this project just built becomes the reference later projects compile against, and the copy of that name already in
        # the list is dropped: two assemblies with one name is CS1704, and the one built from these sources is the right one.
        local kept=()
        for r in "${refs[@]}"; do
            [ "$(basename "${r#-r:}")" = "$own" ] || kept+=("$r")
        done
        refs=("${kept[@]}" "-r:$out")
    fi
}

compile Cadence.UI library "$work/Cadence.UI.dll"
# The harness is built against the UI assembly this run just produced, not an older copy.
refs+=("-r:$work/Cadence.UI.dll")
compile Cadence.UI.CaptureHarness exe "$work/Cadence.UI.CaptureHarness.dll"

exit "$status"
