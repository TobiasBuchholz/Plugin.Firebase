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
        /// Returns <see langword="true"/> on Android and iOS and <see langword="false"/> in the portable build.
        /// Safe to read before Firebase initialization. Reading this property does not create the service.
        /// </summary>
#if IOS || ANDROID
        public static bool IsSupported => true;
#else
        public static bool IsSupported => false;
#endif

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
        /// Dispose of everything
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