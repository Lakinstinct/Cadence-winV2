# Design tokens, exactly as the macOS app defines them

Source: `Sources/CadenceUI/Tokens/` (colour, type, space, motion, symbols, mark) and the per-screen style files
(`Panel/PanelStyle.swift`, `Settings/SettingsStyle.swift`, `Proof/ProofView.swift`, `Insights/InsightsView.swift`,
`Charts/ChartSupport.swift`, `Capture/CaptureBarView.swift`, `Window/Today/TodayGeometry.swift`, `Recap/RecapTokens.swift`,
`Tempo/CadenceTempoTokens.swift`). `docs/SPEC.md` section 6 is the written form of the same values.

## 1. Neutrals and roles

`CadenceColor` (`Tokens/CadenceColor.swift:47-70`). `line` is the only token with an Increase Contrast value
(`CadenceColor.swift:57-58`).

| Token | Light | Dark | Increase Contrast light | Increase Contrast dark | Role |
|---|---|---|---|---|---|
| canvas | `#F2F1F7` | `#100E17` | - | - | Window |
| card | `#FFFFFF` | `#1C1926` | - | - | Cards |
| track | `#EEEDF3` | `#2B2738` | - | - | Tracks, empty states, quiet controls |
| ink | `#121116` | `#F7F5FB` | - | - | Text |
| ink-2 | `#5B5965` | `#B6B3C3` | - | - | Secondary text |
| ink-3 | `#666470` | `#9794A5` | - | - | Labels |
| line | `#0000000F` | `#FFFFFF12` | `#00000038` | `#FFFFFF40` | Rules |
| brand | `#C4421B` | `#FF7A4D` | - | - | Charts about you |
| on-brand | `#FFFFFF` | `#2A0E04` | - | - | Text on brand |
| focus | `#2E6BFF` | `#8CB2FF` | - | - | Focus ring |
| good | `#0A6F47` | `#3EDD9F` | - | - | Success text |
| warn | `#A93206` | `#FF8C5A` | - | - | A stop in a failure card |
| panel | `#F4F4F6DE` | `#232327E0` | - | - | Glass under Reduce Transparency; opaque fallback is the same colour at alpha 1 |

## 2. Colour worlds

`ColorWorld` (`Tokens/CadenceColor.swift:104-160`). A light world is mixed 16% toward black in dark mode
(`darkMix = 0.16`, `CadenceColor.swift:114`); the four night worlds are unchanged. The dark values below are that rule
applied channel by channel, computed, not quoted.

| World | bg light | bg dark | a light | a dark | b light | b dark | ink | Used for |
|---|---|---|---|---|---|---|---|---|
| lilac | `#D9CCFF` | `#B6ABD6` | `#C3B0FB` | `#A494D3` | `#AE97F2` | `#927FCB` | `#1A1033` | First run, first sync, still learning |
| butter | `#FFD95A` | `#D6B64C` | `#F7BD1F` | `#CF9F1A` | `#EBA80B` | `#C58D09` | `#1E1600` | Morning, planned |
| coral | `#FF9A6B` | `#D6815A` | `#FF8250` | `#D66D43` | `#F56C38` | `#CE5B2F` | `#25100A` | In rhythm, more than usual |
| sage | `#BFE3CF` | `#A0BFAE` | `#A0D2B7` | `#86B09A` | `#86C2A1` | `#71A387` | `#0B2418` | Fewer than usual, weekend |
| mint | `#7FDDB1` | `#6BBA95` | `#5FCD99` | `#50AC81` | `#45BC84` | `#3A9E6F` | `#04241A` | Plan settled |
| rose | `#FFB3A8` | `#D6968D` | `#FF978A` | `#D67F74` | `#F5806F` | `#CE6C5D` | `#2A0D08` | Wrap-up due |
| forest | `#0F3F3A` | `#0F3F3A` | `#1C6459` | `#1C6459` | `#26796C` | `#26796C` | `#FFFFFF` | Sealed |
| plum | `#4B2A66` | `#4B2A66` | `#62397F` | `#62397F` | `#75478F` | `#75478F` | `#FFFFFF` | Yesterday open, closed unsealed |
| teal | `#0F5F6B` | `#0F5F6B` | `#177585` | `#177585` | `#1F8797` | `#1F8797` | `#FFFFFF` | On call |
| sky | `#A9D3F5` | `#8EB1CE` | `#90C3EE` | `#79A4C8` | `#7AB4E6` | `#6697C1` | `#06202F` | Leave, sick, holiday |
| stone | `#D6D7DE` | `#B4B5BA` | `#C3C5CE` | `#A4A5AD` | `#B1B3BE` | `#9596A0` | `#16171C` | Paused, a source behind, nothing logged |
| ink | `#26262E` | `#26262E` | `#35353F` | `#35353F` | `#43434E` | `#43434E` | `#FFFFFF` | Store problem |

