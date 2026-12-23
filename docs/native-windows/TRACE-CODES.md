# Trace codes that were written rather than computed

`tools/trace-code.py` computes the letter a commit's code ends with: the seven characters after `TRC-`, each read as base36,
multiplied by its position, summed, mod 26. The letters in this port were being continued as a pattern instead, and a pattern
breaks whenever the number's last digit rolls over.

Thirteen codes from 23 December do not compute. They are listed here as issued, beside what the rule gives, so that somebody
who finds `CAD0535P` in a year finds out from the same place that it should have been `CAD053T`.

| Issued | The rule gives | Commit |
| --- | --- | --- |
| CAD0525M | CAD052N | 56d07eb the ribbon is solid |
| CAD0526N | CAD052U | 91b7578 two rows close on pictures |
| CAD0527P | CAD052B | e26e48e the inbox-arrival notification the Mac never sends |
| CAD0528Q | CAD052I | f5adf78 the ribbon goes behind the dots |
| CAD0529R | CAD052P | a47fe37 the band loses two lines the Mac never draws |
| CAD0533K | CAD053F | 83f058e the run proved thirty rows |
| CAD0535P | CAD053T | 13fa7b9 the band draws its layers in one order |
| CAD0536Q | CAD053A | ba70561 the check that sees the class |
| CAD0537R | CAD053H | b8fa594 two banners read |
| CAD0538S | CAD053O | 6a7e1ce twenty-four rows, twenty-three marks |
| CAD0539T | CAD053V | 6e908e1 eleven citations of sheets that do not exist |
| CAD0540U | CAD054Q | 2d2a4ad the white box check was wrong about a face |
| CAD0541V | CAD054X | 209213b the white box check counts what is drawn |

`CAD0542W` was also wrong and is corrected to `CAD0542E`, because that commit had not been pushed. The rest are on the branch
and rewriting pushed history is worse than a wrong letter with a record of it.

## Why it went unnoticed

The script has computed the letter since the day five codes were found wrong, and nothing ever called it: not the gate, not
the bundle check. A code that does not compute was never checked by anything.

`tools/pre-bundle-check.py` now audits the commits a bundle carries and fails on a code that does not compute, with the base
passed in as `TRACE_BASE` (the pusher knows it; without it the check falls back to the branch's upstream merge-base, and says
so rather than passing quietly). The whole history has codes that do not compute, written before the script existed, so the
audit is scoped to the range being handed over rather than to everything.

That is the same fault as the ribbon nobody could see and the sheet that passed with five empty dots: a check that is not
wired into the thing it guards is a comment.
