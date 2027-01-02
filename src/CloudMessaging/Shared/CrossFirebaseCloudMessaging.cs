namespace Plugin.Firebase.CloudMessaging
{
    /// <summary>
    /// Cross-platform entry point for Firebase Cloud Messaging.
    /// </summary>
    public sealed class CrossFirebaseCloudMessaging
    {
        private static Lazy<IFirebaseCloudMessaging> _implementation =
            new Lazy<IFirebaseCloudMessaging>(CreateInstance, LazyThreadSafetyMode.PublicationOnly);

        private static IFirebaseCloudMessaging CreateInstance()
        {
#if IOS || ANDROID
            return new FirebaseCloudMessagingImplementation();
#else
#pragma warning disable IDE0022 // Use expression body for methods
            return null;
#pragma warning restore IDE0022 // Use expression body for methods
#endif
        }

        /// <summary>
        /// Gets if the plugin is supported on the current platform.
        /// </summary>
        public static bool IsSupported => _implementation.Value != null;

        /// <summary>
        /// Current plugin implementation to use
        /// </summary>
        public static IFirebaseCloudMessaging Current {
            get {
                var ret = _implementation.Value;
                if(ret == null) {
                    throw NotImplementedInReferenceAssembly();
                }
                return ret;
            }
        }

        private static Exception NotImplementedInReferenceAssembly() =>
            new NotImplementedException(
                "This functionality is not implemented in the portable version of this assembly. You should reference the NuGet package from your main application project in order to reference the platform-specific implementation."
            );

        /// <summary>
        /// Disposes the cached wrapper. The next access to <see cref="Current"/> creates a new one.
        /// State held only by the wrapper is lost. Native Firebase services continue running.
        /// Subscribe to events on the new wrapper. On iOS call <c>FirebaseCloudMessagingImplementation.Initialize()</c>
        /// again to attach the notification center and Messaging delegates. Requesting an APNs token alone
        /// does not restore notification or token events.
        /// </summary>
        public static void Dispose()
        {
            if(_implementation != null && _implementation.IsValueCreated) {
                _implementation.Value.Dispose();
                _implementation = new Lazy<IFirebaseCloudMessaging>(
                    CreateInstance,
                    LazyThreadSafetyMode.PublicationOnly
                );
            }
        }
    }
}