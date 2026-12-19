# Tempo: the port plan, file for file

Tempo is not a design task. It exists in code in the macOS repository at b720f224, under `Sources/CadenceUI/Tempo`, and it
copies across the way the mark did: geometry and data, not pictures.

## The files, in dependency order

| macOS file | Lines | What it is | Port to |
|---|---:|---|---|
| `CadenceTempoTokens.swift` | 154 | The constants: view box, overflow, stroke widths, beat periods, the water rules | `Cadence.DesignSystem/Tempo/CadenceTempoTokens.cs` |
| `TempoPose.swift` | 214 | 49 poses as data: arms, held props, head and front props, legs, eyes, mouth, badge, tilt, one gesture with its period, water level, surface, note | `Cadence.DesignSystem/Tempo/TempoPose.cs` |
| `TempoPath.swift` | 221 | The body path and the prop shapes, as numbers | `Cadence.DesignSystem/Tempo/TempoPath.cs` |
| `TempoSpec.swift` | 119 | Which pose a day gets, adapted by the day's numbers: pace, hour, plan progress | `Cadence.DesignSystem/Tempo/TempoSpec.cs` |
| `TempoProps.swift` | 167 | Drawing the held and worn props | `Cadence.DesignSystem/Tempo/TempoProps.cs` |
| `TempoRenderer.swift` | 467 | The whole figure: body, props, eyes, mouth, badge, water, bubbles | `Cadence.DesignSystem/Tempo/TempoRenderer.cs` |
| `TempoView.swift` | 122 | The SwiftUI view around the renderer, its size and accessibility | `Cadence.UI/Tempo/TempoView.cs` |
| `TempoSheet.swift` | 113 | The pose sheet used by the token sheet | `Cadence.UI/Tempo/TempoSheet.cs` |

The first six are pure drawing and data, so they live in `Cadence.DesignSystem` and can be tested and rasterised here.
Only the last two are WinUI.

## The diff target

`docs/snapshots/suite/tempo` holds 196 PNGs: 49 poses, each in light and dark at 1x and 2x. Every pose therefore has a
picture to check against, one for one, which is what item 2 is measured with. The port is done when a rasterised pose
matches its reference and the mismatch is measured rather than eyeballed.

## Order of work

Tokens, poses, paths, spec, props, renderer - each with a test that pins the numbers it carries - then the view, then the
sheet. The rasteriser already exists for the mark and is reused, so a pose can be drawn to PNG here and compared with its
reference before any Windows build runs.
