using Cadence.DesignSystem.Privacy;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Discreet mode's four rules, each one a line of the Mac's own code at b720f22: <c>TodayInput.title</c> (word "Task"),
/// <c>LogContent.shownTitle</c> (word "Item"), <c>LinkTarget.name</c> and <c>.help</c>, and the Tempo condition in
/// <c>SettingsRows</c> ("Tempo shows only when it is on and discreet mode is off").
/// </summary>
public sealed class DiscreetTests
{
    private static readonly Discreet On = new(true);

    [Fact]
    public void A_task_on_the_plan_is_its_place_not_its_words() =>
        Assert.Equal("Task 1", On.Title("Ship the retry budget for the capture path", 0, "Task"));

    [Fact]
    public void An_entry_in_the_log_is_its_place_not_its_words() =>
        Assert.Equal("Item 3", On.Title("Merged the retry budget", 2));

    [Fact]
    public void A_link_is_its_place_and_its_address_is_nowhere()
    {
        Assert.Equal("Link 1", On.LinkName("PR #88", "https://example.invalid/pr/88", 0));
        Assert.Null(On.Address("https://example.invalid/pr/88"));
    }

    [Fact]
    public void A_ticket_key_is_hidden() => Assert.Null(On.Ticket("CAD-1234"));

    [Fact]
    public void Tempo_is_not_drawn_even_when_it_is_switched_on()
    {
        Assert.False(On.Tempo(switchedOn: true));
        Assert.True(Discreet.Off.Tempo(switchedOn: true));
        Assert.False(Discreet.Off.Tempo(switchedOn: false));
    }

    [Fact]
    public void Off_changes_nothing_it_is_given()
    {
        Assert.Equal("Ship it", Discreet.Off.Title("Ship it", 4, "Task"));
        Assert.Equal("PR #88", Discreet.Off.LinkName("PR #88", "https://example.invalid/pr/88", 0));
        Assert.Equal("https://example.invalid/pr/88", Discreet.Off.LinkName(null, "https://example.invalid/pr/88", 0));
        Assert.Equal("https://example.invalid/pr/88", Discreet.Off.Address("https://example.invalid/pr/88"));
        Assert.Equal("CAD-1234", Discreet.Off.Ticket("CAD-1234"));
    }
}
