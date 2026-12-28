namespace Plugin.Firebase.Core.Exceptions;

/// <summary>
/// Cross-platform wrapper for native Firebase Remote Config failures.
/// </summary>
/// <remarks>
/// Plugin.Firebase.RemoteConfig surfaces every Java exception (Android) or <c>NSError</c> (iOS) that the native SDK throws
/// or reports from a wrapped call as this type, with the native exception as <see cref="Exception.InnerException"/>. On
/// Android that includes exceptions that aren't Firebase ones, for example a <c>java.lang.IllegalArgumentException</c> for
/// a negative fetch timeout. The <c>onError</c> callback of <c>IFirebaseRemoteConfig.AddOnConfigUpdateListener</c>
/// receives this type too. The native metadata is passed through:
/// <list type="bullet">
/// <item><description>
/// Android: <see cref="CrossPlatformFirebaseException.NativeExceptionTypeName"/> is the Java canonical class name, for
/// example <c>com.google.firebase.remoteconfig.FirebaseRemoteConfigServerException</c>;
/// <see cref="CrossPlatformFirebaseException.NativeErrorCode"/> is the <c>FirebaseRemoteConfigException.Code</c> name,
/// for example <c>CONFIG_UPDATE_NOT_FETCHED</c>, or <see langword="null"/> for an exception that isn't a
/// <c>FirebaseRemoteConfigException</c>; and <see cref="CrossPlatformFirebaseException.NativeErrorDomain"/> is
/// <see langword="null"/>.
/// </description></item>
/// <item><description>
/// iOS: <see cref="CrossPlatformFirebaseException.NativeExceptionTypeName"/> is <c>NSError</c>;
/// <see cref="CrossPlatformFirebaseException.NativeErrorDomain"/> is the <c>NSError</c> domain, for example
/// <c>com.google.remoteconfig.update.ErrorDomain</c>; and
/// <see cref="CrossPlatformFirebaseException.NativeErrorCode"/> is the <c>RemoteConfigUpdateError</c> name, for example
/// <c>NotFetched</c>, or the <c>RemoteConfigError</c> name, for example <c>Throttled</c>, depending on the domain. In
/// any other domain, or when the code has no name, it is the numeric code formatted with the invariant culture.
/// </description></item>
/// </list>
/// </remarks>
public sealed class CrossPlatformFirebaseRemoteConfigException : CrossPlatformFirebaseException
{
    /// <summary>
    /// Creates a new instance wrapping a native Firebase Remote Config exception.
    /// </summary>
    /// <param name="nativeExceptionTypeName">The native exception type name.</param>
    /// <param name="nativeErrorMessage">The native error message.</param>
    /// <param name="innerException">The original native exception.</param>
    /// <param name="nativeErrorDomain">The native error domain, if available.</param>
    /// <param name="nativeErrorCode">The native error code, if available.</param>
    public CrossPlatformFirebaseRemoteConfigException(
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