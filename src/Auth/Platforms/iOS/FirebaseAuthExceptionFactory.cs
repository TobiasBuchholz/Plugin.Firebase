using System.Globalization;
using Firebase.Auth;
using Plugin.Firebase.Core.Exceptions;

namespace Plugin.Firebase.Auth;

internal static class FirebaseAuthExceptionFactory
{
    public static bool IsNativeAuthException(Exception exception)
    {
        return exception is NSErrorException;
    }

    public static CrossPlatformFirebaseAuthException Create(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if(exception is not NSErrorException nsErrorException) {
            throw new ArgumentException("Expected a native Firebase Auth exception.", nameof(exception));
        }

        return new CrossPlatformFirebaseAuthException(
            nameof(NSError),
            nsErrorException.Error.LocalizedDescription ?? nsErrorException.Message,
            nsErrorException,
            nativeErrorDomain: nsErrorException.Error.Domain,
            nativeErrorCode: GetNativeErrorCode(nsErrorException.Error)
        );
    }

    public static async Task Wrap(Func<Task> operation)
    {
        try {
            await operation();
        } catch(Exception exception) when(IsNativeAuthException(exception)) {
            throw Create(exception);
        }
    }

    public static async Task<T> Wrap<T>(Func<Task<T>> operation)
    {
        try {
            return await operation();
        } catch(Exception exception) {
            // When this project is built in Debug for .NET 11 iOS, the CoreCLR interpreter can skip
            // a filter on this generic async state machine (https://github.com/dotnet/runtime/issues/137632).
            // Optimized NuGet builds are unaffected. Restore filters once the .NET 11 servicing release
            // with https://github.com/dotnet/runtime/pull/138007 is the minimum supported runtime.
            if(!IsNativeAuthException(exception)) {
                throw;
            }
            throw Create(exception);
        }
    }

    private static string GetNativeErrorCode(NSError error)
    {
        var authErrorCode = ToAuthErrorCode(error.Code);

        return Enum.IsDefined(authErrorCode)
            ? authErrorCode.ToString()
            : ((long) error.Code).ToString(CultureInfo.InvariantCulture);
    }

    private static AuthErrorCode ToAuthErrorCode(nint errorCode)
    {
        return IntPtr.Size == 8
            ? (AuthErrorCode) (long) errorCode
            : (AuthErrorCode) (int) errorCode;
    }
}