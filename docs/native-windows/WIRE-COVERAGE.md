# Wire keys the bridge emits that no C# test names

The bridge writes **225** distinct keys. **89** of them appear in no C# test at all.

This is the concrete form of the audit question. A key in that list is not proven to bind: if the C# record lost the property, or the wire
name drifted from it, every sheet would still draw (they are fed by the harness) and no test would say a word. The band's `usual_median`
was on this list until `CAD0511W`.

**How this was made, so its limits are visible.** The keys are every `"key":` the Swift bridge writes in Contract.swift. A key counts as
covered if that exact string appears anywhere in a C# test file - which is a weak proxy in both directions: a key can appear for another
reason, and a key can be covered by a round-trip test that never names it. So this is a worklist to read, not a coverage number.

## The keys

- `accepted`
- `actor`
- `after_seal`
- `approved_sources_network`
- `as_digests`
- `as_hashes`
- `backfilled`
- `builtin`
- `chain`
- `collectors`
- `counted_days`
- `counted_workdays`
- `day_boundary_hour`
- `day_boundary_minute`
- `days_open`
- `days_sealed`
- `decisions_challenged`
- `duration_seconds`
- `editable`
- `enabled`
- `encrypted_at_rest`
- `env`
- `estimate_min`
- `every_minutes`
- `failures`
- `figures`
- `findings`
- `first_activity`
- `folder_display`
- `forming`
- `forming_note`
- `forming_of`
- `forming_workdays`
- `gen_ai`
- `gen_ai_sessions`
- `hotkey_capture`
- `hotkey_discreet`
- `hotkey_quick_note`
- `idle_seconds`
- `inbox_count`
- `incidents`
- `is_caution`
- `is_figure`
- `isolation_detail`
- `items_logged`
- `last_activity`
- `last_sealed`
- `markdown`
- `meetings_led`
- `mentored`
- `metrics`
- `monthly`
- `network_summary`
- `notification_titles`
- `occurred_at`
- `one_on_one`
- `one_on_one_date`
- `plain_text`
- `plan_done`
- `plan_line`
- `plan_percent`
- `planned_at`
- `posted_to`
- `presence_spans`
- `prompts`
- `prs_merged`
- `quantity`
- `reason_note`
- `sealed_workdays`
- `self_initiated`
- `session_event`
- `sessions`
- `slip_reason`
- `slips_blocked`
- `slips_reprioritised`
- `slips_too_big`
- `tags`
- `tickets`
- `title_window`
- `trend`
- `trend_up`
- `usual_by_now_high`
- `usual_by_now_low`
- `week_start`
- `with_titles`
- `witness_code`
- `witnesses`
- `workdays_counted`
- `wrap_times`
