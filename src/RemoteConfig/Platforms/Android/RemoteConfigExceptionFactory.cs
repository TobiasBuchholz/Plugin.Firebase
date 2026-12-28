using Firebase.RemoteConfig;
using Plugin.Firebase.Core.Exceptions;
using JavaThrowable = Java.Lang.Throwable;

namespace Plugin.Firebase.RemoteConfig.Platforms.Android;

/// <summary>
/// Wraps exceptions of the native SDK in <see cref="CrossPlatformFirebaseRemoteConfigException"/>. The type name is the
/// Java canonical class name, the error code is the <see cref="FirebaseRemoteConfigException.Code"/> name, or
/// <see langword="null"/> for an exception that isn't a <see cref="FirebaseRemoteConfigException"/>, and the error domain
/// is <see langword="null"/>.
/// </summary>
internal static class RemoteConfigExceptionFactory
{
    /// <summary>
    /// Whether <paramref name="exception"/> is a Java exception, whatever its class: the native SDK also throws
    /// exceptions that aren't Firebase ones, such as <c>IllegalArgumentException</c> for a rejected argument. Java
    /// errors, Java cancellation and managed exceptions aren't wrapped.
    /// </summary>
    public static bool IsNativeRemoteConfigException(Exception exception)
    {
        return exception is Java.Lang.Exception and not Java.Util.Concurrent.CancellationException;
    }

    public static CrossPlatformFirebaseRemoteConfigException Create(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if(exception is not JavaThrowable nativeException) {
            throw new ArgumentException("Expected a native exception.", nameof(exception));
        }

        return new CrossPlatformFirebaseRemoteConfigException(
            GetNativeExceptionTypeName(nativeException),
            nativeException.Message,
            nativeException,
            nativeErrorCode: (nativeException as FirebaseRemoteConfigException)?.GetCode().Name());
    }

    public static T WrapCall<T>(Func<T> operation)
    {
        try {
            return operation();
        } catch(Exception exception) when(IsNativeRemoteConfigException(exception)) {
            throw Create(exception);
        }
    }

    public static async Task Wrap(Func<Task> operation)
    {
        try {
            await operation();
        } catch(Exception exception) when(IsNativeRemoteConfigException(exception)) {
            throw Create(exception);
        }
    }

    private static string GetNativeExceptionTypeName(JavaThrowable throwable)
    {
        var canonicalName = throwable.Class?.CanonicalName;
        return string.IsNullOrEmpty(canonicalName)
            ? throwable.GetType().FullName ?? throwable.GetType().Name
            : canonicalName;
    }
}
