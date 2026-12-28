using Firebase.Firestore;
using Plugin.Firebase.Core.Exceptions;
using JavaThrowable = Java.Lang.Throwable;

namespace Plugin.Firebase.Firestore.Platforms.Android;

/// <summary>
/// Wraps exceptions of the native SDK in <see cref="CrossPlatformFirebaseFirestoreException"/>. The type name
/// is the Java canonical class name, the error code is the <see cref="FirebaseFirestoreException.Code"/>
/// name or <see langword="null"/> for any other exception, and the error domain is <see langword="null"/>.
/// </summary>
internal static class FirestoreExceptionFactory
{
    /// <summary>
    /// Whether <paramref name="exception"/> is a Java exception, whatever its class: the native SDK also throws
    /// exceptions that aren't Firebase ones, such as <c>IllegalArgumentException</c> for a rejected argument. Java
    /// errors, Java cancellation and managed exceptions aren't wrapped.
    /// </summary>
    public static bool IsNativeFirestoreException(Exception exception)
    {
        return exception is Java.Lang.Exception and not Java.Util.Concurrent.CancellationException;
    }

    public static CrossPlatformFirebaseFirestoreException Create(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if(exception is not JavaThrowable nativeException) {
            throw new ArgumentException("Expected a native exception.", nameof(exception));
        }

        return new CrossPlatformFirebaseFirestoreException(
            GetNativeExceptionTypeName(nativeException),
            nativeException.Message,
            nativeException,
            nativeErrorCode: (nativeException as FirebaseFirestoreException)?.GetCode()?.Name()
        );
    }

    public static void WrapCall(Action operation)
    {
        try {
            operation();
        } catch(Exception exception) when(IsNativeFirestoreException(exception)) {
            throw Create(exception);
        }
    }

    public static T WrapCall<T>(Func<T> operation)
    {
        try {
            return operation();
        } catch(Exception exception) when(IsNativeFirestoreException(exception)) {
            throw Create(exception);
        }
    }

    public static async Task Wrap(Func<Task> operation)
    {
        try {
            await operation();
        } catch(Exception exception) when(IsNativeFirestoreException(exception)) {
            throw Create(exception);
        }
    }

    public static async Task<T> Wrap<T>(Func<Task<T>> operation)
    {
        try {
            return await operation();
        } catch(Exception exception) when(IsNativeFirestoreException(exception)) {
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