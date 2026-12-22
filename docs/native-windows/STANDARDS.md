# What this build is measured against

The Mac app is the reference for *behaviour*. It is not the reference for *craft*: a Windows application is judged by
Windows users and by the platform's own norms, and those are written down here so a gap is a line in a table rather than an
opinion. Every number below was counted in this tree, not remembered.

## The stack, and why it is this one

| Layer | Chosen | Pinned | Why this and not the alternatives |
|---|---|---|---|
| Shell | C# on .NET 10, WinUI 3 from the Windows App SDK | `net10.0-windows10.0.19041.0`, `Microsoft.WindowsAppSDK 2.7.2`, `Microsoft.Windows.SDK.BuildTools 10.0.28000.3231` | A tray icon, a global hotkey, a frameless panel anchored to the notification area and a window that must not steal focus are four things a web runtime cannot do properly. WinUI 3 is the supported native desktop stack; WPF cannot draw the design's type and motion without a rewrite; Electron and Tauri would add a browser to an app whose whole job is to be invisible until called. |
| Engine | Swift, in `core/` | pinned in `core/Package.swift` | The Mac's engine is Swift and the Mac is the behavioural reference. Re-porting it to C# would double the surface that can drift; sharing the engine means one set of rules and two shells. |
| Bridge | C ABI over the Swift package, marshalled in C# | `Cadence.CoreBridge` | A stable C boundary is the only one Swift and .NET both call without a runtime in the middle. |
| Store | The engine's own journal | - | There is no second database. The app reads and writes through the bridge, so there is one writer and one truth. |
| UI toolkit | Hand-built controls over the design tokens in `Cadence.DesignSystem` | - | The design is the product. A control library's defaults would have to be overridden on every property anyway, and every colour, face, radius and space is a token by construction here rather than by discipline. |

## The norms, area by area

| Area | What the platform's standard is | What this build has (counted) | Gap |
|---|---|---|---|
| Accessibility names | Every interactive control exposes an accessible name; WinUI's `AutomationProperties.Name` or the control's own content | 19 explicit `AutomationProperties.SetName` calls across 63 files in `Cadence.UI`; every `CadenceButton` now names itself from its label | Controls that are not `CadenceButton` and draw text into a `TextBlock` have no name of their own. Tracked as `CORE-UI-` rows in the A11Y block |
| Keyboard access | Every action reachable from the keyboard, in a focus order that follows the visual order, with accelerators on menus | 0 `AccessKey`, 0 `TabIndex`, 1 `KeyboardAccelerator`, 1 live region | The tray menu carries shortcut text but the panel's own buttons have no access keys, and nothing sets a focus order. This is the largest measured gap in the tree |
| Focus | Focus is visible, moves in reading order, and is restored when a sheet or panel closes | `UseSystemFocusVisuals` on `CadenceButton`; the panel closes on click-away | No focus order declared; nothing returns focus to the control that opened a sheet |
| Light and dark | Both themes are real, from one token set, and both are checked | `CadenceColor` carries a light and a dark value for every token; `CadenceTheme` resolves them | The capture harness cannot force a theme, so no dark sheet exists. Until a dark sheet is looked at, dark is built and unproven |
| High contrast | The system's high-contrast theme is respected; colours come from `SystemColor` where the design allows | 3 files reference high contrast; the tray mark has a heavier bar for it | Partial. The token layer does not map to `SystemColor` resources |
| DPI | Per-monitor DPI v2, no blurry text, no clipped layout at 100 to 200 percent | `app.manifest` declares per-monitor v2; the tray icon is drawn at 32 px and scaled by the shell | Layout is designed at three widths (1000, 760, 420) and not verified at a DPI change on a real monitor |
| States | Every surface has a loading state, an empty state and an error state, and none of them is a blank rectangle | Today: first run, store problem with a failure card, day off, unplanned, populated. Log, Inbox, Insights, Recap, Proof: each has its own empty sentence | The loading state is the weak one: the bridge is fast enough that most surfaces never draw one |
| Errors | An error names the cause in words a person can act on, never a code alone | The core's own messages reach the surface through `CadenceError`; `FailureCopy` maps a kind to a title, a body and two actions | Nothing writes a diagnostic log line with the cause beside it on the app side; the store's own log is the core's |
| Responsive | Layout holds from a phone-width window to a 32-inch monitor | Three designed widths, 1000 / 760 / 420, from `TodayWidth` | The rest of the screens are laid out for the window's width but only Today classifies it explicitly |
| Packaging | A signed installer, an upgrade path, and an uninstall that leaves nothing behind | The installer job builds an unsigned per-user installer and proves it installs and launches | Unsigned, so SmartScreen warns on first run; no upgrade or uninstall proof yet. This is the packaging explanation owed |
| Crash reporting | A crash leaves a readable cause on disk and the app says so on the next start | `shell-crashes/` is collected by the runner; `Cadence.Diagnostics` exists | Nothing shows a crash to the person who had it |

