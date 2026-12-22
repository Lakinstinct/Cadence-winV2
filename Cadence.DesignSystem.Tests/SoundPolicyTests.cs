using Cadence.Contracts;
using Cadence.DesignSystem.Sound;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The six sounds and which level plays them, pinned against the core's own table. These numbers are the Mac's: nine
/// decibels under Full for Subtle, and nothing at Off.
/// </summary>
public sealed class SoundPolicyTests
{
    [Fact]
    public void ThereAreSixInTheSpecsOrderWithTheSpecsNames()
    {
        Assert.Equal(
            ["day.start", "capture.saved", "plan.committed", "ring.closed", "streak.milestone", "agent.logged"],
            SoundPolicy.All.Select(SoundPolicy.FileStem));
    }

    [Fact]
    public void OffPlaysNothingAtAll()
    {
        foreach (var sound in SoundPolicy.All)
        {
            Assert.Null(SoundPolicy.Volume(sound, new SoundSettings(SoundLevel.Off, AgentLogged: true)));
        }
    }

    [Fact]
    public void SubtleIsNineDecibelsUnderFull()
    {
        Assert.Equal(0.35f, SoundPolicy.Volume(CadenceSound.RingClosed, new SoundSettings(SoundLevel.Subtle)));
        Assert.Equal(1.0f, SoundPolicy.Volume(CadenceSound.RingClosed, new SoundSettings(SoundLevel.Full)));
    }

    [Fact]
    public void TheAgentSoundIsTheOneThatNeedsItsOwnSwitch()
    {
        var quiet = new SoundSettings(SoundLevel.Full, AgentLogged: false);
        Assert.Null(SoundPolicy.Volume(CadenceSound.AgentLogged, quiet));
        Assert.Equal(1.0f, SoundPolicy.Volume(CadenceSound.AgentLogged, quiet with { AgentLogged = true }));

        // The switch only governs its own sound: the other five play on the level alone.
        foreach (var sound in SoundPolicy.All.Where(s => s != CadenceSound.AgentLogged))
        {
            Assert.NotNull(SoundPolicy.Volume(sound, quiet));
        }
    }

    [Fact]
    public void EverySoundHasItsOwnFileStem()
    {
        Assert.Equal(SoundPolicy.All.Count, SoundPolicy.All.Select(SoundPolicy.FileStem).Distinct().Count());
    }
}
