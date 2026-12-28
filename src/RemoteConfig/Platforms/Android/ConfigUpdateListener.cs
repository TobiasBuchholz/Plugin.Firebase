using Firebase.RemoteConfig;
using Object = Java.Lang.Object;

namespace Plugin.Firebase.RemoteConfig.Platforms.Android;

internal sealed class ConfigUpdateListener : Object, IConfigUpdateListener
{
    private readonly Action<RemoteConfigUpdate> _onUpdate;
    private readonly Action<Exception> _onError;

    public ConfigUpdateListener(
        Action<RemoteConfigUpdate> onUpdate,
        Action<Exception> onError
    )
    {
        _onUpdate = onUpdate;
        _onError = onError;
    }

    public void OnUpdate(ConfigUpdate configUpdate)
    {
        _onUpdate(ToAbstract(configUpdate));
    }

    public void OnError(FirebaseRemoteConfigException? error)
    {
        // The native parameter is @NonNull; only the binding declares it nullable.
        _onError(RemoteConfigExceptionFactory.Create(error!));
    }

    internal static RemoteConfigUpdate ToAbstract(ConfigUpdate configUpdate)
    {
        return new RemoteConfigUpdate(configUpdate.UpdatedKeys.ToArray());
    }
}
