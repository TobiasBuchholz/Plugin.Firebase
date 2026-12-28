using System.Globalization;
using Foundation;
using Plugin.Firebase.Core.Exceptions;
using NativeRemoteConfig = global::Firebase.RemoteConfig.RemoteConfig;
using NativeRemoteConfigError = global::Firebase.RemoteConfig.RemoteConfigError;
using NativeRemoteConfigUpdateError = global::Firebase.RemoteConfig.RemoteConfigUpdateError;

namespace Plugin.Firebase.RemoteConfig.Platforms.iOS;

/// <summary>
/// Wraps <see cref="NSError"/> failures in <see cref="CrossPlatformFirebaseRemoteConfigException"/>. The type name is
/// <c>NSError</c>, the error domain is the <see cref="NSError"/> domain, and the error code is the name from the enum
/// that belongs to the domain, otherwise the numeric code formatted with the invariant culture.
/// </summary>
internal static class RemoteConfigExceptionFactory
{
    public static bool IsNativeRemoteConfigException(Exception exception)
    {
        return exception is NSErrorException;
    }

    public static CrossPlatformFirebaseRemoteConfigException Create(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if(exception is not NSErrorException nsErrorException) {
            throw new ArgumentException("Expected a native Firebase exception.", nameof(exception));
        }

        var error = nsErrorException.Error;
        return new CrossPlatformFirebaseRemoteConfigException(
            nameof(NSError),
            error.LocalizedDescription,
            nsErrorException,
            nativeErrorDomain: error.Domain,
            nativeErrorCode: GetNativeErrorCode(error));
    }

    public static CrossPlatformFirebaseRemoteConfigException Create(NSError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return Create(new NSErrorException(error));
    }

    public static async Task Wrap(Func<Task> operation)
    {
        try {
            await operation();
        } catch(Exception exception) when(IsNativeRemoteConfigException(exception)) {
            throw Create(exception);
        }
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
