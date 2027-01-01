using Android.Gms.Extensions;
using Firebase.Installations;
using Plugin.Firebase.Core;

namespace Plugin.Firebase.Installations;

public sealed class FirebaseInstallationsImplementation : DisposableBase, IFirebaseInstallations
{
    private readonly FirebaseInstallations _installations = FirebaseInstallations.Instance;

    /// <inheritdoc/>
    public Task<string> GetIdAsync()
    {
        return InstallationsExceptionFactory.Wrap(
            async () => (await _installations.GetId().AsAsync<Java.Lang.String>()).ToString()
        );
    }

    /// <inheritdoc/>
    public Task<IInstallationTokenResult> GetTokenAsync(bool forceRefresh)
    {
        return InstallationsExceptionFactory.Wrap<IInstallationTokenResult>(
            async () => new InstallationTokenResultWrapper(
                await _installations.GetToken(forceRefresh).AsAsync<InstallationTokenResult>()
            )
        );
    }

    /// <inheritdoc/>
    public Task DeleteAsync()
    {
        return InstallationsExceptionFactory.Wrap(() => _installations.Delete().AsAsync());
    }
}