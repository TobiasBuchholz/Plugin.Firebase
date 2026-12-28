namespace Plugin.Firebase.Core.Exceptions;

/// <summary>
/// Cross-platform wrapper for native Firebase Auth failures.
/// </summary>
/// <remarks>
/// On Android, every Java exception that the native SDK throws or reports from a wrapped call surfaces as this type,
/// with the Java exception as <see cref="Exception.InnerException"/>. That includes exceptions that aren't Firebase
/// ones, for example a <c>java.lang.IllegalArgumentException</c> for an empty email. Those have no native error code,
/// so <see cref="CrossPlatformFirebaseException.NativeErrorCode"/> is <see langword="null"/>. On iOS, every
/// <c>NSError</c> that the native SDK reports surfaces as this type.
/// </remarks>
public sealed class CrossPlatformFirebaseAuthException : CrossPlatformFirebaseException
{
    /// <summary>
    /// Creates a new instance wrapping a native Firebase Auth exception.
    /// </summary>
    /// <param name="nativeExceptionTypeName">The native exception type name.</param>
    /// <param name="nativeErrorMessage">The native error message.</param>
    /// <param name="innerException">The original native exception.</param>
    /// <param name="nativeErrorDomain">The native error domain, if available.</param>
    /// <param name="nativeErrorCode">The native error code, if available.</param>
    public CrossPlatformFirebaseAuthException(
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