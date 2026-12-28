using System.Runtime.Versioning;

namespace Plugin.Firebase.Installations;

/// <summary>
/// A Firebase installation auth token and the timing information supplied by the native SDK.
/// </summary>
public interface IInstallationTokenResult
{
    /// <summary>
    /// Gets the installation auth token.
    /// </summary>
    string Token { get; }

    /// <summary>
    /// Gets the date when the token expires. iOS only; null on Android, which reports <see cref="TokenLifetime"/> instead.
    /// </summary>
    /// <remarks>
    /// See <see href="https://firebase.google.com/docs/reference/swift/firebaseinstallations/api/reference/Classes/InstallationsAuthTokenResult">InstallationsAuthTokenResult</see>.
    /// </remarks>
    [SupportedOSPlatform("ios")]
    DateTimeOffset? ExpirationDate { get; }

    /// <summary>
    /// Gets the lifetime of the token, counted from when the token was created. Android only; null on iOS,
    /// which reports <see cref="ExpirationDate"/> instead.
    /// </summary>
    /// <remarks>
    /// The lifetime alone doesn't tell how long a cached token has left. See
    /// <see href="https://firebase.google.com/docs/reference/android/com/google/firebase/installations/InstallationTokenResult">InstallationTokenResult.getTokenExpirationTimestamp()</see>.
    /// </remarks>
    [SupportedOSPlatform("android")]
    TimeSpan? TokenLifetime { get; }
}