## What was closed in this pass

- Every `CadenceButton` names itself for a screen reader, from its own label. One place, every button.
- The gate compiles every project in the tree by glob, not a hand-kept list. `Cadence.Collectors` had never been compiled locally before this.

## The defect class to check for: built and never wired

Three times in one night a control or a model was built, ported, and never used by a screen: `IssueBanner` (the Mac's "not saved"
banner, with no caller), `CadenceToggle` (the designed switch, while two panes built bare Windows toggles), and the hint line under
the capture bar. Each passed every test there was, because a test that instantiates a control cannot see that nothing instantiates
it.

So the check is part of every pane pass now, in one line: for each component this pane's screens are supposed to draw, name the
line that constructs it. A component with no construction site is a defect, not a feature, and it is found by grep rather than by
reading the sheet, because the sheet will not show it.

    rg -n "new IssueBanner|CadenceToggle.Create|CaptureBar.Hint" --glob '*.cs'

## The defect class to check for: a verdict that cannot fail

On 23 December a run published 169 sheets, wrote 370 lines beginning `FAILED` into its verdict, and exited 0. The run was read
as green. Three separate things made that possible, and all three are now guarded:

- The harness counted a sheet's failures in a list but returned only the pixel check's result, so a sheet could record a failure
  and still be counted as drawn. Any failure recorded while a sheet is drawn now fails the run.
- The workflow trusted the exit code alone. It now also reads `verdict.txt` and fails the step if it contains `FAILED`, so the
  artifact and the exit code have to agree.
- The tree check reported a button's `Content?.ToString()`, so it reported the *type name* of every button whose content was a
  visual - 331 findings on one run - and every one of them was noise in a file nobody could fail on. It now fails only where the
  platform genuinely cannot name the control: a button whose content is not a string. A button whose content is a word is named
  by the platform and needs nothing.

The rule that came out of it: a check that cannot fail the thing it describes is worse than no check, because it makes a red
thing look green. A finding that is advisory is a different word in a different file (`notes.txt`), never a `FAILED` line that
passes.

A check must also be able to be shown failing. `workflow_dispatch` takes `plant_failure`, which draws one sheet whose declared
colour is not the colour it draws: the run has to go red, and a run without the plant has to go green.

## How a picture gets looked at

A capture only counts as evidence when somebody has opened it and said what it shows. That used to need a credential, because
the sheets were published as a workflow artifact and an artifact download requires one. So a row waiting on a picture waited for
a person, and the pile of built-but-unlooked-at work grew.

The sheets are published to a `captures` branch now, replaced wholesale on every run so the repository does not grow by a hundred
PNGs a push. The branch is as public as the repository, so a sheet can be opened by path:

    https://raw.githubusercontent.com/Lakinstinct/Cadence-winV2/captures/<sheet-name>.png

and `HEAD-SHA.txt` on the same branch says which commit the set was drawn from. That is the route every picture check takes from
here: name the sheet, open it, say what it shows, move the row or fix the defect.

## What is open, in the order it should be closed

1. Keyboard access: access keys on the panel's and Today's actions, a declared focus order, and focus returned to the opener when a sheet closes.
2. A dark sheet from the harness, so dark is proven rather than built.
3. High contrast through `SystemColor` in the token layer.
4. The app-side diagnostic line: one file, one line per failure, with the cause in words beside it.
5. Packaging: the signing explanation, an upgrade over an installed build, and an uninstall that leaves nothing.
