using Plugin.Firebase.Core.Exceptions;
using JavaThrowable = Java.Lang.Throwable;
using NativeStorageException = Firebase.Storage.StorageException;

namespace Plugin.Firebase.Storage;

/// <summary>
/// Android part: wraps exceptions of the native SDK. The type name is the Java canonical class name, the error code is
/// <see cref="NativeStorageException.ErrorCode"/> and the HTTP result code is
/// <see cref="NativeStorageException.HttpResultCode"/>, both passed through verbatim, and the error domain is
/// <see langword="null"/>. Both codes are <see langword="null"/> for an exception that isn't a
/// <see cref="NativeStorageException"/>.
/// </summary>
internal static partial class StorageExceptionFactory
{
    /// <summary>
    /// Whether <paramref name="exception"/> is a Java exception, whatever its class: the native SDK also throws
    /// exceptions that aren't Firebase ones, such as <c>IllegalArgumentException</c> for a rejected argument. Java
    /// errors, Java cancellation and managed exceptions aren't wrapped.
    /// </summary>
    public static bool IsNativeStorageException(Exception exception)
    {
        return exception is Java.Lang.Exception and not Java.Util.Concurrent.CancellationException;
    }

    public static CrossPlatformFirebaseStorageException Create(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if(exception is not JavaThrowable nativeException) {
            throw new ArgumentException("Expected a native exception.", nameof(exception));
        }

        var storageException = nativeException as NativeStorageException;
        return Create(
            GetNativeExceptionTypeName(nativeException),
            nativeException.Message,
            nativeException,
            nativeErrorDomain: null,
            nativeErrorCode: storageException?.ErrorCode,
            nativeHttpResultCode: storageException?.HttpResultCode
        );
    }

    /// <summary>
    /// Wraps <paramref name="exception"/> when <see cref="IsNativeStorageException"/> accepts it and returns any other
    /// exception unchanged.
    /// </summary>
    public static Exception WrapIfNative(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return IsNativeStorageException(exception) ? Create(exception) : exception;
    }

    public static void WrapCall(Action operation)
    {
        try {
            operation();
        } catch(Exception exception) when(IsNativeStorageException(exception)) {
            throw Create(exception);
        }
    }

    public static T WrapCall<T>(Func<T> operation)
    {
        try {
            return operation();
        } catch(Exception exception) when(IsNativeStorageException(exception)) {
            throw Create(exception);
        }
    }

    public static async Task Wrap(Func<Task> operation)
    {
        try {
            await operation();
        } catch(Exception exception) when(IsNativeStorageException(exception)) {
            throw Create(exception);
        }
    }

    public static async Task<T> Wrap<T>(Func<Task<T>> operation)
    {
        try {
            return await operation();
        } catch(Exception exception) when(IsNativeStorageException(exception)) {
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