Deep worlds, for recap frames (`Recap/RecapTokens.swift:25-33`): butter `#FFC53D` ink `#1B1500`; blue `#0F2A78` ink
`#FFFFFF`; mint `#06402E` ink `#FFFFFF`; rose `#A8124A` ink `#FFFFFF`; lilac `#2A1670` ink `#FFFFFF`.

## 3. Work colours

`CadenceColor.swift:64-69`. These never decorate: every use carries a word or a number (`docs/SPEC.md` 6.2).

| Family | Light | Dark | Kinds |
|---|---|---|---|
| Delivery | `#22C98A` | `#2CC98E` | pr.opened, pr.merged, shipped, work.done |
| Review | `#5B93FF` | `#6E9EF7` | review.given, doc.reviewed |
| Initiative | `#FF8438` | `#F58A47` | initiative.started, initiative.progress, a PR with a self-initiated ticket |
| Ownership | `#FFBE16` | `#EDB62B` | incident.handled, oncall.shift |
| Leadership | `#FF5FA2` | `#F26CA5` | discussion.raised, decision.challenged, meeting.led, mentoring, doc.written |
| AI | `#8A66FF` | `#9377F2` | genai.session, genai.usage |
| Presence and notes | ink | ink | presence.span, meeting.attended, note |

Text drawn on a full work-colour fill is `ink.light` in both themes (`ChartSupport.swift:49-53`).

## 4. The menu-bar palette

`BarHue` (`Tokens/CadenceColor.swift:186-234`). Each hue is OKLCH at one lightness per bar, with chroma stepped down by
0.005 until the colour fits sRGB. Lightness: light 0.56, dark 0.80, light Increase Contrast 0.49, dark Increase Contrast
0.87. The sRGB values and contrast ratios below are that algorithm applied, computed here because Windows has no OKLCH.
Contrast is measured against the bar each palette belongs to: `#E4E4EA` light, `#27272D` dark.

| Hue | Hue° | Chroma | Light | Dark | Light IC | Dark IC | Contrast light | Contrast dark | Contrast light IC | Contrast dark IC |
|---|---:|---:|---|---|---|---|---:|---:|---:|---:|
| coral | 40 | 0.13 | `#B25634` | `#FDA485` | `#9B411E` | `#FEC5B2` | 3.88 | 7.65 | 5.23 | 9.79 |
| sage | 150 | 0.045 | `#627C67` | `#AAC6AF` | `#4E6853` | `#C0DDC5` | 3.61 | 8.06 | 4.84 | 10.17 |
| blue | 255 | 0.11 | `#4576B4` | `#92C1FD` | `#31619D` | `#BAD7FC` | 3.68 | 7.97 | 4.98 | 10.05 |
| green | 170 | 0.10 | `#22876B` | `#76D3B4` | `#087158` | `#8DEACA` | 3.49 | 8.31 | 4.72 | 10.43 |
| amber | 75 | 0.13 | `#9B690B` | `#EEB154` | `#815709` | `#FFCA80` | 3.75 | 7.81 | 5.02 | 9.91 |
| teal | 210 | 0.09 | `#1C8292` | `#72CEDE` | `#126C79` | `#8AE5F5` | 3.56 | 8.20 | 4.81 | 10.33 |
| lilac | 300 | 0.11 | `#7F64AB` | `#C8AEFA` | `#6A5095` | `#DBCAFC` | 3.84 | 7.70 | 5.19 | 9.80 |
| rose | 5 | 0.10 | `#A55A6C` | `#F5A3B5` | `#8E4659` | `#FDC2CE` | 3.88 | 7.63 | 5.23 | 9.75 |
| red | 27 | 0.17 | `#C44039` | `#FDA297` | `#AC2724` | `#FCC5BD` | 4.01 | 7.63 | 5.40 | 9.80 |

Two facts the Windows implementation must carry: `amber` is the only hue whose chroma is reduced by the gamut fit
(0.13 asked, 0.115 delivered on the light bar), and `green` lands at 3.49, one hundredth under the 3.5 floor the spec
claims for light bars (`docs/SPEC.md` 4.1, "Contrast against the bar is 3.5 to 4.0 on light"). Reproduce the algorithm,
not the rounded claim.

