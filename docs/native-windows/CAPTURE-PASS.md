# The capture pass: which of the 28 a runner can prove

The frontend's capture list names 28 rows and six sittings on a real machine. This says, row by row, whether the build can
produce that evidence itself, and on which drawing path, so that a sheet is only ever filed against a row whose claim it
actually makes.

## The rule a sheet has to pass

A capture counts only if the pixels came through the path the app renders through. The harness is allowed because it
instantiates the app's own classes and calls their own drawing code; it is not allowed to re-draw anything itself, and a sheet
built from a harness-only rendering is evidence about the harness, not about the app.

**Where the harness actually sits, stated plainly.** It builds the *views* - `TodayView`, `LogView`, `InsightsView`,
`SettingsView`, `RecapView`, `ProofView`, `InboxView`, `WindowFrame` - and not the sections that own them. The app's path is
`WindowFrame.Open` -> a section -> the view. So a sheet here is one level below the app: the same view class, the same DTOs the
bridge would hand it, drawn by the same code, but without the section around it. That is enough for a row whose claim is "this
control in this state looks like this". It is **not** enough for a row whose claim includes the section's own behaviour - the
notice line on a failed read, the skeleton before a slow read, the empty-versus-error branch - because those live in the
section, and the harness has no bridge to drive it.

The fix for that exists now: `Cadence.UI.CaptureHarness/FakeBridge.cs` implements the bridge and answers specimen DTOs, so a
section is built the way the app builds it and its own read paths run for real. It has three switches - Answers, Slow, Empty,
Fails - and a bridged sheet names the switch it set, because a slow read and a refused read must not look like the same
picture. Two constraints came out of building it:

1. The gate's harness check compiles that file on its own, so a bridge member cannot call into the harness. A specimen the
   bridge needs is handed to it by the harness before the sheets are built (`FakeBridge.Insights`, `.Day`, `.Entries`), and a
   bridge given nothing answers a failure that names the member rather than a plausible empty page.
2. A sheet is drawn synchronously, so a bridged sheet awaits its read with `GetAwaiter().GetResult()`. That is safe only
   while the bridge answers synchronously; a sheet that needs the Slow switch has to pump the dispatcher instead, and no
   sheet claims a skeleton until it does.

Bridged sheets so far: `today-section`, `log-section`, `insights-section`, `inbox-section`, their discreet variants, a refused
variant for each of the four, so the notice on a failed read is a picture and not a promise, and `insights-section-skeleton`,
which starts a three-second read and photographs at 250 ms.

Two things the sheets taught, both of which were app defects rather than sheet mistakes: a placeholder that appeared a hundred
milliseconds after a *fast* read had already drawn the page and stayed there, and a recap list that started at "Item 2" because
the kicker above it was counted as a row. A sheet is worth more than its row when it can fail for a reason nobody expected.

Three things follow, and each one is a place a sheet can fail:

1. **Same class, same state.** The sheet must build the control the app builds, with the state set through the control's own
   API (`Show(items)`, `BeginEdit`, a preference passed the way the frame passes it). A sheet that sets a private field or
   draws a copy is a harness-only path and cannot close a row.
2. **Same data shape.** Specimen data is allowed and is what the harness is for, but it must be the shape the bridge returns,
   because a state the core cannot produce is not a state the app can reach.
3. **Same theme, both ways.** Every sheet runs in light and dark with the body-brightness pair check, so a dark sheet cannot
   be a light one wearing a dark name.

What the harness cannot do is run time or the operating system. A row whose claim is about what happens *after* a click, over
a hundred milliseconds, or under a system setting is not a picture: it is a sequence, and it belongs to a machine.

## Row by row

`Path` is the drawing path the pixels would come from. `Runner` is whether that path exists in the harness today.

### A. Discreet mode

| Row | Path | Runner | What the sheet would be |
| --- | --- | --- | --- |
| CORE-UI-154 | `TodayView`, discreet on | yes | plan rows as "Task 1", no Tempo, no ticket chips |
| UI-TODAY-26 | same sheet as CORE-UI-154 | yes | one capture closes both |
| CORE-UI-094 | `LogView`, discreet on | yes | entry rows as "Item 1", no keys |
| UI-RECAP-08 | `RecapView`, discreet on | yes | earlier recaps as their place |
| UI-PROOF-11 | `ProofView`, discreet on | yes | proof rows redacted |
| UI-INBOX-04's sibling | `InboxView` with `Discreet` on | yes | item cards as their place |

### B. The wrap-up's states

| Row | Path | Runner | Why |
| --- | --- | --- | --- |
| CORE-UI-055 | `WrapUpSheet` Ready step, yesterday inside grace | yes, if the sheet's own API reaches Ready | the grace state is data plus a step, not a sequence |
| CORE-UI-056 | the seal sweep, mid-animation and held | **no** | two frames of an animation and a hold are time; a still cannot prove either |
| held-tile note | the note opening under a held tile | **no** | a press-and-hold is input |

