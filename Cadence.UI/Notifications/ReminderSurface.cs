using Cadence.Contracts;
using Cadence.DesignSystem.Notifications;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace Cadence.UI.Notifications;

/// <summary>
/// The reminders themselves: what the core planned, shown the way this machine can show it.
///
/// A toast carries the notification's own words and its category's buttons, and every button and the tap carry the category,
/// the day and the action as arguments, so a reply can be routed without guessing which notification it came from. A machine
/// that cannot show toasts gets one balloon per reminder, with the same words and no buttons - the difference is visible in
/// Settings, where the Reminders row says which of the two is in use.
///
/// The plan is the core's; this class never decides that a reminder is due. It only adds what is missing and takes away what
/// the core no longer wants, by the identifier the core gave each notification.
/// </summary>
public sealed class ReminderSurface
{
    /// <summary>The group every Cadence notification belongs to, so they can be found and cleared together.</summary>
    public const string Group = "cadence";

    private readonly ToastChannel _channel;
    private readonly Action<string> _log;
    private readonly HashSet<string> _shown = new(StringComparer.Ordinal);

    public ReminderSurface(ToastChannel channel, Action<string> log)
    {
        _channel = channel ?? throw new ArgumentNullException(nameof(channel));
        _log = log ?? throw new ArgumentNullException(nameof(log));

        if (NotificationDelivery.CarriesButtons(NotificationDelivery.Choose(channel.Capability)))
        {
            // One handler for the app's life: a notification that was shown yesterday still has to route when it is pressed.
            AppNotificationManager.Default.NotificationInvoked += OnInvoked;
        }
    }

    /// <summary>A notification was tapped or a button was pressed, and the reply says what to open or put off.</summary>
    public event Action<NotificationReply>? Replied;

    /// <summary>A reminder that has to be shown without buttons, because this machine cannot show a toast.</summary>
    public event Action<string, string>? BalloonRequested;

    /// <summary>What the app has on screen, by identifier, so a caller can say how many reminders are pending.</summary>
    public IReadOnlyCollection<string> Shown => _shown;

    /// <summary>
    /// Makes the notifications on screen match the plan. New ones are shown, ones the plan no longer contains are removed, and
    /// the rest are left alone so a reminder does not blink every time the plan is read.
    /// </summary>
    public async Task SyncAsync(IReadOnlyList<PlannedNotificationDto> scheduled)
    {
        ArgumentNullException.ThrowIfNull(scheduled);
        var wanted = scheduled.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);

        if (NotificationDelivery.CarriesButtons(NotificationDelivery.Choose(_channel.Capability)))
        {
            foreach (var item in scheduled.Where(item => !_shown.Contains(item.Id)))
            {
                try
                {
                    AppNotificationManager.Default.Show(Build(item));
                }
                catch (Exception failure)
                {
                    // A toast the platform refuses is a fact worth the log; it must not stop the next reminder.
                    _log($"the reminder {item.Id} could not be shown: {failure.GetType().Name}: {failure.Message}");
                }
            }

            foreach (var gone in _shown.Where(id => !wanted.Contains(id)).ToList())
            {
                try
                {
                    await AppNotificationManager.Default.RemoveByTagAsync(gone);
                }
                catch (Exception failure)
                {
                    _log($"the reminder {gone} could not be removed: {failure.GetType().Name}: {failure.Message}");
                }
            }
        }
        else
        {
            foreach (var item in scheduled.Where(item => !_shown.Contains(item.Id)))
            {
                BalloonRequested?.Invoke(item.Title, item.Body);
            }
        }

        _shown.Clear();
        foreach (var id in wanted) _shown.Add(id);
    }

    /// <summary>
    /// The toast for one planned notification: its words, its category's buttons, and the arguments that make a reply
    /// routable. The arguments are the category's identifier, the day, and - on a button - the action's.
    /// </summary>
    public AppNotification Build(PlannedNotificationDto item)
    {
        ArgumentNullException.ThrowIfNull(item);

        // The arguments come from the reply plan rather than being spelled here, so the words a toast carries and the words a
        // reply is routed by are one list: ReminderArgumentsTests presses every button and checks the press comes back as the
        // action that was pressed.
        var builder = new AppNotificationBuilder();
        foreach (var pair in NotificationReplyPlan.Arguments(item.Category, item.Day)) builder.AddArgument(pair.Key, pair.Value);
        builder.AddText(item.Title).AddText(item.Body);

        foreach (var action in item.Actions)
        {
            var button = new AppNotificationButton(NotificationReplyPlan.TitleOf(action));
            foreach (var pair in NotificationReplyPlan.ButtonArguments(action)) button.AddArgument(pair.Key, pair.Value);
            builder.AddButton(button);
        }

        var notification = builder.BuildNotification();
        notification.Tag = item.Id;
        notification.Group = Group;
        return notification;
    }

    /// <summary>Forgets everything and clears the notifications this app put on screen.</summary>
    public async Task ClearAsync()
    {
        if (NotificationDelivery.CarriesButtons(NotificationDelivery.Choose(_channel.Capability)))
        {
            try
            {
                await AppNotificationManager.Default.RemoveAllAsync();
            }
            catch (Exception failure)
            {
                _log($"the reminders could not be cleared: {failure.GetType().Name}: {failure.Message}");
            }
        }
        _shown.Clear();
    }

    /// <summary>
    /// What a press means, from the arguments the notification carried. Unknown arguments do nothing: a notification from an
    /// older build must not open a sheet for a day it does not know.
    /// </summary>
    public void Receive(IReadOnlyDictionary<string, string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        if (NotificationReplyPlan.ReplyFromArguments(arguments) is { } reply) Replied?.Invoke(reply);
    }

    private void OnInvoked(AppNotificationManager sender, AppNotificationActivatedEventArgs args)
    {
        // The platform's own dictionary: the arguments this app put on the notification, plus nothing it can forge.
        var arguments = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in args.Arguments) arguments[pair.Key] = pair.Value;
        Receive(arguments);
    }

}
