using System.Text.Json.Nodes;
using Cadence.Contracts;
using Cadence.Bridge;
using TaskStatus = Cadence.Contracts.TaskStatus;
using Xunit;

namespace Cadence.Tests;

public class WireTests
{
    [Fact]
    public void EnumsTravelAsTheStoresOwnSpelling()
    {
        var json = Wire.ToJson(new { kind = EntryKind.PrMerged, origin = Origin.SelfReported, status = EntryStatus.Proposed, family = Family.Ai });
        var node = JsonNode.Parse(json)!;
        Assert.Equal("pr_merged", node["kind"]!.GetValue<string>());
        Assert.Equal("self_reported", node["origin"]!.GetValue<string>());
        Assert.Equal("proposed", node["status"]!.GetValue<string>());
        Assert.Equal("ai", node["family"]!.GetValue<string>());
    }

    [Fact]
    public void ADaySurvivesARoundTripThroughTheWire()
    {
        var day = new DayStateDto(
            new DateOnly(2026, 10, 29),
            DayKind.LeavePlanned,
            "Planned leave",
            new OnCallRangeDto(DateTimeOffset.Parse("2026-10-29T00:00:00+05:30"), DateTimeOffset.Parse("2026-10-30T00:00:00+05:30")),
            null,
            DateTimeOffset.Parse("2026-10-29T18:12:00+05:30"),
            Array.Empty<PlanTaskDto>(),
            new DayRingDto(0, 0, 0, 0, Array.Empty<TaskStatus>()),
            null,
            new DayStoryDto(DayState.Leave, "sky", "You are on leave.", "Nothing is expected today.", "On leave"));

        var back = Wire.FromJson<DayStateDto>(Wire.ToJson(day));

        Assert.Equal(day.Date, back.Date);
        Assert.Equal(DayKind.LeavePlanned, back.Kind);
        Assert.Equal("Planned leave", back.KindLabel);
        Assert.Equal(day.OnCall, back.OnCall);
        Assert.Equal(day.SealedAt, back.SealedAt);
        Assert.Equal(DayState.Leave, back.Story.State);
        Assert.Null(back.Streak);
    }

    [Fact]
    public void AnEntryCarriesEveryFieldTheLogShows()
    {
        var entry = new EntryDto(
            "01JBY0M8R2000000000000000B",
            new DateOnly(2026, 10, 28),
            EntryKind.PrMerged,
            Family.Delivery,
            "Ship retry budget for capture path",
            DateTimeOffset.Parse("2026-10-28T15:12:40+05:30"),
            184,
            1,
            new TicketDto("ACME-482901", false),
            new[] { new LinkDto("https://git.example.com/acme/ledger-core/pull/405", "PR #405") },
            new[] { "retry" },
            Origin.Collected,
            "github",
            "github:PR_kwDOAbc123:merged",
            EntryStatus.Accepted,
            false,
            false,
            ExportPolicy.TitlesAndKeys,
            "a note");

        var node = JsonNode.Parse(Wire.ToJson(entry))!;
        Assert.Equal("source_ref", node.AsObject().Select(pair => pair.Key).FirstOrDefault(key => key == "source_ref"));
        Assert.Equal("export_policy", node.AsObject().Select(pair => pair.Key).FirstOrDefault(key => key == "export_policy"));

        var back = Wire.FromJson<EntryDto>(Wire.ToJson(entry));
        Assert.Equal(entry.Id, back.Id);
        Assert.Equal(entry.Day, back.Day);
        Assert.Equal(entry.Kind, back.Kind);
        Assert.Equal(entry.Family, back.Family);
        Assert.Equal(entry.Title, back.Title);
        Assert.Equal(entry.OccurredAt, back.OccurredAt);
        Assert.Equal(entry.DurationSeconds, back.DurationSeconds);
        Assert.Equal(entry.Quantity, back.Quantity);
        Assert.Equal(entry.Ticket, back.Ticket);
        Assert.Equal(entry.Links.Count, back.Links.Count);
        Assert.Equal(entry.Links[0].Url, back.Links[0].Url);
        Assert.Equal(entry.Links[0].Title, back.Links[0].Title);
        Assert.Equal(entry.Tags, back.Tags);
        Assert.Equal(entry.Origin, back.Origin);
        Assert.Equal(entry.Source, back.Source);
        Assert.Equal(entry.SourceRef, back.SourceRef);
        Assert.Equal(entry.Status, back.Status);
        Assert.Equal(entry.Backfilled, back.Backfilled);
        Assert.Equal(entry.AfterSeal, back.AfterSeal);
        Assert.Equal(entry.ExportPolicy, back.ExportPolicy);
        Assert.Equal(entry.Note, back.Note);
    }

