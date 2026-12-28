using System.Globalization;
using Foundation;
using Plugin.Firebase.Core.Exceptions;
using NativeRemoteConfig = global::Firebase.RemoteConfig.RemoteConfig;
using NativeRemoteConfigError = global::Firebase.RemoteConfig.RemoteConfigError;
using NativeRemoteConfigUpdateError = global::Firebase.RemoteConfig.RemoteConfigUpdateError;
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
            onError(ToAbstract(error));
        } else if(configUpdate != null) {
            onUpdate(ToAbstract(configUpdate.UpdatedKeys));
        }
    }

    internal static RemoteConfigUpdate ToAbstract(NSSet<NSString> updatedKeys)
    {
        return new RemoteConfigUpdate(updatedKeys.ToArray().Select(x => (string) x).ToArray());
    }

    internal static CrossPlatformFirebaseRemoteConfigException ToAbstract(NSError error)
    {
        return new CrossPlatformFirebaseRemoteConfigException(
            nameof(NSError),
            error.LocalizedDescription,
            new NSErrorException(error),
            nativeErrorDomain: error.Domain,
            nativeErrorCode: GetNativeErrorCode(error));
    }

    // The two Remote Config error domains use the same numbers for different errors.
    private static string GetNativeErrorCode(NSError error)
    {
        var code = (long) error.Code;
        string? name = null;
        if(error.Domain == NativeRemoteConfig.UpdateErrorDomain.ToString()) {
            name = Enum.GetName((NativeRemoteConfigUpdateError) code);
        } else if(error.Domain == NativeRemoteConfig.ErrorDomain.ToString()) {
            name = Enum.GetName((NativeRemoteConfigError) code);
        }
        return name ?? code.ToString(CultureInfo.InvariantCulture);
    }
}