## 5. Type

Base tokens (`Tokens/CadenceType.swift:84-96`). Line heights are held exactly; tracking is in em and applied as
`tracking × size`. Figures are tabular in every face.

| Token | Face | Size | Line height | Weight | Tracking | Sample |
|---|---|---:|---:|---:|---:|---|
| numeral, large | SF Pro Rounded | 58 | 60 | 900 | -0.03 | 84% |
| numeral | SF Pro Rounded | 44 | 48 | 800 | -0.025 | 3 of 5 |
| numeral unit | SF Pro Rounded | 22 | 28 | 800 | -0.01 | PRs |
| answer | SF Pro Rounded | 38 | 44 | 900 | -0.03 | Right in your rhythm. |
| section | SF Pro Rounded | 28 | 32 | 900 | -0.025 | Steady month |
| claim | SF Pro Rounded | 22 | 28 | 800 | -0.018 | PRs merged, and more than a quarter were your own idea. |
| sentence | SF Pro | 15 | 20 | 500 | 0 | You have merged |
| body | SF Pro | 14 | 20 | 400 | 0 | Ship retry budget for capture path |
| comparison | SF Pro | 12 | 16 | 400 | 0 | Usually 1 or 2 a day |
| label, floor | SF Pro | 11 | 16 | 600 | 0.05 | Delivery |
| figure | Geist Mono | 12 | 16 | 500 | 0 | ACME-482913 · 10:02 |

Geist Mono is bundled (`GeistMono-Medium.ttf`, SIL OFL 1.1) and used only for tickets, times and hashes. The only sizes
the app may use are 11, 12, 13, 14, 15, 18, 22, 28, 34, 38, 44, 58 and 68 (`docs/SPEC.md` 6.3).

Screen roles, all on that scale: 40 of them, which with the eleven base tokens make the 51 roles the interface uses.

