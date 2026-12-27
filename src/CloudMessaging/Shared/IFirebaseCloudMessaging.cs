using Plugin.Firebase.CloudMessaging.EventArgs;

namespace Plugin.Firebase.CloudMessaging
{
    /// <summary>
    /// Firebase Cloud Messaging delivers messages to app instances registered by token or Firebase Installation ID.
    /// </summary>
    public interface IFirebaseCloudMessaging : IDisposable
    {
        /// <summary>
        /// On Android, checks Google Play services and raises <see cref="TokenChanged"/> with the current token in token mode.
        /// On iOS, requests notification authorization and returns before the user answers.
        /// </summary>
        /// <remarks>
        /// <see cref="Error"/> reports unavailable Google Play services or a denied iOS authorization.
        /// The notification permission is not checked on Android.
        /// </remarks>
        Task CheckIfValidAsync();

        /// <summary>
        /// Call it when the token was refreshed.
        /// </summary>
        /// <remarks>
        /// Does nothing when installation ID registration is enabled, so <see cref="TokenChanged"/> is not raised.
        /// Use <see cref="RegisterAsync"/> and <see cref="RegistrationReceived"/> in that mode.
        /// </remarks>
        /// <returns></returns>
        Task OnTokenRefreshAsync();

        /// <summary>
        /// Asynchronously gets the default FCM registration token. This creates a Firebase Installations ID, if one does not exist,
        /// and sends information about the application and the device to the Firebase backend. A network connection is required for
        /// the method to succeed.
        /// </summary>
        /// <remarks>
        /// For apps using registration tokens. When installation ID registration is enabled, use <see cref="RegisterAsync"/> instead.
        /// On iOS, only a cached token can be returned until the APNs token is set. After that, the native SDK can fetch the token
        /// again even when one is cached, which fails without a network connection. A failure on iOS faults the returned task with a
        /// <see cref="Core.Exceptions.FirebaseException"/>, whose inner exception carries the native error if the native fetch failed.
        /// </remarks>
        Task<string> GetTokenAsync();

        /// <summary>
        /// Registers the app instance with FCM using its Firebase Installation ID. Requires opting into
        /// installation ID registration in the app's Android manifest or iOS Info.plist.
        /// </summary>
        /// <remarks>Subscribe to <see cref="RegistrationReceived"/> before calling this method to receive the registered ID.</remarks>
        Task RegisterAsync();

        /// <summary>
        /// Unregisters the app instance's Firebase Installation ID from FCM. Requires opting into
        /// installation ID registration in the app's Android manifest or iOS Info.plist.
        /// </summary>
        /// <remarks>
        /// Subscribe to <see cref="UnregistrationReceived"/> before calling this method to receive the unregistered ID.
        /// Firebase can register it again when auto-initialization is enabled.
        /// </remarks>
        Task UnregisterAsync();

        /// <summary>
        /// Asynchronously subscribes to a topic. This uses the default FCM registration token to identify the app instance and periodically
        /// sends data to the Firebase backend.
        /// </summary>
        /// <param name="topic">The name of the topic, for example, @“sports”.</param>
        Task SubscribeToTopicAsync(string topic);

        /// <summary>
        /// Asynchronously unsubscribe from a topic. This uses a FCM Token to identify the app instance and periodically sends data to the
        /// Firebase backend.
        /// </summary>
        /// <param name="topic">The name of the topic, for example @“sports”.</param>
        Task UnsubscribeFromTopicAsync(string topic);

        /// <summary>
        /// Call it when a fcm notification was received.
        /// </summary>
        /// <param name="fcmNotification">The received fcm notification.</param>
        void OnNotificationReceived(FCMNotification fcmNotification);

        /// <summary>
        /// Gets invoked when the fcm registration token has changed.
        /// </summary>
        /// <remarks>
        /// Not raised when installation ID registration is enabled. Use <see cref="RegistrationReceived"/> in that mode.
        /// </remarks>
        event EventHandler<FCMTokenChangedEventArgs> TokenChanged;

        /// <summary>
        /// Raised when Firebase reports a successful installation ID registration, including registrations from auto-initialization.
        /// </summary>
        event EventHandler<FCMRegistrationReceivedEventArgs> RegistrationReceived;

        /// <summary>
        /// Raised when Firebase reports that an installation ID was unregistered from FCM.
        /// </summary>
        event EventHandler<FCMUnregistrationReceivedEventArgs> UnregistrationReceived;

        /// <summary>
        /// Raised when a notification was received. On Android this includes data-only messages.
        /// On iOS it is raised only for notifications presented in the foreground.
        /// </summary>
        /// <remarks>
        /// To raise it for a silent push on iOS, call <c>OnNotificationReceived(userInfo.ToFCMNotification())</c> from the app
        /// delegate. Forward only payloads without <c>aps.alert</c>, or the event can be raised twice in the foreground.
        /// </remarks>
        event EventHandler<FCMNotificationReceivedEventArgs> NotificationReceived;

        /// <summary>
        /// Gets invoked when a received fcm notification was tapped by the user.
        /// </summary>
        /// <remarks>
        /// On iOS, <see cref="FCMNotification.Data"/> carries the native response's action identifier under the
        /// <c>ActionIdentifier</c> key, including for a tap kept until the first subscriber is added.
        /// </remarks>
        event EventHandler<FCMNotificationTappedEventArgs> NotificationTapped;

        /// <summary>
        /// Gets invoked when something went wrong during the validity check.
        /// </summary>
        event EventHandler<FCMErrorEventArgs> Error;
    }
}