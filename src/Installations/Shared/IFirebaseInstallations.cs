using Plugin.Firebase.Core.Exceptions;

namespace Plugin.Firebase.Installations;

/// <summary>
/// Interface for Firebase Installations implementation.
/// </summary>
public interface IFirebaseInstallations : IDisposable
{
    /// <summary>
    /// Gets the Firebase installation ID for the current app instance.
    /// </summary>
    /// <returns>The Firebase installation ID.</returns>
    /// <exception cref="CrossPlatformFirebaseInstallationsException">
    /// The SDK reported a native Firebase exception on Android or an NSError on iOS.
    /// </exception>
    Task<string> GetIdAsync();

    /// <summary>
    /// Gets a Firebase Installations auth token for the current app instance.
    /// </summary>
    /// <param name="forceRefresh">If true, bypasses cached tokens when possible.</param>
    /// <returns>The Firebase Installations auth token string.</returns>
    /// <exception cref="CrossPlatformFirebaseInstallationsException">
    /// The SDK reported a native Firebase exception on Android or an NSError on iOS.
    /// </exception>
    Task<string> GetTokenAsync(bool forceRefresh = false);

    /// <summary>
    /// Deletes the current Firebase installation data from the client and Firebase backend.
    /// </summary>
    /// <exception cref="CrossPlatformFirebaseInstallationsException">
    /// The SDK reported a native Firebase exception on Android or an NSError on iOS.
    /// </exception>
    Task DeleteAsync();
}