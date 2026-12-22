namespace Cadence.DesignSystem.Sound;

/// <summary>
/// The six sounds (docs/SPEC.md section 5.6). The name is the file's stem in the app's Sounds folder, and the name the
/// spec table uses; the same six the core's <c>SoundPolicy</c> lists, so the two halves cannot drift apart on which sound
/// is which.
/// </summary>
public enum CadenceSound
{
    DayStart,
    CaptureSaved,
    PlanCommitted,
    RingClosed,
    StreakMilestone,
    AgentLogged,
}

/// <summary>
/// What a person chose: the <c>sounds</c> level from <c>config.json</c>, and the separate switch for the sound an agent
/// makes when it logs work, which is off until asked.
/// </summary>
public sealed record SoundSettings(Contracts.SoundLevel Level = Contracts.SoundLevel.Subtle, bool AgentLogged = false);

/// <summary>
/// Which sounds play at which level, as pure logic with no player behind it. The files are normalised near -18 LUFS, so
/// Full plays them as they are and Subtle plays them 9 dB under.
/// </summary>
public static class SoundPolicy
{
    /// <summary>Nine decibels under Full, the Mac's own number.</summary>
    public const float SubtleVolume = 0.35f;

    public const float FullVolume = 1.0f;

    /// <summary>The volume to play <paramref name="sound"/> at, or null when it stays silent.</summary>
    public static float? Volume(CadenceSound sound, SoundSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (sound == CadenceSound.AgentLogged && !settings.AgentLogged) return null;
        return settings.Level switch
        {
            Contracts.SoundLevel.Off => null,
            Contracts.SoundLevel.Subtle => SubtleVolume,
            Contracts.SoundLevel.Full => FullVolume,
            _ => null,
        };
    }

    /// <summary>The file's stem: <c>ring.closed</c> for <see cref="CadenceSound.RingClosed"/>.</summary>
    public static string FileStem(CadenceSound sound) => sound switch
    {
        CadenceSound.DayStart => "day.start",
        CadenceSound.CaptureSaved => "capture.saved",
        CadenceSound.PlanCommitted => "plan.committed",
        CadenceSound.RingClosed => "ring.closed",
        CadenceSound.StreakMilestone => "streak.milestone",
        CadenceSound.AgentLogged => "agent.logged",
        _ => throw new ArgumentOutOfRangeException(nameof(sound)),
    };

    /// <summary>The six, in the spec table's order.</summary>
    public static IReadOnlyList<CadenceSound> All { get; } =
    [
        CadenceSound.DayStart,
        CadenceSound.CaptureSaved,
        CadenceSound.PlanCommitted,
        CadenceSound.RingClosed,
        CadenceSound.StreakMilestone,
        CadenceSound.AgentLogged,
    ];
}
