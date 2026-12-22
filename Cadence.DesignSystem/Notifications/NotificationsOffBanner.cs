namespace Cadence.DesignSystem.Notifications;

/// <summary>
/// "Notifications are off for Cadence" (the Mac's <c>NotificationsOffBanner</c>, Window/IssueBanner.swift): said at the top of
/// the window, where a person looks for a reminder that did not arrive, rather than only in Settings where they would have to
/// already suspect it.
///
/// The Mac's second line names its menu-bar mark; this build has a tray icon, so the line names that instead. The buttons are
/// the Mac's two: one that opens the system's notification settings, and one that puts the notice away for this launch. It is
/// not persisted, as on the Mac: reminders being off is worth saying again next time, because the next time is another day
/// whose wrap-up may not reach anyone.
/// </summary>
public static class NotificationsOffBanner
{
    public const string Summary = "Notifications are off for Cadence.";

    public const string Detail = "The tray icon still shows when a wrap-up is due.";

    /// <summary>The button that opens the system's own notification settings.</summary>
    public const string OpenSettings = "Open Windows settings";

    /// <summary>The button that puts the notice away for this launch.</summary>
    public const string NotNow = "Not now";

    /// <summary>
    /// Whether the notice belongs at the top of the window. Only when the app asked and the answer was that the system will not
    /// deliver: a capability the app never read is not evidence that notifications are off, so nothing is claimed.
    /// </summary>
    public static bool ShouldShow(NotificationCapability? capability) =>
        capability is { SystemAllowsToasts: false };

    /// <summary>What the notice says about this machine, in the words the reminder surface itself would use.</summary>
    public static string Explain(NotificationCapability capability)
    {
        ArgumentNullException.ThrowIfNull(capability);
        return NotificationDelivery.Choose(capability) == NotificationMechanism.Balloon
            ? "Windows will not deliver notifications for Cadence, so reminders arrive as tray balloons without their buttons."
            : Detail;
    }
}
