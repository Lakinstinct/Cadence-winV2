# The mark's motion in the Windows tray

His instruction: replicate the Mac's motion, do not fall back to a still mark, find the mechanism, and if the frame rate
is the limit, say what rate is achievable and why. This is that mechanism.

## What has to move

From `Sources/CadenceApp/StatusItemController.swift:221-290` and `MarkRenderer.swift`:

| Motion | Duration | What changes per frame |
|---|---:|---|
| Water rise after a tick | 300 ms, eased | the water level from where it was to the new level, plus a brightness lift to 1.35 falling to 1.15 by 70% of the rise |
| Seal | 600 ms, eased | the disc grows from scale 0.7 and opacity 0.4 while the water closes into it |
| State crossfade | 450 ms, eased | the old mark fading out under the new one |
| Attention | 3 breaths of 1.6 s, then holds | the notch, half or centre dot at 1.0 down to 0.28 and back |
| Hover | 120 ms, eased | the neutral ring from 55% to 90% ink |

The Mac draws each frame into an 18 pt image and hands it to the status item. On Windows a tray icon is an `HICON`, and
`Shell_NotifyIcon(NIM_MODIFY)` is the only way to change it.

## Why the icon alone is not enough

Replacing the icon is a shell round trip. Measured behaviour reported by others and to be measured here: a replacement
takes a few milliseconds, the shell may coalesce updates, and the taskbar repaints the icon cell. A 300 ms rise is 18
frames at 60 Hz; the shell will not take 18 replacements in 300 ms reliably, and the taskbar's own repaint makes each one
visible as a step. That is why a "replicate the motion" answer cannot be "call NIM_MODIFY faster".

## The mechanism

Two layers, one drawn by us.

**1. The icon is the state, not the animation.** The tray icon always shows the *settled* mark for the current state,
redrawn at the monitor's DPI on every state change and on `WM_DPICHANGED`. This is what the shell caches, what the
overflow area shows, and what remains correct if anything else fails.

**2. A layered overlay carries the motion.** On the first frame of a motion the app creates one popup window:
`WS_POPUP | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT`, 18 by 18 DIP, no activation, never
in the taskbar or Alt-Tab. It is positioned exactly over the tray icon's rect, and each frame is composed in a 32-bit
bitmap and pushed with `UpdateLayeredWindow`, which is designed for exactly this: per-frame alpha, no invalidation, no
message loop involvement.

- **Frame rate.** 60 Hz while a motion plays, driven by a `DispatcherQueueTimer` at 16 ms or, where available, a
  `DwmFlush`-paced loop for tear-free composition. Measured per frame; if the composition cannot hold 60 on a given
  machine the timer reports the achieved rate rather than dropping frames silently.
- **Where the icon is.** `Shell_NotifyIconGetRect` gives the icon's rectangle, including inside the overflow flyout.
  If the rect is inside the overflow window (the flyout has its own window class), the overlay follows it there.
- **When the overlay cannot be placed.** If `Shell_NotifyIconGetRect` fails (older builds, or the icon is mid-move), the
  motion falls back to icon replacement at the achievable rate, and the reason is logged once.
- **Taskbar changes.** `WM_SETTINGCHANGE`, `WM_DISPLAYCHANGE`, taskbar position, auto-hide, DPI and theme changes all
  re-read the rect; `TaskbarCreated` (Explorer restart) re-adds the icon and hides the overlay until the next motion.
- **Hover.** `WM_MOUSEMOVE` over the icon cannot be received by a tray icon directly, so hover is taken from the overlay:
  while idle, a 1 px transparent overlay window sits over the icon and receives `WM_MOUSEMOVE`, which lifts the ring from
  55% to 90% over 120 ms. When the pointer leaves, it drops back. This is the same trick that gives the panel its
  outside-click dismissal.
- **Cost at rest.** Nothing runs. No timer, no window updates; the overlay hides itself when a motion finishes and the
  icon is already the settled mark.

## What this reproduces exactly, and what it cannot

- The 24 states, their geometry, their colours in four palettes, and the hover lift: exact, because both layers draw from
  the same form model (`MarkForm`) and the same tokens.
- The rise, seal, crossfade and breath curves: exact, because the easing functions are ported (`easeProgress`,
  `springProgress`), so the value at frame n is the Mac's value at frame n.
- The rate: 60 Hz targeted and measured. The Mac uses a display link; Windows may deliver 59.94 or, on a busy machine,
  fewer. The app reports the rate it achieved in its own diagnostics rather than claiming 60.
- The one visible difference that cannot be removed: for a few milliseconds at the start of a motion, the shell's icon
  and the overlay are both on screen at the same place, and the overlay's alpha blends over the icon. The first frame is
  therefore the settled mark itself, so the blend is invisible by construction.

## What is built and when

This is Phase 4 work. What belongs in Phase 0 is the commitment that no tray state and no tray motion is dropped, and the
mechanism above, so Phase 4 is not a surprise. The measurements (achieved frame rate, first-frame latency, cost at rest)
go in the Phase 4 report, on named hardware, as the prompt requires.
