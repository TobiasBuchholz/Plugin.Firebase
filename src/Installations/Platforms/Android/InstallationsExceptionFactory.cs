using Firebase.Installations;
using Plugin.Firebase.Core.Exceptions;

namespace Plugin.Firebase.Installations;

internal static partial class InstallationsExceptionFactory
{
    private static CrossPlatformFirebaseInstallationsException Create(global::Firebase.FirebaseException exception)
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