    [Fact]
    public void TheLastWorkdaysCardTravelsWithItsOwnWords()
    {
        // The core's own answer for a day whose last workday is still open (Contract.dayState's `yesterday`). The words are the
        // logic layer's, not the shell's: a shell that composed its own sentence from the same numbers could say something the
        // Mac does not.
        var json = """
            {"date":"2026-10-30","yesterday":{"date":"2026-10-29","name":"Thursday",
             "line":"Thursday: 4 of 5 planned done, 8 items logged",
             "detail":"1 task is still open. Sealing takes under a minute.","action":"Wrap up Thursday"}}
            """;

        var day = Wire.FromJson<DayStateDto>(json);

        Assert.NotNull(day.Yesterday);
        Assert.Equal(new DateOnly(2026, 10, 29), day.Yesterday!.Date);
        Assert.Equal("Thursday", day.Yesterday.Name);
        Assert.Equal("Thursday: 4 of 5 planned done, 8 items logged", day.Yesterday.Line);
        Assert.Equal("1 task is still open. Sealing takes under a minute.", day.Yesterday.Detail);
        Assert.Equal("Wrap up Thursday", day.Yesterday.Action);
    }

    [Fact]
    public void ADayWithNothingToWrapUpCarriesNoCard()
    {
        // Null is a real answer and the ordinary one: the shell draws no card rather than an empty one, so a null that read as an
        // empty card would put a button with no subject on the page.
        var day = Wire.FromJson<DayStateDto>("""{"date":"2026-10-30","yesterday":null}""");

        Assert.Null(day.Yesterday);
    }

    [Fact]
    public void AnErrorObjectBecomesTheContractsFailure()
    {
        var node = JsonNode.Parse("""
            {"code":-32000,"message":"Your log is busy right now.","data":{"kind":"busy","detail":"lock"}}
            """)!;
        var error = Wire.ToError(node, "day.get");
        Assert.Equal(CadenceErrorKind.Busy, error.Kind);
        Assert.Equal("Your log is busy right now.", error.Message);
        Assert.Equal("lock", error.Detail);
    }

    [Fact]
    public void AnErrorWithNoKindIsOtherRatherThanAGuess()
    {
        var node = JsonNode.Parse("""{"code":-32601,"message":"no such method"}""")!;
        var error = Wire.ToError(node, "day.get");
        Assert.Equal(CadenceErrorKind.Other, error.Kind);
        Assert.Equal("no such method", error.Message);
    }

    [Fact]
    public void TheKindNamesMatchTheStoresSpelling()
    {
        Assert.Equal("newer_schema", Wire.KindName(CadenceErrorKind.NewerSchema));
        Assert.Equal("disk_full", Wire.KindName(CadenceErrorKind.DiskFull));
        Assert.Equal("other", Wire.KindName(CadenceErrorKind.Other));
    }

