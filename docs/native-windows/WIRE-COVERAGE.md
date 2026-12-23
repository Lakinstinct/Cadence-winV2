# The wire keys no C# test names, sorted by what happens if one drifts

226 keys are written by Contract.swift; 89 of them appear in no C# test. A key with no test is not automatically a hole, so this file sorts
them the way the audit asked: by what a person would see if the key stopped arriving, not by how easy it is to test.

**How the sort was made, so its limits show.** Two mechanical facts per key: the type of the C# property that binds it, and whether any view or
design-system file references that property at all. A key whose property is a string and is referenced somewhere is placed first, because a
missing string draws a blank where words belong. A key whose property is a number, a flag or a list and is referenced is placed second. A key
no view references is placed third - it is structural, or it is dead, and either way a person does not see it. That is a sort, not a verdict:
an entry still needs a look before it is called a hole, and the last tier is where a key may be genuinely unused and should be removed rather
than tested.

## First: a blank where words should be

These are strings a view draws. If one stops arriving, the row or card is still there with nothing in it, which is the failure a person
notices immediately and a sheet with a specimen will never show.

- `yesterday` - **covered since `CAD0531R`**, mutation-proved: renaming the member in the payload fails
  `WireTests.TheLastWorkdaysCardTravelsWithItsOwnWords`. The last workday's card on Today, whose two lines are the card, and
  whose absence is the difference between a card and a button with no subject.
- `folder_display` - **covered since `CAD0519E`**: `WireTests.TheStoresFolderAndSizeCrossTheWire` binds it and the store's size and backups in
  the bridge's own shape, and a second test pins an absent size as null rather than zero bytes. Proved by mutation: with the field deleted
  from the payload the test fails. The log folder path in Settings' Data pane, where blank meant "Back up now" sitting above nothing.
- `forming_note` - **covered since `CAD0520F`**, mutation-proved. The sentence Insights shows while it is still learning, plus its two counts.
- `markdown`, `plain_text` - **covered since `CAD0522H`**, mutation-proved on the plain text. The recap and proof text a person copies.
- `network_summary`, `isolation_detail`, `approved_sources_network` - **covered since `CAD0521G`**, mutation-proved on the isolation detail.
  The privacy pane's sentences.
- `hotkey_capture`, `hotkey_discreet`, `hotkey_quick_note` - **covered since `CAD0521G`**, mutation-proved on the discreet shortcut. The three
  shortcuts as the settings rows print them.
- `actor` - **covered since `CAD0523J`**, mutation-proved. The actor on an entry's history line, which the Log's detail prints as "v2 . Person
  . Mon 22 Dec 14:10".
- `self_initiated`, `builtin` - **covered since `CAD0522H`**, mutation-proved on both. The word a ticket class is called by, and the name of a
  collector a person did not write.

Every key in the first tier is now covered by a test that has been seen to fail when the field is dropped. The second and third tiers are
untouched, and the parent's instruction stands: ten proven beats twenty-five asserted.

## Second: a number or a state a person reads

Missing, these draw zero, an empty list or a missing mark. Some are visible, some are only felt.

- Counts and percentages: `counted_days`, `counted_workdays`, `sealed_workdays`, `plan_done`, `plan_percent`, `usual_by_now_low`,
  `usual_by_now_high`, `with_titles`, `title_window`, `as_digests`, `as_hashes`.
- Lists a screen draws: `metrics`, `failures`, `collectors`, `wrap_times`, `figures`, `tickets`, `monthly`, `one_on_one`,
  `one_on_one_date`, `slip_reason`.
- States and flags: `forming`, `after_seal`, `backfilled`, `enabled`, `accepted`, `notification_titles`, `encrypted_at_rest`,
  `day_boundary_hour`, `day_boundary_minute`, `every_minutes`, `duration_seconds`, `occurred_at`, `mentored`, `gen_ai`, `chain`, `env`.

**Covered since this commit, mutation-proved:** `day_boundary_hour`, `day_boundary_minute` and `wrap_times`, by
`WireTests.TheDayBoundaryAndTheWrapTimesCrossTheWire`. The day boundary is the row Settings' General pane prints as
"Day ends at 04:00" and the wrap times are the list the Reminders pane draws. Both were sent by the core and asserted by
nothing, which is worse than a blank: a renamed key leaves "Day ends at 00:00" and an empty list, and a wrong fact looks
more true than a missing one. Proved by mutation - renaming the payload key to `dayBoundaryHour` fails the test.

**Covered since this commit, mutation-proved:** `with_titles`, `as_digests`, `as_hashes`, `sealed_workdays`,
`counted_workdays`, `plan_done` and `planned`, by `WireTests.TheProofsCoverageCountsCrossTheWire`. These are the four
numbers on Proof's coverage card - "356 items", "48 items", "8 items" and "19 sealed workdays" - and each is printed
beside the sentence that explains what it counts. A dropped key draws 0, and "0 items" on a proof is not a blank: it is
a claim that the file holds nothing. Proved by mutation - renaming `with_titles` to `withTitles` fails the test.

**Covered since this commit, mutation-proved:** `counted_days`, `usual_low`, `usual_high`, `usual_by_now_low`,
`usual_by_now_high`, `by_now_low`, `by_now_high`, `clock` and `legend`, by
`WireTests.TheUsualRangeAndTheUsualByNowCrossTheWire`. These are the numbers in the band's own sentence - "Usual day 4 to
9. Usual by 13:32: 3 to 7." - and a dropped one draws a range of zero to zero, which reads as a fact about a person's
habits rather than as a fault. Proved by mutation - renaming `usual_by_now_low` to `usualByNowLow` fails the test.

## Third: no view references it

39 keys whose C# property no view or design-system file mentions. They are structural, or they are dead. Worth a look before anything is
written for them - a key nothing reads may be a key nothing should send.

`days_open`, `days_sealed`, `decisions_challenged`, `editable`, `estimate_min`, `findings`, `first_activity`, `forming_of`,
`forming_workdays`, `gen_ai_sessions`, `idle_seconds`, `inbox_count`, `incidents`, `is_caution`, `is_figure`, `items_logged`,
`last_activity`, `last_sealed`, `meetings_led`, `plan_line`, `planned_at`, `posted_to`, `presence_spans`, `prompts`, `prs_merged`,
`quantity`, `reason_note`, `session_event`, `sessions`, `slips_blocked`, `slips_reprioritised`, `slips_too_big`, `tags`, `trend`,
`trend_up`, `week_start`, `witness_code`, `witnesses`, `workdays_counted`.

## What this is not

It is not a coverage number and it is not a list of tests to write. The first two tiers are where a test would earn its place, and only for the
keys whose subject is a value arriving rather than a value the harness supplies. The third tier is a question about the contract, not a test.
