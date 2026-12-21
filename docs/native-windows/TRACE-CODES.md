# Trace codes, and the six that do not compute

Every commit in this lane ends with its own trace code on the last line, and the code is arithmetic rather than a
label: take the seven characters after `TRC-`, read each as base36 (A=10 to Z=35, digits as themselves),
multiply by its position counting from 1, sum, take the remainder mod 26, and the check letter is A plus that
remainder. `tools/trace-code.py` does it, and `--audit` checks the whole history against the rule.

## The audit

Six codes do not compute. They were written by continuing a letter pattern by eye, and a pattern breaks whenever
the number's last digit rolls over, which is what happened at 0021, at 0026 and again at 0030. Every one of these
commits is already pushed, and history is not rewritten to correct a check letter: the commits stand as written,
and this is the record of what is wrong with them.

| Commit | Subject | Written | The rule gives |
| --- | --- | --- | --- |
| `39df9d6` | Put the Log search and chips above the list, where the Mac has them | `TRC-CAD0021J` | `TRC-CAD0021M` |
| `1e3dd30` | Let a caller await the publication instead of polling for it | `TRC-CAD0026D` | `TRC-CAD0026V` |
| `3de886e` | Give the housekeeping wait a budget a shared runner can meet, and say why that is not the same as the clock case | `TRC-CAD0027V` | `TRC-CAD0027C` |
| `2a1b344` | Record the run where every job is green, and what it proves | `TRC-CAD0030A` | `TRC-CAD0030L` |
| `b6a30ca` | Send the status row through EntryWords too, which is why the file exists | `TRC-CAD0031H` | `TRC-CAD0031S` |
| `30e4a92` | Name the word helpers so they stop shadowing the enums, and teach the pre-bundle check that trap | `TRC-CAD0032O` | `TRC-CAD0032Z` |

From 0033 on, every letter is computed with the script before the commit is made. The next free code is
`TRC-CAD0043` plus the letter the script gives it. `TRC-CAD0041Y` is spent without being in history; see below.

## Every code in the lane