    [Fact]
    public void TheBandsMedianCrossesTheWire()
    {
        // Written by hand as the bridge writes it (Contract.swift, the band function): the keys are the Swift's own, snake case, and
        // the median is the one this test exists for. The ribbon splits at it, so a shell that lost it would draw a flat band and every
        // picture would stay green - which is why this is a test on the wire rather than only on the drawing.
        const string payload = """
        {
          "history": [
            {"date": "2026-12-01", "items": 6, "usual_low": 4, "usual_median": 6, "usual_high": 9, "inside": true},
            {"date": "2026-12-02", "items": 7, "usual_low": 4, "usual_median": 6, "usual_high": 9, "inside": true}
          ],
          "date": "2026-12-03",
          "today": 7,
          "usual_low": 4,
          "usual_median": 6,
          "usual_high": 9,
          "by_now_low": 3,
          "by_now_high": 7,
          "stale": false,
          "clock": "13:32",
          "name": null,
          "voice": "7 items logged today.",
          "legend": "Usual day: 4 to 9.",
          "table_rows": []
        }
        """;

        var band = Wire.FromJson<TodayBandDto>(payload);

        Assert.Equal(6, band.UsualMedian);
        Assert.All(band.History, point => Assert.Equal(6, point.UsualMedian));
        // The split the drawing reads is the one that arrived rather than a value the view supplied; BandRibbonTests covers what
        // the ribbon does with it, and this covers that it got here.
        Assert.All(band.History, point => Assert.Equal(6, point.UsualMedian));
    }

    [Fact]
    public void ABandWithNoMedianOnTheWireBindsNullRatherThanZero()
    {
        // A field that is absent must not read as a number: zero would be a median at the bottom of the range, which is a wrong split
        // that looks like a split.
        const string payload = """
        {
          "history": [{"date": "2026-12-01", "items": 6, "usual_low": 4, "usual_high": 9, "inside": true}],
          "date": "2026-12-03", "today": 7, "usual_low": 4, "usual_high": 9,
          "by_now_low": 3, "by_now_high": 7, "stale": false, "clock": "13:32", "name": null,
          "voice": "v", "legend": "l", "table_rows": []
        }
        """;

        var band = Wire.FromJson<TodayBandDto>(payload);

        Assert.Null(band.UsualMedian);
        Assert.Null(band.History[0].UsualMedian);
    }

    [Fact]
    public void TheCardsPictureAndItsTableRowsCrossTheWire()
    {
        // The two fields behind UI-TODAY-15 and UI-TODAY-16, in the shape the bridge writes them (Contract.swift, the metric and picture
        // functions). Both are holes of the same kind the band's median was: the harness supplies the DTO itself, so a dropped field
        // would draw a card with no picture or an empty table and every sheet would stay green.
        const string payload = """
        {
          "label": "Delivery reviews",
          "sentence": "You reviewed 3 things today.",
          "value": [{"number": "3", "unit": "reviews"}],
          "comparison": "A usual day is 2 to 4.",
          "table_rows": [["Reviews", "3"], ["Usual", "2 to 4"]],
          "voice": "3 reviews today.",
          "picture": {"kind": "blocks", "family": "review", "count": 3, "share_permille": null, "legend": null}
        }
        """;

        var card = Wire.FromJson<DayMetricDto>(payload);

        Assert.NotNull(card.Picture);
        Assert.Equal(MetricPictureKind.Blocks, card.Picture!.Kind);
        Assert.Equal(Family.Review, card.Picture.Family);
        Assert.Equal(3, card.Picture.Count);
        Assert.Equal(2, card.TableRows.Count);
        Assert.Equal(["Reviews", "3"], card.TableRows[0]);
    }

    [Fact]
    public void ASpanPictureCarriesItsShareAsThousandths()
    {
        // The span crosses as integers because canonical JSON admits no fractions, and the shell divides: a test that pinned the
        // conversion here is what stops a share arriving as 0 because someone sent 0.4 as a float.
        const string payload = """
        {"label": "Day length", "sentence": "s", "value": [], "comparison": "c", "table_rows": [], "voice": "v",
         "picture": {"kind": "span", "family": null, "count": null, "share_permille": 400, "legend": null}}
        """;

        var card = Wire.FromJson<DayMetricDto>(payload);

        Assert.Equal(MetricPictureKind.Span, card.Picture!.Kind);
        Assert.Equal(0.4, card.Picture.Share!.Value, 3);
    }

