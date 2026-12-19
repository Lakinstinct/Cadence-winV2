# What will be hard, approximate or impossible on Windows

Every entry names the evidence. "Impossible" means there is no public Windows API or no licensed way to do it; it does
not mean the screen is skipped, it means the result differs and the difference is documented before it is built.

## A. Cannot be matched

**A1. Trackpad haptics.** macOS plays `NSHapticFeedbackManager` `.levelChange` when the day seals and `.alignment` when
a toggle snaps (`docs/SPEC.md` 5.7). Windows exposes no public haptic API to a desktop app. The seal will be visual and
audible only. `MOT-22`.

**A2. Liquid Glass.** The panel, the capture bar and the sheets use `.glassEffect(.regular, in: .rect(cornerRadius: 24))`
(`Panel/PanelStyle.swift:83`, `Capture/CaptureBarView.swift:103`, `Sheets/SheetParts.swift:82`). Windows has Mica (a
window backdrop) and Acrylic (a flyout material). Both blur and tint what is behind them; neither refracts or lenses it,
and neither is available on every surface. The glass will read as frosted, not as glass. The 24 pt corner, the padding,
the layout and the Reduce Transparency fallback (the opaque `panel` colour) all match exactly.

**A3. SF Pro and SF Pro Rounded.** The type is the personality of this app: 58/900 rounded numerals, 38/900 answers,
28/900 section titles (`Tokens/CadenceType.swift:84-94`). SF Pro and SF Pro Rounded are licensed by Apple for Apple
platforms only and cannot be shipped inside a Windows app. Whatever face is used, glyph shapes, widths and the optical
size behaviour differ, so text-heavy screens will never be pixel-identical. This is the largest single visual gap and it
needs his decision (see D1).

**A4. SF Symbols.** 27 glyphs are used (`ICON-MAPPING.csv`). SF Symbols are Apple-licensed and may not be used outside
Apple platforms. Hierarchical rendering (`.symbolRenderingMode(.hierarchical)`, `Tokens/CadenceSymbols.swift:47`) gives
each glyph two or three tones from one shape; stroke-based replacements are flat, so the tonal depth is lost unless each
glyph is drawn as filled shapes.

**A5. The menu-bar item's own chrome.** macOS draws the item, its highlight behind the mark while the panel is open
(`StatusItemController.swift:95-97`), and a fixed 18 pt length. Windows draws the tray icon itself: it decides the icon
box, the spacing, the hover rectangle and the overflow behaviour, and an app cannot draw behind its own icon. The mark's
artwork matches; the surrounding chrome cannot.

**A6. Caption buttons and window chrome.** The window is `[.titled, .closable, .miniaturizable, .resizable,
.fullSizeContentView]` with a hidden title and a unified toolbar (`CadenceApp/WindowController.swift:56-70`). Windows
draws its own caption buttons in its own place. A custom title bar can match the toolbar's look, not the system buttons.

## B. Matched approximately

**B1. Text metrics.** Tracking is applied as a share of the em and line heights are held exactly (`CadenceType.swift:100-115`).
DirectWrite measures differently from CoreText, so every line height and tracking value must be re-checked against the
reference images, and a few will need a small correction. Text areas will carry the largest per-pixel difference.

**B2. Spring animations.** SwiftUI spring response 0.35 with damping 0.8 (`CadenceMotion.swift:46-48`) maps to a
Composition spring with period 0.35 s and damping ratio 0.8. The shape of the settle is close, not identical.

**B3. A non-activating panel that takes typing.** `[.borderless, .nonactivatingPanel]` with `canBecomeKey` true
(`PanelController.swift:13-40`). `WS_EX_NOACTIVATE` plus keyboard focus gets the behaviour, but Windows will still mark
the window as the foreground window in some cases, so the promise "your editor never loses focus" needs to be tested
app by app, not assumed.

**B4. Sheets.** SwiftUI sheets keep one width and one top edge across a flow (`SheetParts.swift:8-87`). `ContentDialog`
is centred, modal, and animates in its own way. A custom window can match the position and size; the animation must be
replaced.

**B5. The tray mark's motion.** The mark animates at display-link rate: water rise 300 ms, seal 600 ms, crossfade 450 ms,
attention 3 breaths of 1.6 s (`StatusItemController.swift:221-290`). Windows updates a tray icon by replacing its handle.
Replacing it 60 times a second is not what the shell is built for; the honest expectation is a lower, stepped frame rate,
measured on real hardware and reported, not assumed.

