using Firebase.Installations;
using Plugin.Firebase.Core.Exceptions;
using JavaThrowable = Java.Lang.Throwable;

namespace Plugin.Firebase.Installations;

internal static partial class InstallationsExceptionFactory
{
    /// <summary>
    /// Whether <paramref name="exception"/> is a Java exception, whatever its class: the native SDK also throws
    /// exceptions that aren't Firebase ones, such as <c>IOException</c> for a rejected installation ID. Java errors,
    /// Java cancellation and managed exceptions aren't wrapped.
    /// </summary>
    public static bool IsNativeInstallationsException(Exception exception)
    {
        return exception is Java.Lang.Exception and not Java.Util.Concurrent.CancellationException;
    }

    public static CrossPlatformFirebaseInstallationsException Create(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if(exception is not JavaThrowable nativeException) {
            throw new ArgumentException("Expected a native exception.", nameof(exception));
        }

        return new CrossPlatformFirebaseInstallationsException(
            GetNativeExceptionTypeName(nativeException),
            nativeException.Message,
            nativeException,
            nativeErrorCode: (nativeException as FirebaseInstallationsException)?.GetStatus()?.Name()
        );
    }

    private static string GetNativeExceptionTypeName(JavaThrowable throwable)
    {
        var canonicalName = throwable.Class?.CanonicalName;
        return string.IsNullOrEmpty(canonicalName)
            ? throwable.GetType().FullName ?? throwable.GetType().Name
            : canonicalName;
    }
}