    [Fact]
    public void ACardWithNoPictureBindsNullRatherThanAnEmptyOne()
    {
        const string payload = """
        {"label": "l", "sentence": "s", "value": [], "comparison": "c", "table_rows": [], "voice": "v", "picture": null}
        """;

        Assert.Null(Wire.FromJson<DayMetricDto>(payload).Picture);
    }

    [Fact]
    public void TheRecapsPlanPercentageCrossesTheWire()
    {
        // The pattern for the value-visible keys, and the worst of them: a percentage that goes missing is a number a person reads as a
        // fact. Written in the bridge's own shape (Contract.swift, the recap writer), asserting the value rather than naming a key.
        const string payload = """
        {
          "kind": "weekly", "range": {"from": "2026-12-14", "to": "2026-12-20"}, "frames": [],
          "name": "Last week", "title": "A steady week", "span": "14 to 20 Dec",
          "plan_percent": 62, "plan_line": "You finished 8 of the 13 you planned.",
          "note": "n", "plain_text": "p", "markdown": "m"
        }
        """;

        var recap = Wire.FromJson<RecapDto>(payload);

        Assert.Equal(62, recap.PlanPercent);
        Assert.Equal("You finished 8 of the 13 you planned.", recap.PlanLine);
    }

    [Fact]
    public void ARecapWithNoPercentageBindsNullRatherThanZero()
    {
        // Zero is a plausible number and a missing one is not: the view draws "-" for null (RecapView.cs:166) and only appends the sign
        // when there is one, so a dropped field is visible as an absence rather than read as nought per cent. This pins the null that
        // makes that possible.
        const string payload = """
        {"kind": "weekly", "range": {"from": "2026-12-14", "to": "2026-12-20"}, "frames": [], "name": "n"}
        """;

        var recap = Wire.FromJson<RecapDto>(payload);

        Assert.Null(recap.PlanPercent);
        Assert.Null(recap.PlanLine);
    }

    [Fact]
    public void TheStoresFolderAndSizeCrossTheWire()
    {
        // The second of the value-visible keys, and the one both audits point at: the log folder and its size in Settings' Data pane, drawn
        // by DataPane as the row "Your log" above a "Back up now" button. A blank path there is a person seeing nothing where a fact should
        // be, so the payload is written the way Contract.swift's storeFacts writes it and the values are asserted, not the keys named.
        const string payload = """
        {
          "folder_display": "C:\\Users\\Lakshan\\AppData\\Roaming\\Cadence",
          "bytes": 48213,
          "backups": [{"path": "C:\\Cadence\\backups\\cadence-2026-12-22.zip", "day": "2026-12-22", "bytes": 91234, "weekly": true}],
          "encrypted_at_rest": true
        }
        """;

        var store = Wire.FromJson<StoreFactsDto>(payload);

        Assert.Equal(@"C:\Users\Lakshan\AppData\Roaming\Cadence", store.FolderDisplay);
        Assert.Equal(48213, store.Bytes);
        Assert.Single(store.Backups);
        Assert.Equal(new DateOnly(2026, 12, 22), store.Backups[0].Day);
        Assert.Equal(91234, store.Backups[0].Bytes);
        Assert.True(store.Backups[0].Weekly);
        Assert.True(store.EncryptedAtRest);
    }

    [Fact]
    public void AStoreWithNoSizeBindsNullRatherThanZeroBytes()
    {
        // Zero bytes is a plausible reading - an empty store - and a missing one is not, so absence has to be null for the pane to say
        // nothing rather than to say "0 bytes".
        const string payload = """
        {"folder_display": "C:\\Cadence", "bytes": null, "backups": [], "encrypted_at_rest": false}
        """;

        var store = Wire.FromJson<StoreFactsDto>(payload);

        Assert.Null(store.Bytes);
        Assert.Empty(store.Backups);
    }