| Role | Face | Size | Line | Weight | Tracking | Source |
|---|---|---:|---:|---:|---:|---|
| panel headline | SF Pro | 15 | 20 | 600 | 0 | `Panel/PanelStyle.swift:8` |
| panel row | SF Pro | 13 | 20 | 400 | 0 | `Panel/PanelStyle.swift:16` |
| panel small | SF Pro | 12 | 16 | 600 | 0 | `Panel/PanelStyle.swift:20` |
| panel small strong | SF Pro | 12 | 16 | 700 | 0 | `Panel/PanelStyle.swift:22` |
| panel action | SF Pro | 14 | 20 | 700 | 0 | `Panel/PanelStyle.swift:24` |
| settings nav | SF Pro | 13 | 20 | 600 | 0 | `Settings/SettingsStyle.swift:8` |
| settings row | SF Pro | 14 | 20 | 500 | 0 | `Settings/SettingsStyle.swift:10` |
| settings value | SF Pro | 14 | 20 | 600 | 0 | `Settings/SettingsStyle.swift:12` |
| settings source | SF Pro | 14 | 20 | 600 | 0 | `Settings/SettingsStyle.swift:14` |
| settings state | SF Pro | 12 | 16 | 600 | 0 | `Settings/SettingsStyle.swift:17` |
| settings choice | SF Pro | 13 | 20 | 600 | 0 | `Settings/SettingsStyle.swift:19` |
| settings chip | SF Pro | 12 | 16 | 600 | 0 | `Settings/SettingsStyle.swift:22` |
| settings code | Geist Mono | 13 | 20 | 500 | 0 | `Settings/SettingsStyle.swift:26` |
| settings product | SF Pro | 18 | 24 | 700 | 0 | `Settings/SettingsStyle.swift:28` |
| settings button | SF Pro | 14 | 20 | 700 | 0 | `Settings/SettingsStyle.swift:30` |
| first run headline | SF Pro Rounded | 34 | 40 | 900 | -0.03 | `Settings/SettingsStyle.swift:34` |
| proof control | SF Pro | 13 | 20 | 600 | 0 | `Proof/ProofView.swift:44` |
| proof primary | SF Pro | 14 | 20 | 700 | 0 | `Proof/ProofView.swift:46` |
| proof on world | SF Pro | 13 | 20 | 700 | 0 | `Proof/ProofView.swift:48` |
| proof legend | SF Pro | 13 | 20 | 500 | 0 | `Proof/ProofView.swift:50` |
| proof origin | SF Pro | 11 | 16 | 600 | 0 | `Proof/ProofView.swift:52` |
| insights unit | SF Pro Rounded | 28 | 32 | 800 | -0.01 | `Insights/InsightsView.swift:9` |
| insights segment | SF Pro | 13 | 20 | 600 | 0 | `Insights/InsightsView.swift:11` |
| insights twin | SF Pro | 12 | 16 | 600 | 0 | `Insights/InsightsView.swift:13` |
| chart value | SF Pro Rounded | 13 | 20 | 800 | 0 | `Charts/ChartSupport.swift:57` |
| chart inside | SF Pro Rounded | 18 | 24 | 800 | 0 | `Charts/ChartSupport.swift:59` |
| chart layer | SF Pro Rounded | 14 | 20 | 800 | 0 | `Charts/ChartSupport.swift:61` |
| chart word | SF Pro | 12 | 16 | 600 | 0 | `Charts/ChartSupport.swift:63` |
| chart day | SF Pro Rounded | 11 | 16 | 700 | 0 | `Charts/ChartSupport.swift:65` |
| chart axis | SF Pro | 11 | 16 | 600 | 0 | `Charts/ChartSupport.swift:67` |
| chart tile | SF Pro Rounded | 28 | 32 | 900 | -0.025 | `Charts/ChartSupport.swift:71` |
| table cell | SF Pro | 13 | 20 | 400 | 0 | `Charts/ChartSupport.swift:75` |
| band label | SF Pro | 12 | 16 | 600 | 0 | `Charts/ChartSupport.swift:77` |
| band today | SF Pro Rounded | 13 | 16 | 800 | 0 | `Charts/ChartSupport.swift:79` |
| capture field | SF Pro | 18 | 24 | 500 | 0 | `Capture/CaptureBarView.swift:27` |
| capture chip | SF Pro | 12 | 16 | 600 | 0 | `Capture/CaptureBarView.swift:28` |
| capture chip key | SF Pro | 11 | 16 | 500 | 0 | `Capture/CaptureBarView.swift:29` |
| capture status | SF Pro | 13 | 20 | 600 | 0 | `Capture/CaptureBarView.swift:30` |
| capture status body | SF Pro | 13 | 20 | 500 | 0 | `Capture/CaptureBarView.swift:31` |
| capture key | SF Pro | 11 | 16 | 600 | 0 | `Capture/CaptureBarView.swift:33` |

The remaining roles reuse base tokens through the style files: panel line = comparison, panel head = label, panel field =
body, panel key = label, proof kick = label, proof title = section, proof say = sentence, proof number = numeral, proof
unit = numeral unit, proof time/ticket = figure, settings detail = comparison, settings mono = figure, settings sheet
title = claim, chart hint = comparison, chart table head = label, first run step bars = label.

## 6. Space, radius, size, stroke, icons

`Tokens/CadenceSpace.swift`.

Spacing scale: 2, 4, 6, 8, 12, 16, 20, 24, 32, 40, 48. Panel padding 16, sheet padding 24, window content 16.

Radii: card 24, tile 16, control 12, small 8, pills and buttons full. Inner radius = outer radius minus padding
(`CadenceRadius.concentric`).

| Size | Value |
|---|---:|
| control primary | 40 |
| control secondary | 32 |
| control toolbar | 28 |
| chip | 24 |
| ticket | 20 |
| task row | 40 |
| settings row | 44 |
| found row | 36 |
| card slots (label, sentence, number, comparison) | 16, 20, 48, 16 |
| panel width | 340 |
| sheet width | 540 |
| panel Tempo | 44 |
| compact width | 480 |

Stroke: hairline 1. Icons: 13 small, 15 large, regular weight, medium in the panel; Increase Contrast multiplies a glyph
stroke by 1.5 and takes a symbol one weight step heavier (`CadenceSpace.swift:64-90`).

Shadows: floating chrome only, opacity 0.3, radius 28, y 18 (`CadenceColor.swift:236-241`). Content never has a shadow;
a content card is `card` on `canvas` with no border (`CadenceSpace.swift:94-99`).

## 7. Motion

`Tokens/CadenceMotion.swift`. `ease` is cubic-bezier(0.22, 0.61, 0.36, 1); `spring` is response 0.35, damping 0.8.

