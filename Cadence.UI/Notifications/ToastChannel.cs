using Cadence.Contracts;
using Cadence.DesignSystem.Notifications;
using Cadence.Platform;
using Microsoft.Windows.AppNotifications;

namespace Cadence.UI.Notifications;

/// <summary>
/// What this machine can do about reminders, asked rather than assumed.
///
/// An unpackaged app has no identity of its own, so Windows will only show its notifications when a Start-menu shortcut
/// carries the app's user model id and the notification platform has registered it. Both can be missing - a build run from a
/// folder, a machine where the shortcut was deleted, a policy that turns notifications off - and when they are, a toast is
/// not delivered and nothing says so. That is the failure this class exists to make impossible: the app asks at startup, keeps
/// the answer, and the Settings row where notifications are controlled says what will actually happen.
/// </summary>
public sealed class ToastChannel
{
    private ToastChannel(NotificationCapability capability, string? detail)
    {
        Capability = capability;
        Detail = detail;
    }

    /// <summary>What this machine can do, as it answered at startup.</summary>
    public NotificationCapability Capability { get; }

    /// <summary>The platform's own words when registration failed, for the log. Null when it did not fail.</summary>
    public string? Detail { get; }

    /// <summary>
    /// Asks the notification platform. Registration is the honest check for the shortcut: the platform refuses to register an
    /// unpackaged app whose shortcut is missing or carries the wrong id, so a successful registration is evidence that the
    /// identity is right, not a guess that it might be.
    ///
    /// Nothing here throws. A machine that cannot show notifications is a fact the app reports, not a reason to fail startup.
    /// </summary>
    public static ToastChannel Probe()
    {
        var shortcut = ShortcutExists();
        var registered = false;
        string? detail = null;

        try
        {
            AppNotificationManager.Default.Register();
            registered = true;
        }
        catch (Exception failure)
        {
            // The platform's refusal is the only evidence of what is wrong, so it is kept rather than swallowed.
            detail = $"{failure.GetType().Name}: {failure.Message}";
        }

        var allowed = false;
        if (registered)
        {
            try
            {
                allowed = AppNotificationManager.Default.Setting == AppNotificationSetting.Enabled;
            }
            catch (Exception failure)
            {
                detail ??= $"{failure.GetType().Name}: {failure.Message}";
            }
        }

        return new ToastChannel(new NotificationCapability(shortcut, registered, allowed), detail);
    }

    /// <summary>The line the log carries at startup, so a machine that cannot show reminders says why.</summary>
    public string Describe()
    {
        var mechanism = NotificationDelivery.Choose(Capability);
        var line = $"notifications: {mechanism} - {NotificationDelivery.Explain(Capability)}";
        return Detail is null ? line : $"{line} ({Detail})";
    }

    /// <summary>
    /// Whether a Start-menu shortcut for this app exists at all. A weaker check than registration - it does not read the id
    /// the shortcut carries - so it is used only to say which of the two things is missing when registration fails.
    /// </summary>
    public static bool ShortcutExists()
    {
        try
        {
            var programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            if (string.IsNullOrEmpty(programs)) return false;
            return File.Exists(Path.Combine(programs, AppIdentity.DisplayName + ".lnk"));
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }
}