    [Fact]
    public void TheFormingNoteAndItsCountsCrossTheWire()
    {
        // Insights says why it has no trends yet, and how far along it is: the sentence and the two numbers. The sentence is a string a
        // person reads and the numbers are drawn beside it, so a dropped one leaves the page either silent or counting from zero.
        const string payload = """
        {
          "range": {"from": "2026-11-24", "to": "2026-12-23"},
          "chapters": [],
          "forming": true,
          "forming_note": "Trends appear after three weeks, because two points are not a pattern.",
          "forming_workdays": 11,
          "forming_of": 15
        }
        """;

        var page = Wire.FromJson<InsightsDto>(payload);

        Assert.True(page.Forming);
        Assert.Equal("Trends appear after three weeks, because two points are not a pattern.", page.FormingNote);
        Assert.Equal(11, page.FormingWorkdays);
        Assert.Equal(15, page.FormingOf);
    }

    [Fact]
    public void APageThatIsNotFormingCarriesNoNote()
    {
        // The other direction: a page with enough data must not carry a leftover sentence, or Insights explains an absence it does not have.
        const string payload = """
        {"range": {"from": "2026-11-24", "to": "2026-12-23"}, "chapters": [], "forming": false,
         "forming_note": null, "forming_workdays": 0, "forming_of": 15}
        """;

        var page = Wire.FromJson<InsightsDto>(payload);

        Assert.False(page.Forming);
        Assert.Null(page.FormingNote);
        Assert.Equal(0, page.FormingWorkdays);
    }

    [Fact]
    public void ThePrivacyPanesThreeSentencesCrossTheWire()
    {
        // What the app talks to, on the About pane: two sentences and the isolation detail, all measured rather than assumed. A dropped
        // one leaves a privacy claim blank, which is the worst place on the whole surface for a sentence to go missing.
        const string payload = """
        {
          "network_summary": "Cadence talks to GitHub and to this machine, and to nothing else.",
          "approved_sources_network": "Approved sources: GitHub.",
          "isolated": true,
          "isolation_detail": "No other network address was reached in the last seven days.",
          "fonts": "Segoe UI Variable, Cascadia Mono"
        }
        """;

        var facts = Wire.FromJson<PrivacyFactsDto>(payload);

        Assert.Equal("Cadence talks to GitHub and to this machine, and to nothing else.", facts.NetworkSummary);
        Assert.Equal("Approved sources: GitHub.", facts.ApprovedSourcesNetwork);
        Assert.True(facts.Isolated);
        Assert.Equal("No other network address was reached in the last seven days.", facts.IsolationDetail);
    }

    [Fact]
    public void TheThreeShortcutsCrossTheWireAsTheRowsPrintThem()
    {
        // The settings rows print the shortcuts the core holds, so a dropped one shows an empty key beside a shortcut that still works.
        const string payload = """
        {
          "sounds": "subtle", "reminders": [], "collectors": [],
          "tickets": {"prefix": "ACME", "start": 1, "self_initiated": "self"},
          "day_boundary_hour": 4, "day_boundary_minute": 0, "notification_titles": true, "wrap_times": [],
          "hotkey_capture": "Ctrl+Alt+C", "hotkey_quick_note": "Ctrl+Alt+N", "hotkey_discreet": "Ctrl+Alt+D"
        }
        """;

        var config = Wire.FromJson<ConfigDto>(payload);

        Assert.Equal("Ctrl+Alt+C", config.HotkeyCapture);
        Assert.Equal("Ctrl+Alt+N", config.HotkeyQuickNote);
        Assert.Equal("Ctrl+Alt+D", config.HotkeyDiscreet);
    }