| Token | Duration (s) | Curve | Used for |
|---|---:|---|---|
| press | 0.12 | ease | Press and hover |
| open | 0.18 | ease | Panel and sheet open |
| world | 0.45 | ease | Colour world change, menu-bar crossfade |
| tick | 0.22 | spring | Task tick |
| entry | 0.42 | spring | New entry appears |
| sweep | 1.40 | ease | Sealing sweep |
| recap tile | 0.36 | spring | Recap tiles, staggered |
| mark rise | 0.30 | ease | Menu-bar water after a tick |
| mark seal | 0.60 | ease | Menu-bar water closing into a disc |
| breath | 1.60 | ease | Menu-bar attention, then held |
| bubbles | 1.60 | ease | Tempo bubbles, on lively days only |

Attention breathes 3 times at onset and then holds; Tempo plays one gesture for 8 beats when a surface opens or the state
changes, then holds (`CadenceMotion.swift:44-48`). Reduce Motion removes every animation and keeps the end state
(`CadenceMotion.swift:88-90`). The frame-by-frame helpers are exact: `easeProgress` solves the bezier's x by bisection
(24 steps) then reads y; `springProgress` is
`1 - e^(-ζωt)(cos(ω_d t) + ζω/ω_d sin(ω_d t))` with ω = 2π/0.35, ω_d = ω√(1-0.8²)` (`CadenceMotion.swift:57-80`).

## 8. The menu-bar mark geometry

`Tokens/CadenceMarkTokens.swift`. Points inside the 18 pt status item, y down, from the approved prototype's `barMark`.
Arcs are degrees clockwise from twelve o'clock.

| Part | Value |
|---|---|
| side | 18 |
| centre | (9, 9) |
| ring radius | 6.9 |
| water radius | 5.3 |
| stroke | 1.2 |
| stroke thick | 1.7 |
| stroke, Increase Contrast | 1.5 |
| stroke thick, Increase Contrast | 2.0 |
| accent stroke | 2 |
| dash | 2.3, 1.95 |
| dots | 0.01, 2.4 |
| disc radius | 7.5 |
| hollow cut radius | 2.2 |
| hollow cut stroke | 1.3 |
| bang bar | rect(8.25, 4.6, 1.5, 5.4), corner 0.75 |
| bang dot | (9, 12.6), radius 0.9 |
| centre dot radius | 2.2 |
| hollow centre radius | 2, stroke 1.3 |
| notch arc | -12° to 48° |
| ears | -78° to -38°, and 38° to 78° |
| half | 180° to 359.9° |
| open top (paused) | 28° to 332° |
| broken (a source behind) | 72° to 390° |
| neutral ring | ink at 0.55; hover 0.90; Increase Contrast 1.0 |
| faint | 0.45 |
| meniscus | 1.6 |
| soft water, quieter day | 0.65 |
| soft water, paused | 0.40 |
| breath floor | 0.28 |
| seal scale / opacity | 0.7 / 0.4 |
| water lift after a tick | 1.35 at the start, 1.15 by 70% of the rise, then settles |

## 9. Screen metrics

Today (`Window/Today/TodayGeometry.swift`): stack below 800 wide; 12 columns; gap 12; hero top 16, side 24 (16 compact);
hero min height 212; headline margin 4; empty chart slot 48; sentence max width 544; Tempo 150 wide (96 narrow), top 8,
trailing 112 (16 narrow); forest stars 18 at 3 pt, opacity 0.7, in the top 44%; band height 148, legend 28, inset 8, top
inset 12, floor 2.5, ceiling 11, ticks at 4, 8, 12, tick inset 5, line 2.2; day dot 12 with a 2 pt stroke; today mark 20
with a 4 pt stroke; pending mark 16 with a 2.5 pt stroke; dash 4, 3; bracket width 6 at 0.38; today label 28 trailing,
36 rise, 4 pad; learning dot 22 with a 2 pt ring; card padding 16; failure padding 20/24; pebble 12; tick 20 with a 2 pt
stroke; focus ring 2; focus gap 4; family dot 9; block columns 8; block radius 4; span bar 16; span start 0.07, max 0.84;
time column 40; late tint 0.18; dropped tint 0.30; field button tint 0.10; on-world tint 0.14; found rows shown 5.

Panel (`Panel/PanelStyle.swift:29-57`): width 340; padding 16; block gap 12; row inset 8; row 40; tick 18 with a 2 pt
stroke and an 10 pt glyph; note 32; field 32; head 24; small button 24; undo 20; key 20; action 40; footer 28; focus ring
2; inverted key 0.22; slip dash 3; hover lift 1.08; press scale 0.97; disabled 0.45.

Settings (`Settings/SettingsStyle.swift:38-62`): nav width 160; nav gap 2; nav item 32; body max width 720; row 44; row
padding 8; head row 32; choice 32; chip 24; key 20; button 40; focus ring 2; Tempo 70; status tint 0.13; hover 0.12;
press 0.97; switch 38 by 22 with a 2 pt knob inset; disabled 0.45.

First run (`Settings/SettingsStyle.swift:64-76`): art 5 shares, text 7; min height 560; padding 32; top 48; Tempo 158;
step bar 4; step gap 4.

Insights (`Insights/InsightsView.swift:16-33`): chart max width 372; text share 5/11; chapter min height 216; padding 24;
gap 24; stack below 800; head row 32; trend 24; Tempo 120; segment 28; segment button 24; twin 24; focus ring 2; skeleton
after 100 ms.

Proof (`Proof/ProofView.swift:9-33`): two columns from 800; gap 12; card padding 16; head line 32; focus ring 2; press
0.97; disabled 0.45; seg track 0.08; status tint 0.13; on-world tint 0.14 and 0.20 hover; hover tint 0.12; dot 8; time
column 40.

Charts (`Charts/ChartSupport.swift:83-125`): plot 64; min bar 4; bar gap 8; bar radius 8; hatch spacing 6, stripe 3, fill
0.4, stripe 0.85; calendar cell 28, gap 4, ring 2, dash 4; split bar 88; split gap 2; slip zone 24, min 32, mixes 1.0 /
0.84 / 0.76; day shape track 12, label 32; strata layer base 20, unit 8, gap 2, max 192; count tile 80; swatch 8; table
row 28; edge 1 at 0.6 under Increase Contrast.

Capture (`Capture/CaptureBarView.swift:9-35`): width 620; icon 26; padding 12; line gap 8; line inset 2/4/2/4; chip gap 6;
chip row height 26; chip inset 6/4/0/4; chip padding 8; chip inner 4; family dot 8; key padding 6; status padding 8/12;
note inset 8/4/0/4; choice padding 12; focus ring 2; tint 0.13; hover 0.12; press 0.97; shadow margin 48
(`Sources/CadenceApp/CaptureController.swift:12`).

Window (`Sources/CadenceApp/WindowController.swift:20-26`): initial 1100 by 760; minimum 360 by 480; toolbar unified,
title hidden; the scrollbar gutter is reserved on every section when scrollbars always show
(`Window/WindowRoot.swift:147-150`).

Recap (`Recap/RecapTokens.swift:35-60`): tile stagger 0.024 s; tile from 0.86; tile corner 0.22; outlined stroke 2.5;
faint 0.2 with a 1 pt edge; focus ring 2, gap 4; bar rest 0.25, height 4; words share 1.25; tile max 56; grid max 400.

## 10. Tempo

`Tempo/CadenceTempoTokens.swift`. Tempo is the same in both themes: it is an illustration, not a themed surface.

Colours: coral `#FF7A45`, shade `#E2592B`, ink `#2A1710`, sun `#F5A524`, glass white at 0.86, metre marks ink at 0.22,
glass edge ink at 0.20, water surface `#FFAF85`, blush `#FF5F6D`, tongue `#FF8C9A`, shadow black at 0.14, badge shadow
black at 0.10, alarm `#D93B30`. Twenty-four flat prop colours are named in the same file.

Geometry, in the drawing's viewBox (x 0, y -12, 100 by 124, overflow 24): glass centre (50, 58), glass radius 36, water
radius 32.5, shoulders at 33.5 offset and y 66, upper arm 10.5, forearm 9.5, eye line 54 with eyes 22 apart, badge centre
(83, 21), ground pivot (50, 100).

Sizes: panel 44, hero 150, smallest 72, largest 190, sheet 96. Height is 1.24 times the width.

Motion: default beat 800 ms; slosh 14° choppy, 6° calm, 12° wave; bubbles rise 1.6 s, six times, only above water level
0.15 and at 0.85 opacity; foot step 3, hop 7, rock 4°; breathe scales 1.025 by 0.975. Pace: brisk 480 ms minus 30 per item
over, floor 340; slow 1100 plus 80 per item under, ceiling 1600; in rhythm 650 at noon plus 10 per hour after; at most 3
bubbles. The morning stretch becomes "ponder" at 11:00 and a quieter day carries a lantern from 18:00.
