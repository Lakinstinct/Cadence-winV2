using Cadence.DesignSystem.Notifications;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The notice at the top of the window when Windows will not deliver reminders (the Mac's <c>NotificationsOffBanner</c>).
/// </summary>
public sealed class NotificationsOffBannerTests
{
    private static NotificationCapability Machine(
        bool systemAllowsToasts, bool toastRegistered = true, bool shortcut = true, bool balloon = true) =>
        new(ShortcutRegistered: shortcut, ToastRegistered: toastRegistered, SystemAllowsToasts: systemAllowsToasts, BalloonAvailable: balloon);

    [Fact]
    public void TheNoticeAppearsOnlyWhenTheSystemSaidItWillNotDeliver()
    {
        Assert.True(NotificationsOffBanner.ShouldShow(Machine(systemAllowsToasts: false)));
        Assert.False(NotificationsOffBanner.ShouldShow(Machine(systemAllowsToasts: true)));
        // The app never asked, so it has nothing to say rather than a guess.
        Assert.False(NotificationsOffBanner.ShouldShow(null));
    }

    [Fact]
    public void AShortcutThatIsMissingIsNotTheSameThingAsNotificationsBeingOff()
    {
        // No shortcut means the installer did not finish, which Settings explains; it does not mean the person turned
        // notifications off, so the window does not tell them they did.
        Assert.False(NotificationsOffBanner.ShouldShow(Machine(systemAllowsToasts: true, shortcut: false)));
    }

    [Fact]
    public void TheWordsAreTheMacsWithTheTrayIconInPlaceOfItsMenuBarMark()
    {
        Assert.Equal("Notifications are off for Cadence.", NotificationsOffBanner.Summary);
        Assert.Equal("The tray icon still shows when a wrap-up is due.", NotificationsOffBanner.Detail);
        Assert.Equal("Open Windows settings", NotificationsOffBanner.OpenSettings);
        Assert.Equal("Not now", NotificationsOffBanner.NotNow);
    }

    [Fact]
    public void WhileBalloonsStillWorkTheNoticeSaysWhatWillArriveInstead()
    {
        // The core's rule is that anything short of a toast falls back to a balloon, so the notice must not claim silence
        // when something will still arrive.
        const string balloon =
            "Windows will not deliver notifications for Cadence, so reminders arrive as tray balloons without their buttons.";

        Assert.Equal(balloon, NotificationsOffBanner.Explain(Machine(systemAllowsToasts: false, toastRegistered: false)));
        Assert.Equal(balloon, NotificationsOffBanner.Explain(Machine(systemAllowsToasts: false, toastRegistered: true)));
    }

    [Fact]
    public void WithNoBalloonEitherTheNoticeIsTheMacsOwnLine()
    {
        // Nothing can be delivered at all: the Mac's line, and the tray icon is all that is left to say.
        Assert.Equal(
            NotificationsOffBanner.Detail,
            NotificationsOffBanner.Explain(Machine(systemAllowsToasts: false, balloon: false)));
    }
}
