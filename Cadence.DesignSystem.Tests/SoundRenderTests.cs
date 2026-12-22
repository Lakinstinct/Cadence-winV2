using Cadence.DesignSystem.Sound;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The sounds are computed, not sampled, so they can be checked: the length, the level they are normalised to, that two
/// renders are the same bytes, and that the files the app ships are the ones this code produces.
/// </summary>
public sealed class SoundRenderTests
{
    public static TheoryData<CadenceSound> EverySound => new(SoundPolicy.All);

    [Theory]
    [MemberData(nameof(EverySound))]
    public void EverySoundIsUnderSevenHundredMilliseconds(CadenceSound sound)
    {
        var frames = SoundRender.Pcm(sound).Length;
        Assert.InRange(frames, 1, SoundRender.MaxFrames);
    }

    [Theory]
    [MemberData(nameof(EverySound))]
    public void TwoRendersAreTheSameBytes(CadenceSound sound)
    {
        Assert.Equal(SoundRender.Wav(sound), SoundRender.Wav(sound));
    }

    [Theory]
    [MemberData(nameof(EverySound))]
    public void TheLevelIsMinusEighteenOrThePeakIsAtTheCeiling(CadenceSound sound)
    {
        var pcm = SoundRender.Pcm(sound);
        var peak = pcm.Max(Math.Abs) / 32768.0;
        var loudness = SoundRender.Loudness(pcm.Select(sample => sample / 32768.0).ToArray());

        // Normalised to -18 LUFS, or held at -1 dBFS if that would have taken the peak over it. One or the other, never
        // neither: a file quietly under both is a file nobody can hear.
        var atTarget = Math.Abs(loudness - (-18.0)) < 0.75;
        var atCeiling = peak > 0.85;
        Assert.True(atTarget || atCeiling, $"{sound}: {loudness:F2} LUFS, peak {peak:F3}");
        Assert.True(peak <= 0.9, $"{sound}: peak {peak:F3} is over the ceiling");
    }

    [Theory]
    [MemberData(nameof(EverySound))]
    public void TheShippedFileIsTheOneThisCodeRenders(CadenceSound sound)
    {
        var path = Path.Combine(Assets(), SoundPolicy.FileStem(sound) + ".wav");
        Assert.True(File.Exists(path), $"{path} is missing; run dotnet run --project tools/make-sounds");
        Assert.Equal(SoundRender.Pcm(sound), SoundRender.ReadPcm(File.ReadAllBytes(path)));
    }

    [Fact]
    public void TheSixAreAllDifferent()
    {
        var distinct = SoundPolicy.All.Select(sound => Convert.ToBase64String(SoundRender.Wav(sound))).Distinct().Count();
        Assert.Equal(SoundPolicy.All.Count, distinct);
    }

    /// <summary>The app's Sounds folder, found by walking up from the test binary to the repository root.</summary>
    private static string Assets()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null)
        {
            var candidate = Path.Combine(folder.FullName, "Cadence.App", "Assets", "Sounds");
            if (Directory.Exists(candidate)) return candidate;
            folder = folder.Parent;
        }
        throw new DirectoryNotFoundException(
            $"No Cadence.App/Assets/Sounds above {AppContext.BaseDirectory}. The sounds are shipped files, so a build without them has nothing to play.");
    }
}
