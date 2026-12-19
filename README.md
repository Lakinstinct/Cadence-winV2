# Cadence for Windows

A native Windows build of Cadence, being built to full parity with the macOS app.

The macOS app is the reference: the same workflow, the same screens, the same behaviour. Where
this build and the Mac disagree, the Mac is right and this is the bug.

Nothing here is a web wrapper. It is a native Windows application, and it is built to match the
Mac screen for screen rather than to approximate it.

## Where the work is

- `docs/native-windows/` is the record so far: the UI parity inventory, the component mapping, every token with its exact
  value, the tray mark states and their motion, the icons, the typeface plan, and the contract the interface binds to.
  Start at `docs/native-windows/README.md`.
- `Cadence.Contracts/` is the boundary between the interface and the core: 51 calls, the eight errors and the DTOs, with
  ten tests. It holds no WinUI, so it builds and is tested anywhere.
- `tools/mac-capture/` and `.github/workflows/` record the macOS reference on a macOS runner, so parity is measured
  against the running app rather than against opinion.

No Windows screen exists yet. Nothing in this repository claims a screen works.
