# What only a real Windows desktop can prove

Rows in `UI-PARITY.csv` that are `BUILT_UNVERIFIED` because the evidence they need cannot be produced in CI: no interactive
desktop session, no notification permission, no Explorer to restart, no pointer to hover. Everything here is built; none of it
has been watched happening.

Run these in order on one machine with a real install. Each step says what to do and what must be true, so a step either
passes or it does not.

## Before you start

1. Install with the current installer, then open Cadence once and finish first run.
2. Leave the app running. Keep this list beside you.

## The proof, in the order worth checking

| # | Rows | Do this | It passes when |
|---|---|---|---|
| 1 | CORE-UI-025, Tray | Rest the pointer on the tray icon for a second | A tooltip appears with the day's own words, and it changes when the day's state changes |
| 2 | UI-WIN-04, UI-NOTIF-04 | Seal a day so a wrap-up is due, then wait for the reminder | A Windows notification appears in the Action Center with the app's icon, and its buttons read Plan now / In 30 min / Skip today |
| 3 | UI-NOTIF-05 | Press **In 30 min** on that notification | Exactly one notification comes back half an hour later, replacing the earlier one rather than adding to it |
| 4 | UI-NOTIF-06 | Press **Plan now** | The plan sheet opens for the day the reminder named |
| 5 | CORE-UI-0xx, Tray | Restart Explorer (Task Manager, Windows Explorer, Restart) | The tray icon comes back on its own within a few seconds, with the same mark it had |
| 6 | UI-SET-06, Capture | Press the capture shortcut from another app | The capture bar appears over that app, the caret is in the field, and the other app does not come forward |
| 7 | UI-SET-06 | Type a line and press Enter | The bar closes, the capture sound plays, and the line is in Log |
| 8 | General, Start at login | Sign out and back in | Cadence starts on its own, and Settings, General still shows Start at login on |
| 9 | UI-SET-10 | In Settings, Data, press **Restore** and pick a backup | The restore runs and the day shows the restored log |
| 10 | UI-SET-09, About | Open Settings, About | App isolation reads what this install actually is, not a guess |
| 11 | CORE-UI-023, disk | With BitLocker off, open Settings, Privacy | Encrypted at rest says No and says what the file is, rather than a dash |
| 12 | CORE-UI-026, Tray | Right-click the tray icon and read the menu, then pick each item once | Nine items with the day's next step named, Log something opening the capture bar, Pause capture showing "until a time" and then Resume, Not working today offering Leave, Sick and Holiday, Settings opening the Settings section |
| 13 | CORE-UI-028 | Turn on Settings, Accessibility, Contrast themes in Windows | The tray mark uses the heavier ring, not the light one |
| 14 | CORE-UI-001 to 024 | Watch the tray icon across a day: before planning, after planning, in rhythm, at wrap-up, sealed | The mark changes with the day and is never blank, and the tooltip says the day's own headline |
| 15 | CORE-UI-027 | Bring the day into a state that has something to say (plan a day, or seal one so a wrap-up is due) and watch the tray icon without touching it | The amber part of the mark dims and brightens three times over about five seconds, then holds still and does not animate again until the day's state changes. With Settings, Accessibility, Visual effects, Animation effects turned off, the mark appears already still |

| 16 | CORE-UI-040 | Open the panel, tick an open row, then press **Undo**; tick it again and leave it four seconds | The row dims at once and the count reads Logged, 2 of 3 with Undo beside it; Undo puts the row back open and writes nothing; the second tick writes itself after four seconds, and closing the panel with a tick still waiting writes it too |
| 17 | CORE-UI-029 to 035 | From the panel press the day's one action in turn: Plan your day, Wrap up, Seal as empty, See last week's recap | The plan sheet opens over the panel at the sheet's own width, the wrap-up opens over it, Seal as empty seals the day and the panel shows it sealed, and See last week's recap opens the window on Recap |

| 18 | CORE-UI-041 | Open the panel and work it from the keyboard only: down through the plan, Space on a row, up back to the field, Ctrl+Enter, Ctrl+O, Esc | Down reaches the first tickable row and walks down to "N more in Today"; Space ticks the focused row; up returns to the log field; Ctrl+Enter runs the day's action; Ctrl+O opens the window on Today; Esc closes the panel; and the focus ring is visible at every stop |

| 19 | CORE-UI-045, 046, 048 | Press the capture shortcut, type a line, press Ctrl+Enter; then press Up on the empty field and save; then press the quick-note shortcut and type a note | Ctrl+Enter saves the line and leaves the bar open with the field empty; Up puts the last line logged today back in the field and saving it leaves one entry rather than two; the quick-note shortcut opens the bar with the kind chip already reading Note |

| 20 | CORE-UI-051 | Open the plan sheet from the panel and press Not working today, Leave; then open it again and press Later; then Start the day with one row ticked | Leave declares the day off and the sheet closes; Later closes and writes nothing; Start the day commits the picked rows and the sheet closes with the plan showing |

| 21 | CORE-UI-120, 121, 122 | Open Proof, press **Copy codes** and paste somewhere; then press **Export and check** and pick a file; then press **Check a file** and pick that same file | The clipboard holds the codes, one a line, as day and code; the export writes a file and the page shows what the core's verifier said about it; checking the same file passes without changing the ledger |

| 22 | Packaging, signing | On a clean Windows machine with a browser that has never seen this file, download the unsigned installer and run it | Record the exact wording of the download warning and of the SmartScreen dialog, and whether the publisher line says "Unknown publisher". The installer is not signed, so the record is of what an unsigned build shows; the signed comparison needs a certificate this repository does not hold, and is step 23 |
| 23 | Packaging, signing | With a certificate in hand, sign the installer with `build.ps1 -CertificatePath`, then repeat step 22 on another clean machine | The publisher line names the certificate's subject, `signtool verify /pa` passes, and the record says whether SmartScreen still held it behind "More info". Whether it does is Microsoft's decision at the time, not something this repository can assert |

| 24 | UI-WIN-06 | Turn Windows' "Always show scroll bars" on in Settings, Accessibility, Visual effects, then move between a section that scrolls (Log with many entries) and one that does not (Today with a short plan) | The content's right edge does not move. With the setting off the bar is an overlay and the reservation is zero by the Mac's own rule, so the row needs the setting on to be seen |

| 25 | UI-WIN-01 | Drag the window's corner as small as it goes, then move it, quit Cadence and open it again | It stops at 360 by 480 and does not go smaller; it reopens at the size and place it was left, not at the first size |

Anything that fails, note the step number and what you saw; each step names the row it moves, so a failure is a row that stays
unproven rather than a vague report.