    [Fact]
    public void TheUsualRangeAndTheUsualByNowCrossTheWire()
    {
        // The band's own sentence: "Usual day 4 to 9. Usual by 13:32: 3 to 7." Every number in it arrives as a key, and a
        // dropped one draws a range of zero to zero, which reads as a real fact about a person's habits rather than as a
        // fault. The band's own copy - the clock and the legend - is asserted with them, because those are the words that
        // make the numbers mean anything.
        const string rhythm = """
        {"counted_days": 12, "usual_low": 4, "usual_high": 9, "usual_by_now_low": 3, "usual_by_now_high": 7}
        """;
        const string band = """
        {
          "history": [], "date": "2026-10-30", "today": 5,
          "usual_low": 4, "usual_high": 9, "by_now_low": 3, "by_now_high": 7,
          "stale": false, "clock": "13:32", "name": "Friday", "voice": "steady",
          "legend": "Usual day 4 to 9. Usual by 13:32: 3 to 7.", "table_rows": []
        }
        """;

        var range = Wire.FromJson<RhythmDto>(rhythm);
        var drawn = Wire.FromJson<TodayBandDto>(band);

        Assert.Equal(12, range.CountedDays);
        Assert.Equal(4, range.UsualLow);
        Assert.Equal(9, range.UsualHigh);
        Assert.Equal(3, range.UsualByNowLow);
        Assert.Equal(7, range.UsualByNowHigh);

        Assert.Equal(5, drawn.Today);
        Assert.Equal(4, drawn.UsualLow);
        Assert.Equal(9, drawn.UsualHigh);
        Assert.Equal(3, drawn.ByNowLow);
        Assert.Equal(7, drawn.ByNowHigh);
        Assert.Equal("13:32", drawn.Clock);
        Assert.Equal("Usual day 4 to 9. Usual by 13:32: 3 to 7.", drawn.Legend);
    }

    [Fact]
    public void TheProofsCoverageCountsCrossTheWire()
    {
        // The four numbers on Proof's coverage card, each printed beside the sentence that explains it: "356 items" for the
        // titles and links, "48 items" for the notes kept back, "8 items" for the entries reduced to hashes, and "19 sealed
        // workdays" above them. A dropped key draws 0 there, and "0 items" on a proof is not a blank - it is a claim that the
        // file holds nothing, which is the one thing this screen exists to answer truthfully.
        const string payload = """
        {
          "range": {"from": "2026-10-01", "to": "2026-10-30"},
          "entries": 412, "with_titles": 356, "as_digests": 48, "as_hashes": 8,
          "days_sealed": 19, "days_open": 1, "events": 412,
          "sealed_workdays": 19, "counted_workdays": 19, "plan_done": 15, "planned": 19,
          "preview": []
        }
        """;

        var coverage = Wire.FromJson<ProofCoverageDto>(payload);

        Assert.Equal(412, coverage.Entries);
        Assert.Equal(356, coverage.WithTitles);
        Assert.Equal(48, coverage.AsDigests);
        Assert.Equal(8, coverage.AsHashes);
        Assert.Equal(19, coverage.SealedWorkdays);
        Assert.Equal(19, coverage.CountedWorkdays);
        Assert.Equal(15, coverage.PlanDone);
        Assert.Equal(19, coverage.Planned);
    }

    [Fact]
    public void TheDayBoundaryAndTheWrapTimesCrossTheWire()
    {
        // Two keys a person reads as a fact about their own day: the hour the day ends, which Settings' General pane prints as
        // "Day ends at 04:00", and the wrap-up times the Reminders pane lists. Both were written by the core and asserted by
        // nothing, so a rename in Contract.swift would have left "Day ends at 00:00" and an empty reminders list on screen,
        // which is a wrong fact rather than a blank one - the worse of the two, because a blank looks broken and a zero looks true.
        const string payload = """
        {
          "sounds": "subtle", "reminders": [], "collectors": [],
          "tickets": {"prefix": "ACME", "start": 1, "self_initiated": "self"},
          "day_boundary_hour": 4, "day_boundary_minute": 30, "notification_titles": true,
          "wrap_times": ["17:00", "18:30"],
          "hotkey_capture": "c", "hotkey_quick_note": "n", "hotkey_discreet": "d"
        }
        """;

        var config = Wire.FromJson<ConfigDto>(payload);

        Assert.Equal(4, config.DayBoundaryHour);
        Assert.Equal(30, config.DayBoundaryMinute);
        Assert.Equal(["17:00", "18:30"], config.WrapTimes);
    }

