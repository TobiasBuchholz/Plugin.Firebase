namespace Plugin.Firebase.Core.Exceptions;

/// <summary>
/// Cross-platform wrapper for native Firebase Installations failures.
/// </summary>
/// <remarks>
/// On Android, this wraps every Java exception the native SDK throws or reports, not only Firebase ones. On iOS, it wraps
/// every <c>NSError</c>. Java cancellation and managed exceptions propagate unchanged.
/// <para/>
/// The original exception is available as <see cref="Exception.InnerException"/>.
/// <see cref="CrossPlatformFirebaseException.NativeErrorCode"/> is diagnostic data, because the two SDKs define
/// different codes. The native metadata differs by platform:
/// <list type="bullet">
/// <item><description>
/// Android: <see cref="CrossPlatformFirebaseException.NativeExceptionTypeName"/> is the Java class name,
/// <see cref="CrossPlatformFirebaseException.NativeErrorDomain"/> is <see langword="null"/>, and
/// <see cref="CrossPlatformFirebaseException.NativeErrorCode"/> is the Installations status name, for example
/// <c>UNAVAILABLE</c>, or <see langword="null"/> when the exception has no status.
/// </description></item>
/// <item><description>
/// iOS: <see cref="CrossPlatformFirebaseException.NativeExceptionTypeName"/> is <c>NSError</c>,
/// <see cref="CrossPlatformFirebaseException.NativeErrorDomain"/> is the <c>NSError</c> domain, and
/// <see cref="CrossPlatformFirebaseException.NativeErrorCode"/> is the <c>InstallationsErrorCode</c> name, for example
/// <c>ServerUnreachable</c>, for a known code in the Installations domain and the numeric code otherwise.
/// </description></item>
/// </list>
/// </remarks>
public sealed class CrossPlatformFirebaseInstallationsException : CrossPlatformFirebaseException
{
    /// <summary>
    /// Creates a new instance wrapping a native Firebase Installations exception.
    /// </summary>
    /// <param name="nativeExceptionTypeName">The native exception type name.</param>
    /// <param name="nativeErrorMessage">The native error message.</param>
    /// <param name="innerException">The original native exception.</param>
    /// <param name="nativeErrorDomain">The native error domain, if available.</param>
    /// <param name="nativeErrorCode">The native error code, if available.</param>
    public CrossPlatformFirebaseInstallationsException(
        string nativeExceptionTypeName,
        string? nativeErrorMessage,
        Exception innerException,
        string? nativeErrorDomain = null,
        string? nativeErrorCode = null
    )
        : base(
            nativeExceptionTypeName,
            nativeErrorMessage,
            innerException,
            nativeErrorDomain,
            nativeErrorCode
        )
    {
    }
}