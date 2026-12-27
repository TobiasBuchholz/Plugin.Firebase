using Firebase.AppCheck;
using Foundation;

namespace Plugin.Firebase.AppCheck;

/// <summary>
/// iOS implementation of the Firebase AppCheck service.
/// </summary>
public sealed class FirebaseAppCheckImplementation : IFirebaseAppCheck
{
    /// <summary>
    /// Configures the Firebase AppCheck service with the specified options.
    /// </summary>
    /// <remarks>
    /// Sets the native provider factory right away. The native SDK reads it when Firebase configures an app, so call
    /// this before <c>CrossFirebase.Initialize()</c> or the native <c>App.Configure()</c>. Firebase documents that a
    /// factory set after that does not take effect.
    /// </remarks>
    /// <param name="options">The AppCheck configuration options.</param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <c>null</c>.</exception>
    /// <exception cref="NotSupportedException"><paramref name="options"/> selects a provider iOS does not support.</exception>
    public void Configure(AppCheckOptions options)
    {
        if(options == null) {
            throw new ArgumentNullException(nameof(options));
        }

        if(options.Provider is not (AppCheckProviderType.Disabled or AppCheckProviderType.Debug
            or AppCheckProviderType.DeviceCheck or AppCheckProviderType.AppAttest)) {
            throw new NotSupportedException($"AppCheck provider '{options.Provider}' is not supported on iOS.");
        }

        SetProviderFactory(options.Provider);
    }

    // Disabled clears the factory. FirebaseAppCheck installs a DeviceCheck factory as the native default when it is
    // linked, and DeviceCheck produces placeholder tokens where it fails (simulators), which Auth and Functions then
    // attach to requests and the backend rejects ("The supplied auth credential is malformed or has expired"). With no
    // factory, FIRAppCheck.initWithApp: returns nil, so no App Check tokens are attached.
    private static void SetProviderFactory(AppCheckProviderType provider)
    {
        var factory = CreateProviderFactory(provider);

        Console.WriteLine($"Plugin.Firebase AppCheck: installing provider '{provider}' (iOS).");
        global::Firebase.AppCheck.AppCheck.SetAppCheckProviderFactory(factory);
    }

    // Internal so an integration test can check a factory without configuring another Firebase app.
    internal static IAppCheckProviderFactory? CreateProviderFactory(AppCheckProviderType provider) =>
        provider switch {
            AppCheckProviderType.Disabled => null,
            AppCheckProviderType.Debug => new AppCheckDebugProviderFactory(),
            AppCheckProviderType.DeviceCheck => new DeviceCheckProviderFactory(),
            AppCheckProviderType.AppAttest => new AppAttestProviderFactory(),
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Configure() validates the provider.")
        };

    /// <summary>
    /// Gets a Firebase AppCheck token, optionally forcing a refresh.
    /// </summary>
    /// <param name="forceRefresh">Whether to force a refresh of the token.</param>
    /// <returns>A task that resolves to the AppCheck token string.</returns>
    public Task<string> GetTokenAsync(bool forceRefresh = false)
    {
        var taskCompletionSource = new TaskCompletionSource<string>();

        global::Firebase.AppCheck.AppCheck.SharedInstance.TokenForcingRefresh(forceRefresh, (token, error) => {
            if(error != null) {
                taskCompletionSource.TrySetException(new NSErrorException(error));
                return;
            }

            var rawToken = token?.Token;
            if(string.IsNullOrWhiteSpace(rawToken)) {
                taskCompletionSource.TrySetException(new InvalidOperationException("Firebase AppCheck returned an empty iOS token."));
                return;
            }

            taskCompletionSource.TrySetResult(rawToken);
        });

        return taskCompletionSource.Task;
    }

    /// <summary>
    /// Disposes the AppCheck implementation and cleans up resources.
    /// </summary>
    /// <remarks>
    /// The configured provider is kept, because it applies to the default Firebase app rather than to this instance.
    /// </remarks>
    public void Dispose()
    {
        // The native factory set by Configure() stays in place, so the next app configuration still reads it, as on
        // Android. Before Firebase is initialized, configuring AppCheckOptions.Disabled clears it.
    }
}