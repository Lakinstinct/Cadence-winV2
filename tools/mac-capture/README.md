# Recording the macOS app as the reference

The Windows port is measured against the running macOS app, not against my idea of it. This folder records that app on a
macOS runner and hands back a named, listed set of images.

## What runs

`.github/workflows/capture-macos-reference.yml`, by hand or on a push to `ui`:

1. **Build.** Clones `ashwingopalsamy/Cadence` at the pinned commit, `swift build`, then `make app` to produce
   `build/Cadence.app`. This is the only proof that the reference compiles on the runner's toolchain.
2. **Stills.** `make snapshots` draws every screen and state with the app's own renderer, at 1x and 2x in both themes,
   into `docs/snapshots/suite` (736 files in the repository as it stands). Copied to `capture/stills/`.
3. **Check.** `make snapshots-check` draws them again and compares against the committed references, so a green run means
   the runner draws the same pixels the repository says it draws.
4. **Frames.** `tools/mac-capture/Frames.swift` is dropped into the app's snapshot target and renders filmstrips: the
   mark rising, sealing, breathing and crossfading, and Tempo's gesture beat by beat for all 49 poses. These are drawn
   from a time value, so they are exact and do not need a screen recorder.
5. **Probe (no longer run).** `probe-gui.sh` launches the bundled app and tries the real thing: `screencapture` of the display, of the
   windows, `screencapture -v` for video, and an AppleScript click on the menu-bar item. It then measures the results
   instead of trusting exit codes, because a capture without a screen-recording grant comes back as one flat colour.
6. **Manifest.** `manifest.py` lists every file with what it shows and repeats the logs' last lines.

## What a green run means, and what it does not

Green means: the app builds, every screen and state draws, the drawings match the committed references, the filmstrips
exist, and the display capture came back with real content.

It does not mean the interactive surface was driven. Hover, press, focus and menus are not captured by any of this: they
need a driving process with Accessibility permission, which a runner does not grant, or an Xcode UI test target, which
this project does not have. If `verdict.txt` says `BLOCKED`, the job fails with that line and the artifacts still upload,
so the result is known rather than assumed.

## Running it

It needs a repository with Actions. This repository is pushed by hand, so the first run happens after that push, and its
artifacts come back here for review.
