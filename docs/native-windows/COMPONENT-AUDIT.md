# What I have written, against the macOS files it must map to

The rule: every piece of UI maps to a named file in `ashwingopalsamy/Cadence` at pin b720f224, is a port of that file,
and a macOS view built from three sub-views is ported as three. Anything without a counterpart is an addition and does not
count as parity.

## Maps to a macOS file

| C# type | macOS file at the pin |
|---|---|
| `Cadence.UI/DesignSystem/CadenceTheme.cs` | `Tokens/CadenceColor.swift` |
| `Cadence.UI/DesignSystem/CadenceText.cs` | `Tokens/CadenceType.swift` |
| `Cadence.UI/DesignSystem/GlyphView.cs`, `GlyphGeometry.cs` | `Tokens/CadenceSymbols.swift` |
| `Cadence.UI/DesignSystem/MarkView.cs` | `Mark/MarkRenderer.swift`, `Mark/MarkForm.swift` |
| `Cadence.Capture/MarkRasteriser.cs` | `Mark/MarkRenderer.swift` (the bitmap path for the status item) |
| `Cadence.DesignSystem/**` (tokens, geometry, type, colour, motion) | `Tokens/CadenceSpace.swift`, `CadenceType.swift`, `CadenceColor.swift`, `CadenceMotion.swift`, `CadenceMarkTokens.swift`, `Window/Today/TodayGeometry.swift` |

## Additions: no macOS counterpart, and why

These six are Windows-side drawing primitives, not ports. SwiftUI has modifiers for a rounded ground, a capsule button, a
hairline and a switch; WinUI has no equivalent, so the styling has to live in a type. They are recorded as additions and
they do not count as parity. Their job is to be the internals of the ported views, nothing more.

| C# type | Why it exists | Rule status |
|---|---|---|
| `CadenceSurface`, `CadenceDivider` | The rounded ground and the hairline, which SwiftUI expresses as `glassEffect`/`RoundedRectangle` modifiers | Addition, internal only |
| `CadenceButton`, `CadenceChip`, `CadenceToggle` | Capsule button, small capsule label, switch in the design's colours | Addition, internal only |
| `CadenceCard`, `CadenceRow`, `CadenceTile`, `CadenceSectionHead`, `CadenceProgressBar` | Generic list and card shapes | Addition, and wrong in shape: the Mac has `Window/Today/TodayCards.swift`, `Window/Today/TodayControls.swift`, `Settings/SettingsRows.swift`, `Panel/PanelParts.swift`, `Sheets/SheetParts.swift`, `Log/LogParts.swift`. Those are what get ported, and these generic versions are replaced by them rather than built on. |

## What this changes in the plan

The component layer is not a generic kit. It is a port, file by file, of the macOS view files above, in the same
decomposition: `TodayHero`, `TodayCards`, `TodayControls`, `TodayBandView`, `PanelParts`, `SettingsRows`, `SheetParts`,
`LogParts`, `ChartSupport` and the ten charts, `CaptureBarView`, `FirstRunView`, and the rest. Each ported file keeps the
macOS file's name in the commit message and in its parity row.

The generic types above stay only where a ported view needs them as internals; none of them gets a parity row.