**B6. High contrast.** macOS Increase Contrast thickens strokes and strengthens hairlines while keeping the palette
(`docs/SPEC.md` 6.7). Windows contrast themes replace the palette with system colours. Honouring Windows means the colour
worlds on the hero disappear in that mode. See D3.

**B7. Sound.** The six sounds ship as 44.1 kHz CAF files (`App/Resources/Sounds/*.caf`). Media Foundation does not read
CAF, so they must be re-rendered as WAV from the generator (`tools/make_sounds.swift`). The audio itself is unchanged.

## C. Hard engineering, achievable

**C1. The tray mark renderer.** Every state and every animation frame is drawn from a pure form model (`MarkForm`) into a
32bpp bitmap, then handed to the shell as an HICON at the monitor's DPI. 24 states, four palettes (light, dark and their
Increase Contrast forms), hover, rise, seal, crossfade and breath. This is the single most intricate piece of the Windows
port. `CMP-01`, `MOT-09` to `MOT-16`.

**C2. Tempo.** 49 hand-drawn poses in a 100 by 124 viewBox, each with legs, arms, eyes, mouth, badge and props, plus
water level, slosh, bubbles and an 8-beat gesture (`Tempo/TempoRenderer.swift`, `Tempo/TempoPose.swift:8-57`). Porting it
faithfully means porting the drawing order and the prop set, not approximating a character.

**C3. Nine charts, each with a table twin and a spoken sentence** (`Charts/*.swift`, `ChartSupport.swift:262-330`). Win2D
or Composition, drawn to the same geometry tokens.

**C4. Three custom layouts.** `ChipFlow`, `WrapRow`, `FlowLayout` and `ProportionalRow` use SwiftUI's `Layout` protocol
(`CaptureBarView.swift:328`, `TodayHero.swift:216`, `LogView.swift:735`, `SplitBar.swift:78`). WinUI has no wrapping panel
and no proportional container; each must be written as a custom `Panel`.

**C5. 854 strings of copy.** The words are part of the design (`docs/SPEC.md` 6.6 has its own copy rules: sentence case,
no em dashes, unknown is "-", never print 0 for something not recorded). The Windows build must carry the same strings,
not new ones.

## D. Decisions he has to make

**D1. The type face.** Three options, and only he can pick: (a) an open rounded face with close metrics, so the heavy
numerals keep their shape; (b) Segoe UI Variable for everything, which is the most native and the least Cadence; (c) two
faces, an open rounded one for numerals and answers only, Segoe for text. My recommendation is (c), because the numerals
carry the identity and the text stays native, but the choice changes every screenshot.

**D2. The icon set.** The proposal in `ICON-MAPPING.csv` is Lucide (ISC licence) for the 27 glyphs, since his standing
rule names Lucide as the standard set. The alternative is drawing 27 original filled glyphs to keep the hierarchical
two-tone look. Lucide is cheaper and consistent; original glyphs are closer to the Mac.

**D3. High contrast.** Whether Windows contrast themes override the colour worlds (system behaviour, maximum
accessibility) or the app keeps its palette and only thickens strokes and hairlines (the Mac's behaviour). These cannot
both be true.

**D4. Tray motion.** Whether the mark animates at a reduced, measured frame rate in the tray, or holds the end state and
animates only in the panel. A stepped animation that stutters is worse than a still mark.

## E. What the reference material supports

The macOS repository ships 736 PNG snapshots at @1x and @2x, named by state, theme and width, so visual parity can be
measured against real images rather than opinion:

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

Reference sizes are exact: Today is 680 by 1576, 900 by 1052 and 1200 by 1052 at @1x; the panel is 388 by 491 at @1x.
What the references do not cover: any scaling other than 100% and 200%, any animation frame, and any Windows-specific
state such as a high contrast theme or a taskbar on a second monitor. Those must be captured fresh on Windows and
reviewed by eye.

The recording harness in `tools/mac-capture/` extends this set on a macOS runner: the app is built from source, the suite
is drawn and compared again, and filmstrips are rendered for the mark's rise, seal, breath and crossfade and for Tempo's
gesture on all 49 poses. Whether that runner can also capture real windows, menus and hover is a fact to be measured, not
assumed: `probe-gui.sh` tries it and fails the job with its evidence if the display comes back blank.
