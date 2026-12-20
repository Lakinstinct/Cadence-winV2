# The core

This is the Swift core the Windows app runs, taken from `Cadence-win-main` (the earlier Windows port) at `f6923f3` and
placed here unchanged, so the bridge has a real core to talk to instead of a test double. Nothing in it has been edited
to fit the shell: the shell fits the core.

Why it is here rather than rewritten: it is the same `CadenceCore` the macOS app uses, already made portable. It builds
and tests on Linux and Windows from one manifest, with three platform pieces:

- `Sources/CSQLite` is the vendored SQLite amalgamation (public domain), so no system library or pkg-config is needed.
- `Sources/CCred` is the Windows Credential Manager shim, the Keychain twin for named secrets.
- `Sources/CCadenceShim` is a two-function C shim for a glibc call the Swift Glibc module does not expose.

The targets are `CadenceCore` (store, ledger, config, day story, findings, presence, proof, canonical JSON, hashing),
`CadenceIngest` (envelope ingest), `CadenceLogic` (the Foundation-only half of the Mac's UI target: day clock,
notification horizon and plan, day model, writer, loaders), `CadenceMCP` (the MCP server) and `cadence` (the CLI).

## Building it on this machine

A Swift 6.2 Linux toolchain is installed for the build box:

```sh
export PATH="$HOME/swift-dl/swift-6.2-RELEASE-ubuntu22.04/usr/bin:$PATH"
cd core
swift build -c debug --target CadenceCore --jobs 1     # about 95 seconds from a clean .build
```

A build killed by a timeout leaves `core/.build/.lock` behind and the next `swift build` then waits on it forever with no
output. `rm -f core/.build/.lock` before retrying. That is a property of this build box, not of the package.

There is a second and worse build-box problem: a **second** `swift build` in a warm `.build` hangs at "Planning build"
with no output at all, every time, while a fresh `.build` builds normally and a throwaway package in `/tmp` builds in a
second. So each target has to be built from a clean `.build`, which costs about 90 seconds for `CadenceCore` alone and
does not fit in one build window for the whole package. Until that is worked around (a scratch path per target, or
building on the runner), the CLI is built in pieces across several calls, and anything that needs the built CLI has to
wait for it.

## Typechecking here without a package build

The package manager will not do a second build in a warm tree on this box, but `swiftc` will typecheck the bridge against
modules emitted from the tree, in about half a minute. The one flag that matters is `-parse-as-library`: SwiftPM passes it
for every module, and without it `swiftc` treats the file as top-level code and rejects the Mac's main-actor default
arguments (`DayClock.swift:244`, `WindowNavigation.swift:43`) that the package build accepts. With it, an emit-module of
`CadenceCore` and then `CadenceLogic` succeeds, and `swiftc -typecheck` over `Sources/CadenceBridge` runs in a second:

```
swiftc -parse-as-library -emit-module -swift-version 6 -module-name CadenceCore \
  -emit-module-path /tmp/cl/CadenceCore.swiftmodule -I $B/Modules $MAPS $(find Sources/CadenceCore -name '*.swift')
swiftc -parse-as-library -emit-module -swift-version 6 -module-name CadenceLogic \
  -emit-module-path /tmp/cl/CadenceLogic.swiftmodule -I /tmp/cl -I $B/Modules $MAPS Sources/CadenceLogic/*.swift \
  Sources/CadenceLogic/Housekeeping/*.swift Sources/CadenceLogic/Presence/*.swift
swiftc -typecheck -parse-as-library -swift-version 6 -I /tmp/cl -I $B/Modules $MAPS Sources/CadenceBridge/*.swift
```

`scripts/build-harness.sh` does all of it, including building the three modules as libraries, typechecking the whole CLI
target against them, and running the harness, in about 40 seconds. Run it from `core/`, not the repository root: its paths
are relative to the package. The CLI typecheck is there because the CLI is where the
async-lock and pipe errors would otherwise first appear on the runner. It is the check to run before a commit that touches the bridge. The harness is the package's own
`BridgeHarness` target, so CI builds and runs it with `swift run --package-path core BridgeHarness` on both platforms.

`$B` is `.build/x86_64-unknown-linux-gnu/debug` and `$MAPS` is the two `-Xcc -fmodule-map-file=` pairs for `CCadenceShim`
and `CSQLite`. Emit the core's module again whenever a file under `Sources/CadenceCore` changes, and the logic module
whenever `Sources/CadenceLogic` does. This checks the bridge and nothing else: the CLI and the tests are still the runner's.

## Licence

`LICENSE` and `NOTICE` are the upstream project's, carried with the code.
