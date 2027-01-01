using System.Globalization;
using Firebase.Installations;
using Foundation;
using Plugin.Firebase.Core.Exceptions;

namespace Plugin.Firebase.Installations;

internal static partial class InstallationsExceptionFactory
{
    // The binding exposes InstallationsErrorCode but not kFirebaseInstallationsErrorDomain.
    private const string InstallationsErrorDomain = "com.firebase.installations";

    public static bool IsNativeInstallationsException(Exception exception)
    {
        return exception is NSErrorException;
    }

    public static CrossPlatformFirebaseInstallationsException Create(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if(exception is not NSErrorException nativeException) {
            throw new ArgumentException("Expected a native exception.", nameof(exception));
        }

        var error = nativeException.Error;
        var code = (long) error.Code;
        var installationsCode = (InstallationsErrorCode) code;
        return new CrossPlatformFirebaseInstallationsException(
            nameof(NSError),
            error.LocalizedDescription ?? nativeException.Message,
            nativeException,
            nativeErrorDomain: error.Domain,
            nativeErrorCode: error.Domain == InstallationsErrorDomain && Enum.IsDefined(installationsCode)
                ? installationsCode.ToString()
                : code.ToString(CultureInfo.InvariantCulture)
        );
    }
}