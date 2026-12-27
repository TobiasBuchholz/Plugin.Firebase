using Plugin.Firebase.CloudMessaging.EventArgs;

namespace Plugin.Firebase.CloudMessaging.Internal;

/// <summary>
/// Holds the <c>NotificationTapped</c> subscribers and the tap that arrived before the first one was added.
/// </summary>
/// <remarks>
/// The choice between raising a tap and keeping it is made under the same lock as adding and removing
/// subscribers, so a tap that arrives while the first subscriber is being added reaches that subscriber
/// instead of staying kept. Subscribers are called outside the lock.
/// </remarks>
internal sealed class NotificationTapRelay
{
    private readonly object _gate = new();
    private EventHandler<FCMNotificationTappedEventArgs> _handlers;
    private FCMNotification _keptNotification;

    /// <summary>
    /// Adds a subscriber and raises the kept tap, if there is one, to it.
    /// </summary>
    /// <param name="sender">The sender to raise the kept tap with.</param>
    /// <param name="handler">The subscriber to add.</param>
    public void Add(object sender, EventHandler<FCMNotificationTappedEventArgs> handler)
    {
        EventHandler<FCMNotificationTappedEventArgs> handlers;
        FCMNotification keptNotification = null;
        lock(_gate) {
            _handlers += handler;
            handlers = _handlers;
            if(handlers != null) {
                // taken before it is raised, so it is raised at most once even if a subscriber throws
                keptNotification = _keptNotification;
                _keptNotification = null;
            }
        }

        if(keptNotification != null) {
            handlers.Invoke(sender, new FCMNotificationTappedEventArgs(keptNotification));
        }
    }

    /// <summary>
    /// Removes a subscriber.
    /// </summary>
    /// <param name="handler">The subscriber to remove.</param>
    public void Remove(EventHandler<FCMNotificationTappedEventArgs> handler)
    {
        lock(_gate) {
            _handlers -= handler;
        }
    }

    /// <summary>
    /// Raises a tap to the current subscribers, or keeps it for the first subscriber when there are none.
    /// </summary>
    /// <param name="sender">The sender to raise the tap with.</param>
    /// <param name="notification">The tapped notification.</param>
    public void Raise(object sender, FCMNotification notification)
    {
        EventHandler<FCMNotificationTappedEventArgs> handlers;
        lock(_gate) {
            handlers = _handlers;
            if(handlers == null) {
                _keptNotification = notification;
                return;
            }
        }

        handlers.Invoke(sender, new FCMNotificationTappedEventArgs(notification));
    }
}
