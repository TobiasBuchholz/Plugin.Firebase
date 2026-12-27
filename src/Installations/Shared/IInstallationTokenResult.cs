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
    /// Gets the token expiration date on iOS, or null on Android.
    /// </summary>
    DateTimeOffset? ExpirationDate { get; }

    /// <summary>
    /// Gets the token creation time from Android's Unix timestamp in seconds, or null on iOS.
    /// </summary>
    DateTimeOffset? TokenCreationTimestamp { get; }

    /// <summary>
    /// Gets the full token lifetime from Android's getTokenExpirationTimestamp() in seconds,
    /// or null on iOS. A cached token may have less time remaining.
    /// </summary>
    TimeSpan? TokenLifetime { get; }
}