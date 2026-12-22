using Cadence.Contracts;

namespace Cadence.DesignSystem.Sound;

/// <summary>
/// The two cues that mark something the store reports rather than a button being pressed: the day starting, and an agent
/// logging work (the Mac's <c>SoundCues</c>). Each plays once per moment, and never for what was already there when the app
/// opened - a person coming back to a day that started this morning does not want the morning's sound again.
///
/// Pure: it reads the day it is given, says which sounds that moment earns, and remembers what it saw. Nothing here plays
/// anything, so the rule can be tested without audio.
/// </summary>
public sealed class SoundCueTracker
{
    private DateOnly? _day;
    private bool _started;
    private HashSet<string>? _agentEntries;

    /// <summary>
    /// The cues <paramref name="state"/> earns, in the order they are played. The first day it sees only establishes what was
    /// already there; an agent entry is recognised by its id, so an entry that was there before is not new.
    /// </summary>
    public IReadOnlyList<CadenceSound> Heard(DayStateDto? state)
    {
        if (state is null) return [];

        var cues = new List<CadenceSound>();
        var started = state.StartedAt is not null;

        // The day starting: the same day, not started before, started now. A day that was already started when the app
        // opened is not a moment this can witness, so it earns nothing.
        if (_day == state.Date && !_started && started) cues.Add(CadenceSound.DayStart);

        var agents = new HashSet<string>(
            state.Context?.Entries.Where(entry => entry.Origin == Origin.Agent).Select(entry => entry.Id) ?? [],
            StringComparer.Ordinal);
        if (_agentEntries is { } known && agents.Except(known).Any()) cues.Add(CadenceSound.AgentLogged);

        _day = state.Date;
        _started = started;
        _agentEntries = agents;
        return cues;
    }
}
