namespace Plugin.Firebase.AppCheck;

/// <summary>
/// Cross-platform Firebase AppCheck service.
/// </summary>
public sealed class CrossFirebaseAppCheck
{
    private static Lazy<IFirebaseAppCheck?> _implementation = new Lazy<IFirebaseAppCheck?>(CreateInstance, LazyThreadSafetyMode.PublicationOnly);

    private static IFirebaseAppCheck? CreateInstance()
    {
#if IOS || ANDROID
        return new FirebaseAppCheckImplementation();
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
    public static IFirebaseAppCheck Current {
        get {
            var ret = _implementation.Value;
            if(ret == null) {
                throw NotImplementedInReferenceAssembly();
            }
            return ret;
        }
    }

    private static Exception NotImplementedInReferenceAssembly() =>
        new NotImplementedException("This functionality is not implemented in the portable version of this assembly. You should reference the NuGet package from your main application project in order to reference the platform-specific implementation.");

    /// <summary>
    /// Dispose of everything 
    /// </summary>
    /// <remarks>
    /// The configured provider is kept, because it belongs to the default Firebase app rather than to the current
    /// instance. On Android, an installed provider factory cannot be removed. On iOS, a provider configured before
    /// initialization is still installed by the next <c>CrossFirebase.Initialize()</c>. To drop a provider before the
    /// first <c>CrossFirebase.Initialize()</c>, configure <see cref="AppCheckOptions.Disabled"/> instead.
    /// </remarks>
    public static void Dispose()
    {
        if(_implementation != null && _implementation.IsValueCreated) {
            _implementation.Value?.Dispose();
            _implementation = new Lazy<IFirebaseAppCheck?>(CreateInstance, LazyThreadSafetyMode.PublicationOnly);
        }
    }
}