| Commit | Code | Computes | Subject |
| --- | --- | --- | --- |
| `4513008` | `TRC-CAD0001A` | yes | Record the green run that put the nine charts on the screen |
| `034690c` | `TRC-CAD0002H` | yes | Give the parity file a state for built-but-not-yet-looked-at, and one  |
| `eb14b53` | `TRC-CAD0003O` | yes | Make the slip bars as wide as their counts, and say where Log and Sett |
| `ae9e4a7` | `TRC-CAD0004V` | yes | Show the Log only accepted entries, and let its search read notes |
| `eb30284` | `TRC-CAD0005C` | yes | A filter chip that is a button, and the Log search and chips built on  |
| `f84c7f0` | `TRC-CAD0006J` | yes | Give the Log query arrays rather than a collection expression in a con |
| `b38d676` | `TRC-CAD0007Q` | yes | Name the shadowed enum by its namespace in the Log filter |
| `5fe168a` | `TRC-CAD0008X` | yes | Write down which control writes which field before building the Settin |
| `c689efc` | `TRC-CAD0009E` | yes | Name the filter event parameter, so the discard is a discard |
| `12fc45b` | `TRC-CAD0010Z` | yes | Write the chapter list type out, so the collection expression is an in |
| `0094b44` | `TRC-CAD0011G` | yes | Run the budget suites in their own report-only job |
| `7b051fc` | `TRC-CAD0012N` | yes | Mark a Log entry that was logged after its day was wrapped up |
| `016bef5` | `TRC-CAD0013U` | yes | Open an entry: its detail and every version, beside the list |
| `109b61a` | `TRC-CAD0014B` | yes | Make the capture harness say why a sheet failed, and draw the filter c |
| `d47577a` | `TRC-CAD0015I` | yes | Write the entry list type out, and check for the mistakes that keep co |
| `d9f9078` | `TRC-CAD0016P` | yes | Teach the pre-bundle check the third mistake, and prove it catches it |
| `5f022e3` | `TRC-CAD0017W` | yes | Import the geometry namespace the filter chip sheet uses |
| `96e57eb` | `TRC-CAD0019K` | yes | Split the Log filter bar into the three sheets that name its failing c |
| `a20632d` | `TRC-CAD0020F` | yes | Say what the chip shape is: the one that has rendered, not a guess |
| `39df9d6` | `TRC-CAD0021J` | no, CAD0021M | Put the Log search and chips above the list, where the Mac has them |
| `caaee2f` | `TRC-CAD0022T` | yes | Keep every sheet exception in a file, and draw a TextBox with nothing  |
| `02be0ef` | `TRC-CAD0023A` | yes | Merge the WinUI control resources in the capture application |
| `e01f7be` | `TRC-CAD0024H` | yes | Keep the harness startup inside a try, and merge the resources on the  |
| `299d266` | `TRC-CAD0025O` | yes | Give the capture harness an App.xaml, the way the real app has one |
| `1e3dd30` | `TRC-CAD0026D` | no, CAD0026V | Let a caller await the publication instead of polling for it |
| `3de886e` | `TRC-CAD0027V` | no, CAD0027C | Give the housekeeping wait a budget a shared runner can meet, and say  |
| `d38de99` | `TRC-CAD0028J` | yes | Let the chip rows wrap, drop the second Clear, and give the enums thei |
| `b45ae5b` | `TRC-CAD0029Q` | yes | Group the Log by day, and move the rows that have been looked at |
| `2a1b344` | `TRC-CAD0030A` | no, CAD0030L | Record the run where every job is green, and what it proves |
| `b6a30ca` | `TRC-CAD0031H` | no, CAD0031S | Send the status row through EntryWords too, which is why the file exis |
| `30e4a92` | `TRC-CAD0032O` | no, CAD0032Z | Name the word helpers so they stop shadowing the enums, and teach the  |
| `ae2dba1` | `TRC-CAD0033G` | yes | Make the proof coverage answer carry the files own numbers |
| `5cc1795` | `TRC-CAD0034N` | yes | File the trace codes that do not compute, and compute the letter by sc |
| `65114d0` | `TRC-CAD0035U` | yes | Build Proof: the four cards, the presets, the export and the check |
| `5f722db` | `TRC-CAD0036B` | yes | Give the Log title a width to trim against, so a narrow row ends in a |
| `cb55369` | `TRC-CAD0037I` | yes | Compile the Proof cards: name the colour namespace, pass a digest wher |
| `817a4ac` | `TRC-CAD0038P` | yes | Import the namespace AsTask comes from, before a run has to say so |
| `d037b3b` | `TRC-CAD0039W` | yes | Record the run that put Proof on a green head |
| `55f4d66` | `TRC-CAD0040R` | yes | Fix what the two Proof sheets showed: the coverage figure back, and a b |
| `ac90783` | `TRC-CAD0042F` | yes | Build the Recap hub: four cards on their colour worlds, the earlier lis |

## `TRC-CAD0041Y`: issued and not in history

`TRC-CAD0041Y` was written for the recap bridge, in a commit `a12d7dd` cut on `d037b3b` and split out of `55f4d66`
after `55f4d66` had already been pushed. `a12d7dd` exists only as a bundle in a working clone. It is not in this
branch's history and cannot be: `55f4d66` is not its ancestor, and a pushed commit is not rewritten to make room for a
split that arrived late.

The code is spent and must not be reused for something else. The work it named is on the branch - `Contract.swift` and
`MethodTable.swift` inside `55f4d66` - so only the code is missing from history, not the change.

## One commit that carries two changes, and why

`55f4d66` is stamped `TRC-CAD0040R` for the Proof sheet fixes, and its message describes only those. Its diff also
carries the recap bridge: `Contract.swift` +21 and `MethodTable.swift` +5, the `recap.hub` method and the six fields
`recap` had been dropping. Both changes were swept into one commit with `git add -A`, then split and sent as `dc0959f`
and `a12d7dd`; by then `55f4d66` was pushed and the split was not a fast-forward, so it could not be applied.

The tree at `55f4d66` is byte-identical to the tree at `a12d7dd` - `git diff --stat 55f4d66 a12d7dd` prints nothing - so
nothing was lost but the message. This section is the record of it, because history is not rewritten to correct a message
either.
