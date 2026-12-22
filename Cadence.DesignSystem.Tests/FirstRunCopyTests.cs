using Cadence.Contracts;
using Cadence.DesignSystem.FirstRun;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The words, pinned: every step has a headline and a body, the button says what it does at the end, and the encryption
/// sentence never claims more than the machine said.
/// </summary>
public sealed class FirstRunCopyTests
{
    public static TheoryData<FirstRunStep> EveryStep => new(FirstRunFlow.Steps);

    [Theory]
    [MemberData(nameof(EveryStep))]
    public void EveryStepSaysSomething(FirstRunStep step)
    {
        Assert.False(string.IsNullOrWhiteSpace(FirstRunCopy.Headline(step)));
        Assert.False(string.IsNullOrWhiteSpace(FirstRunCopy.Body(step)));
        Assert.False(string.IsNullOrWhiteSpace(FirstRunCopy.PrimaryTitle(step)));
    }

    [Fact]
    public void TheLastStepFinishesAndTheFirstStarts()
    {
        Assert.Equal("Get started", FirstRunCopy.PrimaryTitle(FirstRunStep.Welcome));
        Assert.Equal("Finish", FirstRunCopy.PrimaryTitle(FirstRunStep.Permissions));
        Assert.Equal("Continue", FirstRunCopy.PrimaryTitle(FirstRunStep.YourData));
        Assert.Equal("Continue", FirstRunCopy.PrimaryTitle(FirstRunStep.GitHub));
    }

    [Fact]
    public void OnlyTheTwoStepsWithCommandsHaveAHint()
    {
        Assert.NotEqual("", FirstRunCopy.Hint(FirstRunStep.ClaudeCode));
        Assert.NotEqual("", FirstRunCopy.Hint(FirstRunStep.History));
        Assert.Equal("", FirstRunCopy.Hint(FirstRunStep.Welcome));
        Assert.Equal("", FirstRunCopy.Hint(FirstRunStep.YourData));
        Assert.Equal("", FirstRunCopy.Hint(FirstRunStep.GitHub));
        Assert.Equal("", FirstRunCopy.Hint(FirstRunStep.Permissions));
    }

    [Fact]
    public void TheEncryptionSentenceFollowsTheMachineAndNeverOverclaims()
    {
        Assert.Contains("is on", FirstRunCopy.Encryption(DiskEncryptionState.On));
        Assert.True(FirstRunCopy.EncryptionIsGood(DiskEncryptionState.On));

        Assert.Contains("not encrypted", FirstRunCopy.Encryption(DiskEncryptionState.Off));
        Assert.False(FirstRunCopy.EncryptionIsGood(DiskEncryptionState.Off));

        var unknown = FirstRunCopy.Encryption(DiskEncryptionState.Unknown);
        Assert.Contains("could not read", unknown);
        Assert.DoesNotContain("is on", unknown);
        Assert.False(FirstRunCopy.EncryptionIsGood(DiskEncryptionState.Unknown));
    }

    [Fact]
    public void TheCopySaysThisPcRatherThanThisMac()
    {
        foreach (var step in FirstRunFlow.Steps)
        {
            Assert.DoesNotContain("Mac", FirstRunCopy.Headline(step));
            Assert.DoesNotContain("Mac", FirstRunCopy.Body(step));
        }
    }
}

/// <summary>
/// The permissions step's heading and paragraph count what is on the screen. This changed on 22 December, deliberately: the
/// heading was the Mac's "Two small permissions." while Windows offers one, so the sheet promised two and showed one.
/// </summary>
public sealed class FirstRunPermissionsTests
{
    [Fact]
    public void TheHeadingCountsThePermissionsThisSideOffers()
    {
        Assert.Equal(1, FirstRunCopy.PermissionsOnThisSide);
        Assert.Equal("One small permission.", FirstRunCopy.Headline(FirstRunStep.Permissions));
        Assert.Equal("One small permission.", FirstRunCopy.PermissionsHeadline(1));
    }

    [Fact]
    public void TheMacsWordsComeBackWhenThereAreTwo()
    {
        Assert.Equal("2 small permissions.", FirstRunCopy.PermissionsHeadline(2));
        Assert.Equal("Both are optional, and you can change them in Settings.", FirstRunCopy.PermissionsBody(2));
    }

    [Fact]
    public void TheParagraphIsSingularWhenThereIsOne()
    {
        Assert.Equal("It is optional, and you can change it in Settings.", FirstRunCopy.PermissionsBody(1));
    }
}
