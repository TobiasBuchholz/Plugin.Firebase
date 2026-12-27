using System.Globalization;
using Firebase.Installations;
using Foundation;
using Plugin.Firebase.Core.Exceptions;

namespace Plugin.Firebase.Installations;

internal static partial class InstallationsExceptionFactory
{
    // The binding exposes InstallationsErrorCode but not kFirebaseInstallationsErrorDomain.
    private const string InstallationsErrorDomain = "com.firebase.installations";

    private static CrossPlatformFirebaseInstallationsException Create(NSErrorException exception)
    {
        var error = exception.Error;
        var code = (long) error.Code;
        var installationsCode = (InstallationsErrorCode) code;
        return new CrossPlatformFirebaseInstallationsException(
            nameof(NSError),
            error.LocalizedDescription ?? exception.Message,
            exception,
            nativeErrorDomain: error.Domain,
            nativeErrorCode: error.Domain == InstallationsErrorDomain && Enum.IsDefined(installationsCode)
                ? installationsCode.ToString()
                : code.ToString(CultureInfo.InvariantCulture)
        );
    }
}