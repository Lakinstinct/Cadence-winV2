using Cadence.DesignSystem.Inbox;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>The two keys under the inbox's title field, both directions, because the sentence under it promises both.</summary>
public sealed class InlineTitleTests
{
    [Fact]
    public void ReturnSavesTheTitleAsTyped()
    {
        Assert.Equal(TitleKeyAction.Save, InlineTitle.For(escape: false, enter: true, text: "Ship the retry budget", editing: true));
        Assert.Equal("Ship the retry budget", InlineTitle.Clean("  Ship the retry budget  "));
    }

    [Fact]
    public void EscapeLeavesTheTitleAsItWas()
    {
        Assert.Equal(TitleKeyAction.Cancel, InlineTitle.For(escape: true, enter: false, text: "anything at all", editing: true));
        Assert.Equal(TitleKeyAction.Cancel, InlineTitle.For(escape: true, enter: false, text: "", editing: true));
    }

    [Fact]
    public void AnEmptyTitleIsNotSavedAndTheFieldStaysOpen()
    {
        Assert.Equal(TitleKeyAction.None, InlineTitle.For(escape: false, enter: true, text: "   ", editing: true));
        Assert.Equal(TitleKeyAction.None, InlineTitle.For(escape: false, enter: true, text: null, editing: true));
    }

    [Fact]
    public void ReturnWithNothingBeingEditedDoesNothing()
    {
        Assert.Equal(TitleKeyAction.None, InlineTitle.For(escape: false, enter: true, text: "a title", editing: false));
    }

    [Fact]
    public void AnyOtherKeyDoesNothing()
    {
        Assert.Equal(TitleKeyAction.None, InlineTitle.For(escape: false, enter: false, text: "a title", editing: true));
    }
}
