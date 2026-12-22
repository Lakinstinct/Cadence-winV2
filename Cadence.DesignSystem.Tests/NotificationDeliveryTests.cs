using Cadence.DesignSystem.Notifications;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Which mechanism a reminder uses, and what the app says about it. The rule that matters: a toast only when all three of its
/// conditions hold, and never a silent fallback - a machine without toasts says so in words.
/// </summary>
public sealed class NotificationDeliveryTests
{
    private static NotificationCapability Ready => new(ShortcutRegistered: true, ToastRegistered: true, SystemAllowsToasts: true);

    [Fact]
    public void AllThreeConditionsGiveAToastWithButtons()
    {
        Assert.Equal(NotificationMechanism.Toast, NotificationDelivery.Choose(Ready));
        Assert.True(NotificationDelivery.CarriesButtons(NotificationMechanism.Toast));
    }

    [Fact]
    public void WithoutTheShortcutItFallsBackToABalloonAndSaysWhy()
    {
        var noShortcut = Ready with { ShortcutRegistered = false };
        Assert.Equal(NotificationMechanism.Balloon, NotificationDelivery.Choose(noShortcut));
        Assert.False(NotificationDelivery.CarriesButtons(NotificationMechanism.Balloon));

        var words = NotificationDelivery.Explain(noShortcut);
        Assert.Contains("tray balloons", words, StringComparison.Ordinal);
        Assert.Contains("buttons are unavailable", words, StringComparison.Ordinal);
        Assert.Contains("Start-menu shortcut", words, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutTheRegistrationItFallsBackAndSaysThat()
    {
        var unregistered = Ready with { ToastRegistered = false };
        Assert.Equal(NotificationMechanism.Balloon, NotificationDelivery.Choose(unregistered));
        Assert.Contains("could not register", NotificationDelivery.Because(unregistered), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenTheSystemHasNotificationsOffItFallsBackAndNamesTheSetting()
    {
        var off = Ready with { SystemAllowsToasts = false };
        Assert.Equal(NotificationMechanism.Balloon, NotificationDelivery.Choose(off));
        Assert.Contains("turned off for Cadence in Windows settings", NotificationDelivery.Because(off), StringComparison.Ordinal);
    }

    [Fact]
    public void NoBalloonEitherMeansNothingAndTheAppSaysSoRatherThanPretending()
    {
        var nothing = new NotificationCapability(false, false, false, BalloonAvailable: false);
        Assert.Equal(NotificationMechanism.None, NotificationDelivery.Choose(nothing));

        var words = NotificationDelivery.Explain(nothing);
        Assert.Contains("cannot be shown", words, StringComparison.Ordinal);
        Assert.Contains("will not pretend", words, StringComparison.Ordinal);
    }

    [Fact]
    public void TheToastSentencePromisesTheThreeButtons()
    {
        var words = NotificationDelivery.Explain(Ready);
        Assert.Contains("Plan now", words, StringComparison.Ordinal);
        Assert.Contains("In 30 min", words, StringComparison.Ordinal);
        Assert.Contains("Skip today", words, StringComparison.Ordinal);
    }

    [Fact]
    public void TheHandoverNamesWhatARealMachineHasToProve()
    {
        Assert.True(NotificationDelivery.ProofOnARealMachine.Count >= 4);
        Assert.Contains(NotificationDelivery.ProofOnARealMachine, line => line.Contains("Start-menu shortcut", StringComparison.Ordinal));
        Assert.Contains(NotificationDelivery.ProofOnARealMachine, line => line.Contains("Action Center", StringComparison.Ordinal));
    }
}
