using Firebase.Installations;

namespace Plugin.Firebase.Installations;

internal sealed class InstallationTokenResultWrapper(InstallationTokenResult result) : IInstallationTokenResult
{
    public string Token => result.Token;
    public DateTimeOffset? ExpirationDate => null;
    public TimeSpan? TokenLifetime => TimeSpan.FromSeconds(result.TokenExpirationTimestamp);
}