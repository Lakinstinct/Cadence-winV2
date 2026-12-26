using Cadence.Platform;
using Xunit;

namespace Cadence.Tests;

/// <summary>
/// F-098's rules, ported from windows-shell/src/update_check.rs and tested the way that port tested them: the tag's meaning, which release
/// counts, when a check is due, and what an unreadable preference file means. No network, no release, no clock.
/// </summary>
public sealed class UpdateCheckTests
{
    [Theory]
    [InlineData("v1.2.3", 1, 2, 3)]
    [InlineData("1.2.3", 1, 2, 3)]
    [InlineData("0.1", 0, 1, 0)]
    [InlineData("2.0.0-rc1", 2, 0, 0)]
    [InlineData("  v3 ", 3, 0, 0)]
    public void ATagIsAThreePartVersion(string tag, int major, int minor, int patch) =>
        Assert.Equal(new ReleaseVersion(major, minor, patch), UpdateCheck.ParseVersion(tag));

    [Theory]
    [InlineData("nightly")]
    [InlineData("1.2.3.4")]
    [InlineData("v")]
    [InlineData("")]
    [InlineData(null)]
    public void ATagWithNoVersionInItIsNotAVersion(string? tag) => Assert.Null(UpdateCheck.ParseVersion(tag));

    [Theory]
    [InlineData("0.1.0", "v0.1.1", true)]
    [InlineData("0.9.0", "v0.10.0", true)]
    [InlineData("0.1.0", "v0.1.0", false)]
    [InlineData("0.2.0", "v0.1.9", false)]
    [InlineData("0.1.0", "garbage", false)]
    [InlineData("garbage", "v9.9.9", false)]
    public void OnlyAStrictlyNewerTagIsAnUpdate(string current, string tag, bool newer) =>
        Assert.Equal(newer, UpdateCheck.IsNewer(current, tag));

    private const string Good =
        """{"tag_name":"v0.2.0","html_url":"https://github.com/Lakinstinct/Cadence-winV2/releases/tag/v0.2.0","draft":false,"prerelease":false}""";

    [Fact]
    public void APublishedReleaseOfThisAppIsRead() =>
        Assert.Equal(
            new UpdateRelease("v0.2.0", "https://github.com/Lakinstinct/Cadence-winV2/releases/tag/v0.2.0"),
            UpdateCheck.ParseRelease(Good));

    [Theory]
    [InlineData("\"prerelease\":false", "\"prerelease\":true")]
    [InlineData("\"draft\":false", "\"draft\":true")]
    [InlineData("github.com/Lakinstinct/Cadence-winV2", "evil.example/x")]
    public void ADraftAPreReleaseOrSomebodyElsesPageIsNothing(string from, string to) =>
        Assert.Null(UpdateCheck.ParseRelease(Good.Replace(from, to, StringComparison.Ordinal)));

    [Theory]
    [InlineData("""{"message":"Not Found"}""")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("")]
    [InlineData(null)]
    public void AnythingElseIsNothing(string? body) => Assert.Null(UpdateCheck.ParseRelease(body));

    [Fact]
    public void AReleaseWithNoVersionInItsTagIsNothing() =>
        Assert.Null(UpdateCheck.ParseRelease(Good.Replace("v0.2.0", "nightly", StringComparison.Ordinal)));

    [Fact]
    public void OffNeverChecksAndOnChecksOnceADay()
    {
        Assert.False(UpdateCheck.Due(UpdatePreferences.Off, 10_000_000));
        var on = new UpdatePreferences(true, 1_000);
        Assert.False(UpdateCheck.Due(on, 1_000 + UpdateCheck.DaySeconds - 1));
        Assert.True(UpdateCheck.Due(on, 1_000 + UpdateCheck.DaySeconds));
        // A fresh opt-in has never checked, so it is due at once rather than a day later. The clock is a real epoch second here, because
        // that is what the app records: the rule is a subtraction, so a test with a tiny number would be asking a different question.
        Assert.True(UpdateCheck.Due(new UpdatePreferences(true, 0), 1_700_000_000));
    }

    [Fact]
    public void APreferenceFileThatIsMissingOrUnreadableMeansOff()
    {
        var folder = Path.Combine(Path.GetTempPath(), "cadence-update-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var path = Path.Combine(folder, "update-check.json");
            Assert.Equal(UpdatePreferences.Off, UpdateCheck.Load(path));

            File.WriteAllText(path, "{ not json");
            Assert.Equal(UpdatePreferences.Off, UpdateCheck.Load(path));

            Assert.True(UpdateCheck.Save(path, new UpdatePreferences(true, 1_700_000_000)));
            Assert.Equal(new UpdatePreferences(true, 1_700_000_000), UpdateCheck.Load(path));

            Assert.True(UpdateCheck.Save(path, UpdatePreferences.Off));
            Assert.Equal(UpdatePreferences.Off, UpdateCheck.Load(path));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void TheFeedIsThisAppsOwnRepository()
    {
        // A feed that pointed anywhere else would be a request this app should never make, so the constant is pinned rather than trusted.
        Assert.Equal("https://api.github.com/repos/Lakinstinct/Cadence-winV2/releases/latest", UpdateCheck.FeedUrl);
        Assert.StartsWith(UpdateCheck.PagePrefix, "https://github.com/Lakinstinct/Cadence-winV2/releases/tag/v0.2.0", StringComparison.Ordinal);
    }
}
