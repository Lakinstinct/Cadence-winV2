# Every difference, and the mechanism that closes it

His instruction governs this file: "make it replicate macos style in 100% parity do not invent", and "match everything,
find an alternative to match, there is nothing to say cannot, everything is possible". So nothing here ends at
"impossible". Each entry says what the Mac does, why Windows differs, the mechanism that gets there, how close it gets,
and how it will be measured.

## The nine that were called impossible, and their alternatives

### 1. Trackpad haptics on a seal

**Mac:** `NSHapticFeedbackManager` plays `.levelChange` when the day seals and `.alignment` when a toggle snaps
(`docs/SPEC.md` 5.7).
**Why Windows differs:** no app-facing API drives a precision touchpad's actuators; Windows 11 haptics are the system's
own gestures.
**Alternative:** the feedback is carried by the other three channels the Mac already uses for that moment, all of them
reproducible: the `ring.closed` sound, the sealing sweep on screen, and the mark closing into a disc. Where a game
controller is connected, `Windows.Gaming.Input` rumble is offered as an opt-in in Settings.
**How close:** the seal is felt as a moment, not as a trackpad tick. That is a difference in the channel, not in the
information.
**Measured by:** the seal's three channels in the Phase 11 acceptance run, and the sound's timing against the Mac's.

### 2. Liquid Glass

**Mac:** `.glassEffect(.regular, in: .rect(cornerRadius: 24))` on the panel, the capture bar and the sheets
(`Panel/PanelStyle.swift:83`, `CaptureBarView.swift:103`, `SheetParts.swift:82`).
**Why Windows differs:** Mica and Acrylic blur and tint; neither refracts the content behind them.
**Alternative:** a three-layer composition that reproduces what the Mac's glass actually looks like on screen: an
`AcrylicBrush` clipped to the 24 pt corner with the `panel` token's tint, a specular layer (a soft diagonal white gradient
at the top-left edge, 8% to 0%), and a 1 px inner highlight in `#FFFFFF` at 30% on the top edge only. Reduce Transparency
switches it to the opaque `panel` colour, exactly as the Mac does.
**How close:** corner, padding, tint, edge highlight and the Reduce Transparency fallback are exact. The lensing of
content behind the glass is not reproduced, and is invisible in a still comparison because the references are drawn on a
plain ground.
**Measured by:** pixel comparison of the panel, capture bar and sheets against the 48 + 24 + 32 reference images.

### 3. SF Pro and SF Pro Rounded

**Alternative:** `FONT-STRATEGY.md`, in full. A bundled open rounded face by default, the Mac's faces used automatically
when installed, a setting, a per-face tracking correction table, and a Settings row that says which is in use.
**How close:** exact when the Mac's fonts are installed; closely matched, same voice, same metrics after correction, when
they are not.
**Measured by:** the face used is recorded for every screenshot, and the width deltas are published per token.

### 4. SF Symbols

**Mac:** 27 symbols, hierarchical rendering (two or three tones from one shape).
**Why Windows differs:** SF Symbols are Apple-licensed and may not be used outside Apple platforms.
**Alternative:** every glyph is drawn as our own vector, in two paths: the main shape at full opacity and the secondary
detail at the hierarchical stop the Mac uses, so the two-tone look survives. The repo's own artwork is reused where it
exists: the app icon is a real SVG in the repository (`App/Cadence.icon/Assets/tempo-icon-square.svg`, Apache 2.0, with
`NOTICE` attribution), the mark's geometry is in `CadenceMarkTokens`, and Tempo's props are drawn from path data in
`Tempo/TempoProps.swift` which ports directly.
**How close:** the same silhouette and the same two tones; the curve control points are ours.
**Measured by:** each glyph compared against its Mac rendering at 13, 15 and 18 pt, in both themes.

### 5. The menu-bar item's own chrome

**Mac:** the status item, its fixed 18 pt length, and the native highlight behind the mark while the panel is open
(`StatusItemController.swift:95-97`).
**Why Windows differs:** the shell draws the icon cell, its padding and its hover rectangle.
**Alternative:** the mark is drawn inside a transparent icon cell sized to the shell's box, so the visible artwork lands
where the Mac's does, and the hover lift and the open highlight are drawn by the overlay window in `TRAY-MOTION.md`
instead of by the shell. The mark therefore looks and behaves the same; what changes is who paints the rectangle.
**How close:** identical artwork and identical hover behaviour; the surrounding cell is the shell's.
**Measured by:** the 96 mark reference images, at 100% and 200%, in light and dark.

### 6. Caption buttons

**Mac:** hidden title, full-size content view, traffic lights on the left (`CadenceApp/WindowController.swift:56-70`).
**Why Windows differs:** the system draws its own buttons on the right.
**Alternative:** a custom title bar (`ExtendsContentIntoTitleBar`) with our own three buttons in the Mac's position and
order, drawn to the Mac's shapes, keeping every system behaviour: drag, double-click to maximise, snap layouts on hover,
the system menu on right-click.
**How close:** the same look and the same place, with the same behaviour underneath.
**Measured by:** the window references at 680, 900 and 1200 wide, and a manual pass on snap layouts.

