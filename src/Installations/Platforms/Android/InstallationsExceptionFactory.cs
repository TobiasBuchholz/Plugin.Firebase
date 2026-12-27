using Firebase.Installations;
using Plugin.Firebase.Core.Exceptions;

namespace Plugin.Firebase.Installations;

internal static partial class InstallationsExceptionFactory
{
    // The SDK reports an invalidated installation ID as java.io.IOException without a Firebase status.
    private static CrossPlatformFirebaseInstallationsException Create(Java.Lang.Exception exception)
    {
        var canonicalName = exception.Class?.CanonicalName;
        return new CrossPlatformFirebaseInstallationsException(
            string.IsNullOrEmpty(canonicalName) ? exception.GetType().FullName ?? exception.GetType().Name : canonicalName,
            exception.Message,
            exception,
            nativeErrorCode: (exception as FirebaseInstallationsException)?.GetStatus()?.Name()
        );
    }
}