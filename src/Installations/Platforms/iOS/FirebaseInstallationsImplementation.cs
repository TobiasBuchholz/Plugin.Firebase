using Plugin.Firebase.Core;

namespace Plugin.Firebase.Installations;

/// <summary>
/// iOS implementation of the Firebase Installations service.
/// </summary>
public sealed class FirebaseInstallationsImplementation : DisposableBase, IFirebaseInstallations
{
    private readonly global::Firebase.Installations.Installations _installations = global::Firebase.Installations.Installations.DefaultInstance;

    /// <inheritdoc/>
    public Task<string> GetIdAsync()
    {
        return InstallationsExceptionFactory.Wrap(() => _installations.GetInstallationIdAsync());
    }

    /// <inheritdoc/>
    public Task<string> GetTokenAsync(bool forceRefresh = false)
    {
        return InstallationsExceptionFactory.Wrap(
            async () => (await _installations.GetAuthTokenAsync(forceRefresh)).AuthToken
        );
    }

    /// <inheritdoc/>
    public Task DeleteAsync()
    {
        return InstallationsExceptionFactory.Wrap(() => _installations.DeleteAsync());
    }
}