    [Fact]
    public void TheTicketRulesAndACollectorsBuiltinCrossTheWire()
    {
        // Two more value-visible strings: the word a ticket class is called by, and the name of the collector a person did not write
        // themselves. Both are printed beside a row a person acts on, and both arrive on payloads the settings panes build from the harness.
        const string payload = """
        {
          "sounds": "subtle",
          "reminders": [],
          "collectors": [
            {"name": "GitHub", "enabled": true, "builtin": "github", "command": [], "env": {}, "every_minutes": 15, "at": []}
          ],
          "tickets": {"pattern": "ACME-(\\d+)", "self_initiated": "Self-initiated", "title_window": 30},
          "day_boundary_hour": 4, "day_boundary_minute": 0, "notification_titles": true, "wrap_times": [],
          "hotkey_capture": "c", "hotkey_quick_note": "n", "hotkey_discreet": "d"
        }
        """;

        var config = Wire.FromJson<ConfigDto>(payload);

        Assert.Equal("Self-initiated", config.Tickets.SelfInitiated);
        Assert.Equal(30, config.Tickets.TitleWindow);
        Assert.Single(config.Collectors);
        Assert.Equal("github", config.Collectors[0].Builtin);
        Assert.Equal(15, config.Collectors[0].EveryMinutes);
    }

    [Fact]
    public void ACollectorWrittenByHandHasNoBuiltinRatherThanAnEmptyOne()
    {
        // Absence, not an empty string: a collector a person wrote is not a builtin with no name, and the pane says which it is.
        const string payload = """
        {"name": "Mine", "enabled": true, "builtin": null, "command": ["mine.sh"], "env": {"A": "1"}, "every_minutes": null, "at": []}
        """;

        var collector = Wire.FromJson<CollectorConfigDto>(payload);

        Assert.Null(collector.Builtin);
        Assert.Null(collector.EveryMinutes);
        Assert.Equal("1", collector.Env["A"]);
    }

    [Fact]
    public void ARecapsCopyableTextCrossesTheWire()
    {
        // The two fields a recap is copied as: the plain text and the markdown. A dropped one copies nothing where a recap was, which is
        // the kind of absence a person only notices after pasting.
        const string payload = """
        {"kind": "weekly", "range": {"from": "2026-12-14", "to": "2026-12-20"}, "frames": [],
         "plain_text": "A steady week. 8 of 13 planned.", "markdown": "**A steady week.** 8 of 13 planned."}
        """;

        var recap = Wire.FromJson<RecapDto>(payload);

        Assert.Equal("A steady week. 8 of 13 planned.", recap.PlainText);
        Assert.Equal("**A steady week.** 8 of 13 planned.", recap.Markdown);
    }

    [Fact]
    public void AnEntryVersionsActorCrossesTheWire()
    {
        // The last of the value-visible keys: the actor on an entry's history line, which the Log's detail prints as "v2 . Person . Mon 22
        // Dec 14:10". A dropped actor leaves the line saying a version changed without saying who changed it.
        const string payload = """
        [
          {"entry_id": "e1", "version": 1, "at": "2026-12-22T14:10:00+05:30", "actor": "Person"},
          {"entry_id": "e1", "version": 2, "at": "2026-12-22T15:02:00+05:30", "actor": "Cadence"}
        ]
        """;

        var versions = Wire.FromJson<IReadOnlyList<EntryVersionDto>>(payload);

        Assert.Equal(2, versions.Count);
        Assert.Equal("Person", versions[0].Actor);
        Assert.Equal("Cadence", versions[1].Actor);
        Assert.Equal(2, versions[1].Version);
    }
}
