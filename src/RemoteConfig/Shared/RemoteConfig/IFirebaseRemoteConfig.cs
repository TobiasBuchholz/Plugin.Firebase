using Plugin.Firebase.Core.Exceptions;

namespace Plugin.Firebase.RemoteConfig;

/// <summary>
/// Firebase Remote Config class. It can be created and used to fetch, activate and read config results and set default config results.
/// </summary>
/// <remarks>
/// Every Java exception (Android) that the native Remote Config SDK throws or reports from these calls, and every
/// <c>NSError</c> (iOS) that <see cref="EnsureInitializedAsync"/>, <see cref="FetchAsync"/>,
/// <see cref="FetchAndActivateAsync"/> and the update listener report, surfaces as a
/// <see cref="CrossPlatformFirebaseRemoteConfigException"/> that keeps the native exception as
/// <see cref="Exception.InnerException"/> and passes the native error code through. Managed exceptions propagate unchanged.
/// </remarks>
public interface IFirebaseRemoteConfig : IDisposable
{
    /// <summary>
    /// Ensures initialization is complete and clients can begin querying for Remote Config values.
    /// </summary>
    Task EnsureInitializedAsync();

    /// <summary>
    /// Config settings are custom settings.
    /// </summary>
    /// <param name="configSettings">Config settings are custom settings.</param>
    /// <returns></returns>
    Task SetRemoteConfigSettingsAsync(RemoteConfigSettings configSettings);

    /// <summary>
    /// Sets config defaults for parameter keys and values in the default namespace config.
    /// </summary>
    /// <param name="defaults">A dictionary of key value pairs representing the default values.</param>
    Task SetDefaultsAsync(IDictionary<string, object> defaults);

    /// <summary>
    /// Sets config defaults for parameter keys and values in the default namespace config.
    /// </summary>
    /// <param name="defaults">Tuples of key value pairs representing the default values.</param>
    Task SetDefaultsAsync(params (string, object)[] defaults);

    /// <summary>
    /// Fetches Remote Config data and if successful, activates fetched data.
    /// </summary>
    Task FetchAndActivateAsync();

    /// <summary>
    /// Fetches Remote Config data and sets a duration that specifies how long config data lasts.
    /// Call <c>ActivateAsync()</c> to make fetched data available to your app.
    /// </summary>
    /// <param name="expirationDuration">
    /// Override the (default or optionally set MinimumFetchInterval property in <c>RemoteConfigSettings</c>) MinimumFetchInterval for only
    /// the current request, in seconds. Setting a value of 0 seconds will force a fetch to the backend.
    /// </param>
    Task FetchAsync(double expirationDuration = 3600);

    /// <summary>
    /// Applies Fetched Config data to the Active Config, causing updates to the behavior and appearance of the app to take effect
    /// (depending on how config data is used in the app).
    /// </summary>
    Task ActivateAsync();

    /// <summary>
    /// Registers a listener for real-time Remote Config updates.
    /// </summary>
    /// <param name="onUpdate">Callback invoked with the updated parameter keys.</param>
    /// <param name="onError">
    /// Callback invoked with a <see cref="CrossPlatformFirebaseRemoteConfigException"/> when the native SDK reports an error to
    /// the listener. It carries the native error code, which differs per platform, and the native exception as
    /// <see cref="Exception.InnerException"/>.
    /// </param>
    /// <returns>A disposable registration that removes the listener when disposed.</returns>
    /// <remarks>
    /// After the backend announces an update, the native SDK fetches it. When that fetch fails, iOS passes the fetch error to
    /// <paramref name="onError"/>, and Android doesn't call the listener.
    /// </remarks>
    IDisposable AddOnConfigUpdateListener(Action<RemoteConfigUpdate> onUpdate, Action<Exception> onError);

    /// <summary>
    /// Returns the set of parameter keys that start with the given prefix, from the default namespace in the active config.
    /// </summary>
    /// <param name="prefix">The key prefix to look for. If prefix is null or empty, returns all the keys.</param>
    IEnumerable<string> GetKeysByPrefix(string prefix);

    /// <summary>
    /// Returns the parameter value for the given key as a <c>boolean</c>.
    /// </summary>
    /// <param name="key">A Firebase Remote Config parameter key with a <c>boolean</c> parameter value.</param>
    /// <returns></returns>
    bool GetBoolean(string key);

    /// <summary>
    /// Returns the parameter value for the given key as a <c>string</c>.
    /// </summary>
    /// <param name="key">A Firebase Remote Config parameter key.</param>
    /// <returns></returns>
    string GetString(string key);

    /// <summary>
    /// Returns the parameter value for the given key as a <c>long</c>.
    /// </summary>
    /// <param name="key">A Firebase Remote Config parameter key with a <c>long</c> parameter value.</param>
    /// <returns></returns>
    long GetLong(string key);

    /// <summary>
    /// Returns the parameter value for the given key as a <c>double</c>.
    /// </summary>
    /// <param name="key">A Firebase Remote Config parameter key with a <c>double</c> parameter value.</param>
    /// <returns></returns>
    double GetDouble(string key);

    /// <summary>
    /// Wraps the current state of the FirebaseRemoteConfig singleton object.
    /// </summary>
    RemoteConfigInfo Info { get; }
}
