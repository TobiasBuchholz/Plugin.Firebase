using Foundation;
using NativeRemoteConfigUpdate = global::Firebase.RemoteConfig.RemoteConfigUpdate;

namespace Plugin.Firebase.RemoteConfig.Platforms.iOS;

internal static class ConfigUpdateListener
{
    internal static void OnConfigUpdate(
        NativeRemoteConfigUpdate? configUpdate,
        NSError? error,
        Action<RemoteConfigUpdate> onUpdate,
        Action<Exception> onError
    )
    {
        if(error != null) {
            onError(RemoteConfigExceptionFactory.Create(error));
        } else if(configUpdate != null) {
            onUpdate(ToAbstract(configUpdate.UpdatedKeys));
        }
    }

    internal static RemoteConfigUpdate ToAbstract(NSSet<NSString> updatedKeys)
    {
        return new RemoteConfigUpdate(updatedKeys.ToArray().Select(x => (string) x).ToArray());
    }
}
