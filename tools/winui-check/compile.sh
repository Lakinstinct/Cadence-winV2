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

winui=$(ls "$HOME"/.nuget/packages/microsoft.windowsappsdk/*/lib/net6.0-windows10.0.18362.0/Microsoft.WinUI.dll 2>/dev/null | tail -1)
interactive=$(ls "$HOME"/.nuget/packages/microsoft.windowsappsdk/*/lib/net6.0-windows10.0.18362.0/Microsoft.InteractiveExperiences.Projection.dll 2>/dev/null | tail -1)
sdknet=$(ls "$HOME"/.nuget/packages/microsoft.windows.sdk.net.ref/*/lib/net8.0/Microsoft.Windows.SDK.NET.dll 2>/dev/null | tail -1)
winrt=$(ls "$HOME"/.nuget/packages/microsoft.windows.sdk.net.ref/*/lib/net8.0/WinRT.Runtime.dll 2>/dev/null | tail -1)
for f in "$winui" "$interactive" "$sdknet" "$winrt"; do
    [ -n "$f" ] || { echo "a reference assembly is missing; restore did not bring it"; exit 1; }
done

echo "== building the projects that build anywhere"
for project in Cadence.Contracts Cadence.DesignSystem Cadence.Capture Cadence.Preview Cadence.Contracts.Tests Cadence.DesignSystem.Tests; do
    "$dotnet" build "$project/$project.csproj" -c Release -v q --nologo >"$work/$project.log" 2>&1 || {
        echo "build failed: $project"; grep -E 'error' "$work/$project.log" | head -20; exit 1;
    }
done

refs=()
for d in "$refpack"/*.dll; do refs+=("-r:$d"); done
refs+=("-r:$winui" "-r:$interactive" "-r:$sdknet" "-r:$winrt")
refs+=("-r:$root/Cadence.Contracts/bin/Release/net10.0/Cadence.Contracts.dll")
refs+=("-r:$root/Cadence.DesignSystem/bin/Release/net10.0/Cadence.DesignSystem.dll")
refs+=("-r:$root/Cadence.Capture/bin/Release/net10.0/Cadence.Capture.dll")

csc=$(ls "$dotnetroot"/sdk/*/Roslyn/bincore/csc.dll 2>/dev/null | tail -1)
[ -n "$csc" ] || csc=$(ls "$HOME"/dotnet/sdk/*/Roslyn/bincore/csc.dll | tail -1)

status=0
compile() {
    local name=$1 target=$2 out=$3
    shift 3
    local files=()
    while IFS= read -r f; do files+=("$f"); done < <(find "$root/$name" -name '*.cs' -not -path '*/obj/*' -not -path '*/bin/*')
    echo "== compiling $name (${#files[@]} files)"
    local log="$work/$name.csc.log"
    "$dotnet" exec "$csc" -nologo -target:"$target" -nullable:enable -langversion:latest \
        -out:"$out" "${refs[@]}" "${files[@]}" "$work/GlobalUsings.cs" >"$log" 2>&1
    # CS1701/CS1702 are the compiler noting that the SDK's own assemblies were built against an older .NET; not ours.
    grep -P 'error|warning CS(?!1701|1702)' "$log" | head -40
    if grep -qE 'error CS[0-9]+' "$log"; then
        echo "FAILED: $name"
        status=1
    else
        echo "ok: $name type-checks against the real SDK"
    fi
}

compile Cadence.UI library "$work/Cadence.UI.dll"
# The harness is built against the UI assembly this run just produced, not an older copy.
refs+=("-r:$work/Cadence.UI.dll")
compile Cadence.UI.CaptureHarness exe "$work/Cadence.UI.CaptureHarness.dll"

exit "$status"
