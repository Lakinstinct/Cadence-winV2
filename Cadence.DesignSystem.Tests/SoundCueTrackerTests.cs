using Cadence.Contracts;
using Cadence.DesignSystem.Sound;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The two cues nobody presses: the day starting and an agent logging work. Both are moments, so both are tested for the
/// thing that makes them worth a sound - that they happen once, at the moment, and not again for what was already there.
/// </summary>
public sealed class SoundCueTrackerTests
{
    private static readonly DateOnly Day = new(2026, 12, 22);

    [Fact]
    public void TheFirstLookIsAStartingPointAndNotAMoment()
    {
        var tracker = new SoundCueTracker();
        Assert.Empty(tracker.Heard(State(started: true, entries: [Agent("a")])));
    }

    [Fact]
    public void TheDayStartingIsHeardOnce()
    {
        var tracker = new SoundCueTracker();
        tracker.Heard(State(started: false));

        Assert.Equal([CadenceSound.DayStart], tracker.Heard(State(started: true)));
        Assert.Empty(tracker.Heard(State(started: true)));
    }

    [Fact]
    public void ADayThatWasAlreadyStartedWhenTheAppOpenedIsNotAMoment()
    {
        var tracker = new SoundCueTracker();
        tracker.Heard(State(started: false));
        // A different day, already started: the morning happened without the app, so there is nothing to mark.
        Assert.Empty(tracker.Heard(State(started: true, day: Day.AddDays(1))));
    }

    [Fact]
    public void AnAgentLoggingWorkIsHeardOnceAndOnlyForANewEntry()
    {
        var tracker = new SoundCueTracker();
        tracker.Heard(State(started: true, entries: [Agent("a")]));

        Assert.Equal([CadenceSound.AgentLogged], tracker.Heard(State(started: true, entries: [Agent("a"), Agent("b")])));
        Assert.Empty(tracker.Heard(State(started: true, entries: [Agent("a"), Agent("b")])));
    }

    [Fact]
    public void ANewEntryFromAPersonIsNotTheAgentsSound()
    {
        var tracker = new SoundCueTracker();
        tracker.Heard(State(started: true, entries: [Agent("a")]));

        Assert.Empty(tracker.Heard(State(started: true, entries: [Agent("a"), Person("c")])));
    }

    [Fact]
    public void ADayStartingAndAnAgentLoggingAreBothHeardInThatOrder()
    {
        var tracker = new SoundCueTracker();
        tracker.Heard(State(started: false, entries: [Agent("a")]));

        Assert.Equal(
            [CadenceSound.DayStart, CadenceSound.AgentLogged],
            tracker.Heard(State(started: true, entries: [Agent("a"), Agent("b")])));
    }

    [Fact]
    public void NoDayIsNoCue()
    {
        Assert.Empty(new SoundCueTracker().Heard(null));
    }

    private static DayStateDto State(bool started, DateOnly? day = null, IReadOnlyList<EntryDto>? entries = null) =>
        new(
            day ?? Day,
            DayKind.Workday,
            null,
            null,
            started ? new DateTimeOffset(2026, 12, 22, 9, 12, 0, TimeSpan.FromHours(5.5)) : null,
            null,
            [],
            new DayRingDto(0, 0, 0, 0, []),
            null,
            new DayStoryDto(DayState.Planned, "butter", "Planned", "A sentence.", "A voice."),
            new DayContextDto(entries ?? [], [], null, null, [], null, null, null, 0));

    private static EntryDto Agent(string id) => Entry(id, Origin.Agent);

    private static EntryDto Person(string id) => Entry(id, Origin.Collected);

    private static EntryDto Entry(string id, Origin origin) =>
        new(
            id,
            Day,
            EntryKind.WorkDone,
            Family.Delivery,
            $"Entry {id}",
            null,
            null,
            1,
            null,
            [],
            [],
            origin,
            "claude-code",
            null,
            EntryStatus.Accepted,
            false,
            false,
            ExportPolicy.TitlesAndKeys);
}
