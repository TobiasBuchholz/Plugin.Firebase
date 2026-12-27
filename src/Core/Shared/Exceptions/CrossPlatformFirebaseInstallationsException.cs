namespace Plugin.Firebase.Core.Exceptions;

/// <summary>
/// Cross-platform wrapper for native Firebase Installations failures.
/// </summary>
/// <remarks>
/// The original exception is available as <see cref="Exception.InnerException"/>.
/// <see cref="CrossPlatformFirebaseException.NativeErrorCode"/> is platform-specific diagnostic data.
/// Android supplies the Installations status name when available. iOS supplies the Installations
/// error name for known codes in the Installations domain and the invariant numeric code otherwise.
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