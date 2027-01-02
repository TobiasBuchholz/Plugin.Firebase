namespace Plugin.Firebase.RemoteConfig;

/// <summary>
/// Cross-platform entry point for Firebase Remote Config.
/// </summary>
public sealed class CrossFirebaseRemoteConfig
{
    private static Lazy<IFirebaseRemoteConfig?> _implementation = new Lazy<IFirebaseRemoteConfig?>(
        CreateInstance,
        LazyThreadSafetyMode.PublicationOnly
    );

    private static IFirebaseRemoteConfig? CreateInstance()
    {
#if IOS || ANDROID
        return new FirebaseRemoteConfigImplementation();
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
    public static IFirebaseRemoteConfig Current {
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
    /// Existing listeners remain registered. Dispose each listener registration separately.
    /// </summary>
    public static void Dispose()
    {
        if(_implementation != null && _implementation.IsValueCreated) {
            _implementation.Value?.Dispose();
            _implementation = new Lazy<IFirebaseRemoteConfig?>(
                CreateInstance,
                LazyThreadSafetyMode.PublicationOnly
            );
        }
    }
}