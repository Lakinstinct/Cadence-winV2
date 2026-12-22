using Cadence.Contracts;

namespace Cadence.DesignSystem.Notifications;

/// <summary>How a reminder actually reaches a person on this machine.</summary>
public enum NotificationMechanism
{
    /// <summary>A real Windows notification: it carries the category's buttons and a tap can be routed.</summary>
    Toast,
    /// <summary>A tray balloon: a title and a body, no buttons. The fallback, never the choice.</summary>
    Balloon,
    /// <summary>Nothing can be delivered, and the app says so rather than pretending.</summary>
    None,
}

/// <summary>
/// What this machine can actually do, as the app finds it at startup. Every member is a fact something else answered - the
/// installer's shortcut, the notification platform's registration, the system's own setting - never an assumption.
/// </summary>
public sealed record NotificationCapability(
    bool ShortcutRegistered,
    bool ToastRegistered,
    bool SystemAllowsToasts,
    bool BalloonAvailable = true);

/// <summary>
/// Which mechanism a reminder uses, and what to say about it. The rule is deliberately narrow: a toast only when all three of
/// its conditions hold, because a toast that cannot be delivered is worse than a balloon that can - it looks like the app is
/// working and nothing arrives.
///
/// The fallback is never silent. Whatever is chosen, the Settings row says which it is and, when the buttons are missing,
/// why, so a person on a machine where toasts cannot work is told that rather than left to notice the buttons are gone.
/// </summary>
public static class NotificationDelivery
{
    /// <summary>The mechanism to use. A toast needs the shortcut, the registration and the system's permission.</summary>
    public static NotificationMechanism Choose(NotificationCapability capability)
    {
        ArgumentNullException.ThrowIfNull(capability);
        if (capability.ShortcutRegistered && capability.ToastRegistered && capability.SystemAllowsToasts) return NotificationMechanism.Toast;
        return capability.BalloonAvailable ? NotificationMechanism.Balloon : NotificationMechanism.None;
    }

    /// <summary>Whether a reminder shown this way carries the category's buttons.</summary>
    public static bool CarriesButtons(NotificationMechanism mechanism) => mechanism == NotificationMechanism.Toast;

    /// <summary>
    /// The plain-words sentence for the Settings row where notifications are controlled. It names what will happen and, when
    /// something is missing, what is missing - the shortcut, the registration, or the system's permission.
    /// </summary>
    public static string Explain(NotificationCapability capability)
    {
        ArgumentNullException.ThrowIfNull(capability);
        return Choose(capability) switch
        {
            NotificationMechanism.Toast =>
                "Reminders arrive as Windows notifications, with their buttons: Plan now, In 30 min and Skip today.",
            NotificationMechanism.Balloon =>
                "Reminders arrive as tray balloons on this machine, so their buttons are unavailable: a balloon carries the "
                + $"words only. {Because(capability)}",
            _ =>
                "Reminders cannot be shown on this machine, so Cadence will not pretend to send them. "
                + "The panel still opens from the tray and the shortcuts.",
        };
    }

    /// <summary>Why a toast cannot be delivered, in the order a person can act on.</summary>
    public static string Because(NotificationCapability capability)
    {
        ArgumentNullException.ThrowIfNull(capability);
        if (!capability.ShortcutRegistered)
        {
            return "Cadence has no Start-menu shortcut on this machine, which Windows needs before it will show an app's "
                + "notifications. Reinstalling Cadence creates it.";
        }
        if (!capability.ToastRegistered)
        {
            return "Cadence could not register for Windows notifications on this machine.";
        }
        if (!capability.SystemAllowsToasts)
        {
            return "Notifications are turned off for Cadence in Windows settings, Privacy and security, Notifications.";
        }
        return "";
    }

    /// <summary>
    /// What a machine has to prove before its reminders are trusted, in the order a person would check them. This is the
    /// handover note for a change no run here can prove.
    /// </summary>
    public static IReadOnlyList<string> ProofOnARealMachine { get; } =
    [
        "Install with the current installer and confirm a Start-menu shortcut exists for Cadence.",
        "Open Settings, Reminders: the row must say reminders arrive as Windows notifications, not as tray balloons.",
        "Wait for a plan prompt, or seal a day to earn a wrap-up: the notification must appear in the Action Center with its buttons.",
        "Press Plan now and confirm the plan sheet opens for that day.",
        "Press In 30 min and confirm one notification comes back half an hour later, replacing the earlier one rather than adding.",
        "Turn Cadence's notifications off in Windows settings, reopen Settings, Reminders: the row must say notifications are off, and the app must not claim to send them.",
    ];
}
