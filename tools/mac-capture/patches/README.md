# Patches applied to the macOS checkout

The macOS repository has no CI of its own, so the first automatic compile of it happens here. On Xcode 26.6 and Swift
6.3.3 the pinned commit `b720f224` does not compile, for two reasons that are both about the compiler rather than the
design. This folder holds the smallest correction that gets it building, applied to the checkout each workflow makes and
never to the upstream repository.

| Patch | What it changes | Why |
|---|---|---|
| `macos-build-fix.patch` | `Tempo/TempoRenderer.swift`: `return (CGFloat(rise), opacity)`. `Sheets/WrapUpSheet.swift`: `SignalTile`'s body split into `body` and a `private var tile` | A `(Double, Double)` tuple is declared `(CGFloat, Double)` and Swift 6.3 will not convert it implicitly; and one SwiftUI expression carrying a gesture, a hover, a focus, three key handlers, a context menu and six accessibility modifiers is too much for the type checker to finish |

Both changes are behaviour-identical: the same modifiers in the same order, and `CGFloat(Double)` is exact at these
magnitudes. The patch is applied with `git apply` and the run fails loudly if it no longer applies, so a change upstream
is noticed rather than silently worked around. If the macOS project is ever fixed at source, delete this patch and the
step that applies it.

Verified here: `git apply --check` succeeds against a clean checkout of `b720f224`, and the diff is 2 files, 33 insertions
and 26 deletions.
