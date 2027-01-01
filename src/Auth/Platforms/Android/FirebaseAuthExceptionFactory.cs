using JavaThrowable = Java.Lang.Throwable;
using NativeFirebaseAuthException = Firebase.Auth.FirebaseAuthException;
using Plugin.Firebase.Core.Exceptions;

namespace Plugin.Firebase.Auth;

internal static class FirebaseAuthExceptionFactory
{
    /// <summary>
    /// Whether <paramref name="exception"/> is a Java exception, whatever its class: the native SDK also throws
    /// exceptions that aren't Firebase ones, such as <c>IllegalArgumentException</c> for a rejected argument. Java
    /// errors, Java cancellation and managed exceptions aren't wrapped.
    /// </summary>
    public static bool IsNativeAuthException(Exception exception)
    {
        return exception is Java.Lang.Exception and not Java.Util.Concurrent.CancellationException;
    }

    public static CrossPlatformFirebaseAuthException Create(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if(exception is not JavaThrowable throwable) {
            throw new ArgumentException("Expected a native Firebase Auth exception.", nameof(exception));
        }

        return new CrossPlatformFirebaseAuthException(
            GetNativeExceptionTypeName(throwable),
            exception.Message,
            exception,
            nativeErrorCode: GetNativeErrorCode(exception)
        );
    }

    public static void WrapCall(Action operation)
    {
        try {
            operation();
        } catch(Exception exception) when(IsNativeAuthException(exception)) {
            throw Create(exception);
        }
    }

    public static T WrapCall<T>(Func<T> operation)
    {
        try {
            return operation();
        } catch(Exception exception) when(IsNativeAuthException(exception)) {
            throw Create(exception);
        }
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
        } catch(Exception exception) when(IsNativeAuthException(exception)) {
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

    // Direct cast, not reflection: reflection loses ErrorCode in trimmed (Release) builds.
    private static string? GetNativeErrorCode(Exception exception)
    {
        var errorCode = (exception as NativeFirebaseAuthException)?.ErrorCode;

        return string.IsNullOrEmpty(errorCode)
            ? null
            : errorCode;
    }
}