using Firebase.RemoteConfig;
using Plugin.Firebase.Core.Exceptions;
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
        _onError(ToAbstract(error!));
    }

    internal static RemoteConfigUpdate ToAbstract(ConfigUpdate configUpdate)
    {
        return new RemoteConfigUpdate(configUpdate.UpdatedKeys.ToArray());
    }

    internal static CrossPlatformFirebaseRemoteConfigException ToAbstract(FirebaseRemoteConfigException error)
    {
        return new CrossPlatformFirebaseRemoteConfigException(
            GetNativeExceptionTypeName(error),
            error.Message,
            error,
            nativeErrorCode: error.GetCode().Name());
    }

    private static string GetNativeExceptionTypeName(FirebaseRemoteConfigException error)
    {
        var canonicalName = error.Class?.CanonicalName;
        return string.IsNullOrEmpty(canonicalName)
            ? error.GetType().FullName ?? error.GetType().Name
            : canonicalName;
    }
}
