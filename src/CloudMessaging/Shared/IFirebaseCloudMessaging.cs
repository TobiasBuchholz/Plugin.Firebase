using Plugin.Firebase.CloudMessaging.EventArgs;

namespace Plugin.Firebase.CloudMessaging
{
    /// <summary>
    /// Firebase Cloud Messaging delivers messages to app instances registered by token or Firebase Installation ID.
    /// </summary>
    public interface IFirebaseCloudMessaging : IDisposable
    {
        /// <summary>
        /// Checks Google Play services on Android and can refresh the token in token mode.
        /// On iOS, starts the authorization request without waiting for the result.
        /// Check notification permission separately on both platforms.
        /// </summary>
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
        /// Auto-initialization can register it again. Manage user associations on your backend separately.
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
        /// Raised by the Android service for messages it receives, including data-only messages,
        /// and automatically on iOS only for foreground presentation.
        /// </summary>
        /// <remarks>
        /// For silent iOS pushes, enable the <c>remote-notification</c> background mode and handle
        /// <c>DidReceiveRemoteNotification</c> in the app delegate. Call the fetch completion handler
        /// exactly once. To forward a silent push, call <c>OnNotificationReceived(userInfo.ToFCMNotification())</c>
        /// only when <c>aps.alert</c> is absent to avoid duplicate foreground events. The converter
        /// preserves silent payload data in this version. Cloud Messaging 4.0.1 returned an empty notification.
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