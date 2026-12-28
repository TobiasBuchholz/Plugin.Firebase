using Android.Gms.Extensions;
using Firebase.RemoteConfig;
using Plugin.Firebase.Core;
using Plugin.Firebase.RemoteConfig.Platforms.Android;
using Plugin.Firebase.RemoteConfig.Platforms.Android.Extensions;

namespace Plugin.Firebase.RemoteConfig;

public sealed class FirebaseRemoteConfigImplementation : DisposableBase, IFirebaseRemoteConfig
{
    private readonly FirebaseRemoteConfig _remoteConfig;

    public FirebaseRemoteConfigImplementation()
    {
        _remoteConfig = FirebaseRemoteConfig.Instance;
    }

    public Task EnsureInitializedAsync()
    {
        return RemoteConfigExceptionFactory.Wrap(() => _remoteConfig.EnsureInitialized().AsAsync());
    }

    public Task SetRemoteConfigSettingsAsync(RemoteConfigSettings configSettings)
    {
        return RemoteConfigExceptionFactory.Wrap(
            () => _remoteConfig.SetConfigSettingsAsync(configSettings.ToNative()).AsAsync()
        );
    }

    public Task SetDefaultsAsync(IDictionary<string, object> defaults)
    {
        var nativeDefaults = defaults.ToJavaObjectDictionary();
        return RemoteConfigExceptionFactory.Wrap(() => _remoteConfig.SetDefaultsAsync(nativeDefaults).AsAsync());
    }

    public Task SetDefaultsAsync(params (string, object)[] defaults)
    {
        var nativeDefaults = defaults.ToJavaObjectDictionary();
        return RemoteConfigExceptionFactory.Wrap(() => _remoteConfig.SetDefaultsAsync(nativeDefaults).AsAsync());
    }

    public Task FetchAndActivateAsync()
    {
        return RemoteConfigExceptionFactory.Wrap(() => _remoteConfig.FetchAndActivate().AsAsync());
    }

    public Task FetchAsync(double expirationDuration = 3600)
    {
        return RemoteConfigExceptionFactory.Wrap(() => _remoteConfig.FetchAsync((long) expirationDuration));
    }

    public Task ActivateAsync()
    {
        return RemoteConfigExceptionFactory.Wrap(() => _remoteConfig.Activate().AsAsync());
    }

    public IDisposable AddOnConfigUpdateListener(Action<RemoteConfigUpdate> onUpdate, Action<Exception> onError)
    {
        var listener = new ConfigUpdateListener(onUpdate, onError);
        var registration = RemoteConfigExceptionFactory.WrapCall(() => _remoteConfig.AddOnConfigUpdateListener(listener));
        return new DisposableWithAction(registration.Remove);
    }

    public IEnumerable<string> GetKeysByPrefix(string prefix)
    {
        return RemoteConfigExceptionFactory.WrapCall(() => _remoteConfig.GetKeysByPrefix(prefix));
    }

    public bool GetBoolean(string key) => RemoteConfigExceptionFactory.WrapCall(() => _remoteConfig.GetBoolean(key));
    public string GetString(string key) => RemoteConfigExceptionFactory.WrapCall(() => _remoteConfig.GetString(key));
    public long GetLong(string key) => RemoteConfigExceptionFactory.WrapCall(() => _remoteConfig.GetLong(key));
    public double GetDouble(string key) => RemoteConfigExceptionFactory.WrapCall(() => _remoteConfig.GetDouble(key));

    public RemoteConfigInfo Info => RemoteConfigExceptionFactory.WrapCall(() => _remoteConfig.Info.ToAbstract());
}