### 7. Text metrics

**Why Windows differs:** DirectWrite measures differently from CoreText.
**Alternative:** every token keeps its line height exactly and its tracking is corrected per face, in thousandths of an
em, from measurements against the references.
**How close:** line boxes match; glyph shapes differ by face, which is entry 3.
**Measured by:** the width and height of the four heaviest roles and a body paragraph, per face.

### 8. High contrast

**Mac:** Increase Contrast keeps the palette, thickens icon strokes by 1.5 and strengthens hairlines
(`docs/SPEC.md` 6.7).
**Why Windows differs:** a contrast theme replaces the system colours and, by default, a WinUI app follows.
**Alternative:** the app never uses system colour brushes for its own surfaces, so a contrast theme cannot take the
palette away. On `UISettings.HighContrastChanged` it applies the Mac's rule instead: strokes thicken, hairlines strengthen,
band fills gain a 1 px edge. That is his decision, taken deliberately over the system default.
**How close:** exactly the Mac's behaviour, at the cost of not following Windows' own contrast theme in the client area.
**Measured by:** a run under each of the four Windows contrast themes, screenshotted, and the token table checked for
untouched colours.

### 9. Tray frame rate

**Alternative:** `TRAY-MOTION.md`: the icon is the settled state, and a layered overlay window carries the motion at 60 Hz
with `UpdateLayeredWindow`, following the icon's rect including inside the overflow flyout, with icon replacement as the
fallback when the rect cannot be read.
**How close:** the same curves at the same frame values; the achieved rate is measured and reported rather than assumed.
**Measured by:** frames per second, first-frame latency and idle cost, on named hardware, in the Phase 4 report.

## The rest, briefly

| Difference | Mechanism |
|---|---|
| Sound files are 44.1 kHz CAF, which Media Foundation will not read | Re-render WAV from the repo's own generator, `tools/make_sounds.swift`, so the audio is the same audio |
| A panel that takes typing without taking focus (`[.borderless, .nonactivatingPanel]`) | `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`, shown without activation, focus set explicitly; verified with a real editor in front |
| Sheets at one width and one top edge (`SheetParts.swift:8-87`) | A custom top-anchored window at 540, not a `ContentDialog`, so stepping through a flow never moves it |
| The scrollbar gutter is reserved in every section (`WindowRoot.swift:147-150`) | The gutter is measured and reserved whether or not a section scrolls |
| Reduce Motion, Reduce Transparency | `UISettings.AnimationsEnabled` and `AdvancedEffectsEnabled`, wired to the same end states the Mac uses |
| A non-activating capture bar centred on the working screen | The bar is placed on the monitor with the caret or the pointer, whichever is current, as the Mac uses the active screen |

## What is left, stated as fact rather than as a limit

Three differences survive all of this, and they are recorded so nobody discovers them later:

1. **Glyph shapes.** If SF Pro is not installed, the letterforms are a different face. Everything else about the type -
   size, weight, line height, tracking, colour - matches.
2. **Haptic feedback.** The seal is heard and seen, not felt in a trackpad.
3. **Glass refraction.** The tint, corner, edge and fallback match; the bending of light does not happen.

Each is visible in a side-by-side comparison, none changes what the app says or does, and each is named in the Settings
pane or the parity report where a person would notice it.

## The hard engineering, unchanged

The tray mark's 24 states and its motion; Tempo's 49 poses and 35 props; nine charts with printed numbers, spoken
sentences and table twins; three custom layouts with no WinUI equivalent (`ChipFlow`, `WrapRow`, `FlowLayout`,
`ProportionalRow`); 854 strings of copy with their own rules; nine settings row templates across eight panes.

## The reference material

736 PNG snapshots at @1x and @2x, named by state, theme and width:

| Suite | Files | Distinct names | Names encode |
|---|---:|---:|---|
| today | 230 | 92 | day state, width (full, 900, 680, compact), theme |
| tempo | 196 | 49 | pose, theme, scale |
| marks | 96 | 24 | mark state, theme, scale |
| panel | 48 | 12 | panel state, theme, scale |
| sheets | 32 | 8 | morning plan, wrap-up, sealing, and their steps |
| settings | 32 | 8 | pane, theme, scale |
| first-run | 24 | 6 | step, theme, scale |
| recap | 24 | 6 | hub and story frames, theme, scale |
| log-inbox | 12 | 3 | log, detail, inbox, theme, scale |
| insights | 8 | 2 | range, theme, scale |
| proof | 8 | 2 | outcome, theme, scale |

What they do not cover: scaling other than 100% and 200%, animation frames, Windows contrast themes, a second monitor's
taskbar. Those are captured on Windows and reviewed by eye, and `tools/mac-capture/` extends the Mac side with
frame-by-frame filmstrips on a macOS runner.
