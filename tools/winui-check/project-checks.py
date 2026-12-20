#!/usr/bin/env python3
"""Checks the project-level invariants a compiler cannot see, before a Windows run finds them.

Three things go wrong in this repository in ways the C# compiler never notices, and each of them costs a full CI round:

1. The SDK the build picks. The runner image carries many SDKs, and Windows App SDK 1.7's resource-index task resolves
   its tasks from a path that only exists in the 10.x layout, so a newer SDK is chosen it fails in MSBuild. global.json
   pins the version; this checks the pin exists and is the version actually in use here.
2. A project that no longer evaluates: a bad property, a missing import, a framework typo. `dotnet msbuild -getProperty`
   evaluates the project without building it, which works on any host.
3. The gate drifting from the build it stands in for: if Cadence.UI moves to a newer Windows App SDK and the gate keeps
   compiling against the old one, the gate starts passing things the real build rejects.

Usage: project-checks.py <repo-root>
"""
import json
import os
import re
import subprocess
import sys

PROJECTS = {
    "Cadence.Contracts/Cadence.Contracts.csproj": {"TargetFramework": "net10.0", "OutputType": "Library"},
    "Cadence.DesignSystem/Cadence.DesignSystem.csproj": {"TargetFramework": "net10.0", "OutputType": "Library"},
    "Cadence.Capture/Cadence.Capture.csproj": {"TargetFramework": "net10.0", "OutputType": "Library"},
    "Cadence.UI/Cadence.UI.csproj": {
        "TargetFramework": "net10.0-windows10.0.19041.0",
        "UseWinUI": "true",
        "WindowsPackageType": "None",
    },
    "Cadence.UI.CaptureHarness/Cadence.UI.CaptureHarness.csproj": {
        "TargetFramework": "net10.0-windows10.0.19041.0",
        "UseWinUI": "true",
        "OutputType": "WinExe",
        "WindowsAppSDKSelfContained": "true",
    },
}

# The gate's own restore project must ask for the same SDK packages the real projects ask for.
VERSIONED_PACKAGES = ["Microsoft.WindowsAppSDK"]
VERSION_SOURCES = [
    "Cadence.UI/Cadence.UI.csproj",
    "Cadence.UI.CaptureHarness/Cadence.UI.CaptureHarness.csproj",
    "tools/winui-check/winui-check.csproj",
]


def fail(message):
    print(f"FAIL: {message}")
    return False


DOTNET = "dotnet"


def check_sdk(root, dotnet):
    path = os.path.join(root, "global.json")
    if not os.path.exists(path):
        return fail("no global.json: the build would take whichever SDK the machine lists first")
    pinned = json.load(open(path)).get("sdk", {})
    version = pinned.get("version")
    roll = pinned.get("rollForward")
    if not version:
        return fail("global.json has no sdk.version")
    if roll != "latestPatch":
        return fail(f"global.json rolls forward with '{roll}', not 'latestPatch'")
    actual = subprocess.run([dotnet, "--version"], cwd=root, capture_output=True, text=True).stdout.strip()
    if actual != version:
        # latestPatch allows a newer patch of the same feature band, and nothing else.
        band = ".".join(version.split(".")[:2])
        if not actual.startswith(band + ".") or actual.split(".")[2] != version.split(".")[2]:
            return fail(f"global.json pins {version} but this machine resolves {actual}")
    print(f"ok: SDK pinned to {version}, resolved {actual}")
    return True


def check_projects(root, dotnet):
    ok = True
    for project, expected in PROJECTS.items():
        path = os.path.join(root, project)
        if not os.path.exists(path):
            ok = fail(f"{project} is missing")
            continue
        args = [dotnet, "msbuild", path, "-nologo"]
        for name in expected:
            args.append(f"-getProperty:{name}")
        result = subprocess.run(args, capture_output=True, text=True)
        if result.returncode != 0:
            ok = fail(f"{project} does not evaluate:\n{result.stdout[-800:]}{result.stderr[-800:]}")
            continue
        try:
            properties = json.loads(result.stdout)["Properties"]
        except Exception:
            # A single -getProperty prints the bare value rather than a JSON object.
            lines = [line.strip() for line in result.stdout.splitlines() if line.strip()]
            if len(expected) == 1 and lines:
                properties = {next(iter(expected)): lines[-1]}
            else:
                ok = fail(f"{project} did not report its properties")
                continue
        matched = True
        for name, value in expected.items():
            if properties.get(name) != value:
                fail(f"{project}: {name} is {properties.get(name)!r}, expected {value!r}")
                matched = False
                ok = False
        if matched:
            print(f"ok: {project} evaluates ({', '.join(f'{k}={v}' for k, v in properties.items())})")
    return ok


def check_every_project_builds(root, dotnet):
    """The Windows workflow builds every csproj it finds, so a project with nothing to compile fails there.

    That happened: the restore-only project in tools/winui-check had no source files, and the build stopped with "no
    inputs" on the runner. This check catches the whole class, for any project added later.
    """
    ok = True
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = [d for d in dirnames if d not in ("bin", "obj", ".git", "vendor")]
        for name in filenames:
            if not name.endswith(".csproj"):
                continue
            project = os.path.join(dirpath, name)
            # What matters is what the project actually compiles, not what is on disk: a project can disable the default
            # globbing and then hold a source file it never includes. This asks MSBuild for its Compile items.
            result = subprocess.run(
                [DOTNET, "msbuild", project, "-nologo", "-getItem:Compile"], capture_output=True, text=True
            )
            if result.returncode != 0:
                ok = fail(f"{os.path.relpath(project, root)} does not evaluate")
                continue
            try:
                items = json.loads(result.stdout)["Items"]["Compile"]
            except Exception:
                ok = fail(f"{os.path.relpath(project, root)} did not report its compile items")
                continue
            if not items:
                ok = fail(
                    f"{os.path.relpath(project, root)} compiles nothing; the workflow builds every project and would fail on it"
                )
            else:
                print(f"ok: {os.path.relpath(project, root)} compiles {len(items)} file(s)")
    return ok


def check_versions(root):
    ok = True
    for package in VERSIONED_PACKAGES:
        seen = {}
        for source in VERSION_SOURCES:
            path = os.path.join(root, source)
            if not os.path.exists(path):
                continue
            text = open(path).read()
            match = re.search(
                r'PackageReference\s+Include="' + re.escape(package) + r'"\s+Version="([^"]+)"', text
            )
            if match:
                seen[source] = match.group(1)
        if len(set(seen.values())) > 1:
            ok = fail(f"{package} versions disagree: " + ", ".join(f"{k}={v}" for k, v in seen.items()))
        elif seen:
            print(f"ok: {package} {next(iter(seen.values()))} in {len(seen)} projects")
    return ok


def main():
    root = sys.argv[1] if len(sys.argv) > 1 else "."
    dotnet = os.environ.get("DOTNET", "dotnet")
    global DOTNET
    DOTNET = dotnet
    results = [
        check_sdk(root, dotnet),
        check_projects(root, dotnet),
        check_versions(root),
        check_every_project_builds(root, dotnet),
    ]
    return 0 if all(results) else 1


if __name__ == "__main__":
    sys.exit(main())
