# The faces, and why a lookalike is labelled a lookalike

His decision: use the Mac's own faces, with a setting so he can choose; the one hard limit is that Apple's fonts cannot be
committed to a public repository, so bundle an open rounded face as the default, use the Mac faces automatically when
they are installed, and say that plainly rather than presenting a substitute as the real thing.

## What the Mac uses

| Role | Face | Where it comes from |
|---|---|---|
| Text, labels, sentences | SF Pro | macOS system font |
| Numerals, answers, section titles | SF Pro Rounded | macOS system font, `.withDesign(.rounded)` (`Tokens/CadenceType.swift:24-30`) |
| Tickets, times, hashes, commands | Geist Mono Medium | Bundled in the repo, SIL OFL 1.1 (`App/Resources/Fonts/`, `OFL.txt`) |

Geist Mono is the easy one: it is already open-licensed, ships in the repository, and will be bundled in the Windows build
unchanged. The other two are Apple's.

## The limit, stated plainly

SF Pro and SF Pro Rounded are licensed by Apple for use on Apple platforms. They may not be redistributed inside a public
repository, and a Windows installer may not ship them. Anything else would be a licence violation, and no amount of
visual parity makes that acceptable.

They *can* be used if they are installed on the machine, which is legal: the user installed them. Apple distributes SF Pro
through its developer downloads, and some Apple software for Windows installs it. So the app checks, and uses them when
they are there.

## The strategy

1. **The default is a bundled open rounded face.** It ships in the app, so a fresh machine has Cadence's numerals.
2. **The Mac faces are used when they are installed.** At startup the font service asks DirectWrite for the installed
   families. If `SF Pro Rounded` is present, it is used for the rounded roles; if `SF Pro` is present, for the text roles.
   The Settings pane says which is in use and why.
3. **The setting exists and is explicit.** General, "Typeface": Automatic (the two rules above), the bundled face, or a
   named installed face. The value is stored in the config, so it survives updates and can be changed without a rebuild.
4. **The app never pretends.** When the bundled face is in use, the Settings row says so, in these words: "Nunito is
   bundled with Cadence. SF Pro Rounded is used when it is installed on this machine." A lookalike is never described as
   the real thing, and no screenshot is labelled as SF Pro when it is not.

## The bundled face: candidates, and what decides it

Three things decide it, in this order: a real 900 weight, tabular figures, and widths close enough that the type tokens
hold their line heights.

| Face | Licence | Weights | Rounded terminals | Notes |
|---|---|---|---|---|
| Nunito | SIL OFL 1.1 | 200 to 1000, so a true 900 | yes | The closest in feel to SF Pro Rounded's heavy numerals; shortlisted as the default |
| M PLUS Rounded 1c | SIL OFL 1.1 | 100 to 900 | yes | Heavier and wider; the Latin is drawn for Japanese pairing, so it sets wider |
| Baloo 2 | SIL OFL 1.1 | 400 to 800 | yes | Stops at 800, so the 900 roles would be faked |
| Quicksand | SIL OFL 1.1 | 300 to 700 | yes | Too light for the 900 roles |
| Varela Round | SIL OFL 1.1 | 400 only | yes | Single weight, unusable for this scale |

Nunito is the default unless measurement says otherwise, and the measurement is the point: the three checks are run on
the real strings at the real token sizes before Phase 3 draws a screen.

## What the measurement will decide

For each candidate, and for SF Pro Rounded where it is installed:

1. **Weight coverage**: the 900 role must be a real weight, not a synthesised bold.
2. **Figures**: whether the face has tabular figures (`tnum`). Every number in Cadence sits in a column, and proportional
   figures would make a list of counts jitter. If a candidate lacks `tnum`, it is out.
3. **Metrics against the references**: the same strings, at the eleven token sizes, compared with the 736 reference
   images. The deltas that matter are the cap height, the x-height, the advance width of a digit, and the width of the
   four heaviest roles (58/900, 44/800, 38/900, 28/900).
4. **A per-face correction table.** Where a face sets wider or narrower than SF, the tracking is corrected per token, in
   thousandths of an em, so the line still ends where the Mac's line ends. The correction is data, not a guess, and it is
   recorded next to the token.

The outcome is published as a table in `DESIGN-TOKENS.md`, with the face actually used for each screenshot, so nobody has
to infer which face they are looking at.

## What this cannot do

No bundled face is SF Pro Rounded. The glyph shapes differ, and at 58 pt heavy that is visible side by side. The app will
match the Mac exactly when the Mac's fonts are installed, and will match it closely, in the same voice, when they are not.
Both states are documented, and the setting makes the difference the user's choice rather than a hidden substitution.