### C. Loading and empty

| Row | Path | Runner | Why |
| --- | --- | --- | --- |
| CORE-UI-151 | the skeleton, after a read passes 100 ms | **yes, since the bridge** | `insights-section-skeleton` builds the section, starts a three-second read, photographs at 250 ms and forbids the chapter's own words: it can only pass by catching the skeleton before the answer |
| UI-INBOX-04 | `InboxView` with no items | yes | the empty state, drawn by the same component the Log uses |

### D. Today and the window

| Row | Path | Runner | Why |
| --- | --- | --- | --- |
| UI-WIN-10 | day stepping under Left/Right/Escape | **no** | three states in a sequence, and the claim is that the keys do it |
| UI-TODAY-16 | the metric card's table twin, toggle pressed | yes | the toggle's own API sets the twin; both halves are drawn |
| UI-WIN-06 | the reserved scrollbar column, with the system setting off | **no** | the row exists because of a Windows setting, and the harness cannot change it |
| Inbox footnote | `InboxView` with proposals | yes | already drawn on `inbox-proposals` |

### E. Insights

| Row | Path | Runner | Why |
| --- | --- | --- | --- |
| CORE-UI-099 to CORE-UI-109 | `InsightsView` with a full range | yes | the chapters are the core's data drawn by the app's own chapter views |
| UI-INSIGHT-17 | `InsightsView` with `ShowsStreak` off | yes | the preference is passed the way the frame passes it |

### F. Settings

| Row | Path | Runner | Why |
| --- | --- | --- | --- |
| UI-SET-01 | `SettingsView` at its designed size | yes | the pane list and General |
| UI-SET-03 | all eight panes | yes | one sheet per pane |
| UI-SET-08 | the Tickets pane | yes | the mono face and the checked example |
| UI-SET-14 | rest, hover, pressed, focus, disabled | **no** | four of the five states are the shell's visual states under a real pointer and keyboard |

### G. Not a screenshot

| Row | Why |
| --- | --- |
| UI-TRAY-05 | the shell paints its own highlight; only an observation on a real tray separates ours from theirs |
| UI-TRAY-06 | the shell's highlight is not ours to style: a decision, not a picture |
| UI-INSIGHT-18 | "nothing here moves" is the absence of an animation; a still cannot prove it |
| CORE-UI-152 | the state does not exist yet; a capture today would show nothing |

## What this leaves for the machine

Five rows need an interactive desktop, in one sitting:

- CORE-UI-056 - seal, and catch the sweep and the held end state.
- UI-WIN-10 - Left, Left, Right, Escape.
- UI-WIN-06 - scroll bars set to always show, then Log and Insights.
- UI-SET-14 - one control in five states.
- the held-tile note - press and hold a signal tile.

Plus the four in section G, which are not captures at all.

Everything else on the 28 is a sheet the build can produce, and the pass is worth running for that alone.

## A duplicate-picture audit over the whole captures branch

The harness fails a run when two sheets in one family draw the same pixels (the dark/light pairs, the discreet twins,
the numbered series, the reduced panel, the capture bar's variants). That covers the families it knows about. This is
the other half: a check over every picture on the branch at once, which catches a duplicate across families.

How it was run: list the branch's PNGs through the contents API, download all of them, and group them by sha256.

    curl -sS "https://api.github.com/repos/Lakinstinct/Cadence-winV2/contents/?ref=captures" -o /tmp/contents.json
    # then download each name from raw.githubusercontent.com/<owner>/<repo>/captures/<name>
    sha256sum *.png | awk '{print $1}' | sort | uniq -c | sort -rn | awk '$1>1'

207 files, 206 pictures, three groups of identical bytes:

- `capture-bar`, `capture-bar-note`, `capture-bar-duplicate` - the same picture under three names. A real defect, and
  fixed in 7c7999b: the bar's chips and its duplicate offer arrive from a parse the view awaits, and the sheets were
  built and captured in the same turn, so they drew the field and the hint and no chips at all. The sheets now wait for
  the parse, and a variant that draws nothing of its own fails the run.
- `settings-general.png` and `settings-general@2x.png` - both 1640x1120, so the plain name is a copy of the 2x capture
  rather than a 1x one. That is the publishing step's naming, not a drawing defect: the sheet at scale 1 is drawn and
  then overwritten by the one at scale 2 under the plain name.
- `inbox-empty` and `empty-inbox-light-200` - two sheets that draw the same empty inbox at the same scale. Redundant,
  not wrong: both are honest pictures of that state, and the 100 and 200 text-scale pair does differ (720x236 against
  1440x472).

Nothing else on the branch is a duplicate, which is the useful result: every other picture is its own drawing.
