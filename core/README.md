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

## Licence

`LICENSE` and `NOTICE` are the upstream project's, carried with the code.
