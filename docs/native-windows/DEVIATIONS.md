# Deviations from the macOS source, one line each

Every entry is a place where the Windows port does not match the macOS app yet. They are listed here so they are visible
in the parity report rather than only in the file that carries them. A deviation is removed from this list when the
capture that shows it gone exists.

| # | Where | Deviation | Why | Status |
|---|---|---|---|---|
| D-1 | `Cadence.UI/Screens/IssueBanner.cs`, port of `Window/IssueBanner.swift` | SwiftUI aligns the banner row on first text baseline; the port top-aligns the text column and centres the buttons | WinUI has no baseline alignment between a text stack and a button | Open |

## What a deviation is not

A deviation is not permission to redesign. It is the smallest possible difference, recorded, with a reason and a plan to
close it. Anything larger than that is not a port and belongs in `COMPONENT-AUDIT.md` as an addition instead.
