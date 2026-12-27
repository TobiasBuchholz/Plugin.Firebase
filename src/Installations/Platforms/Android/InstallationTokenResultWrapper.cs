using Firebase.Installations;

namespace Plugin.Firebase.Installations;

internal sealed class InstallationTokenResultWrapper(InstallationTokenResult result) : IInstallationTokenResult
{
    public string Token => result.Token;
    public DateTimeOffset? ExpirationDate => null;
    public DateTimeOffset? TokenCreationTimestamp => DateTimeOffset.FromUnixTimeSeconds(result.TokenCreationTimestamp);
    public TimeSpan? TokenLifetime => TimeSpan.FromSeconds(result.TokenExpirationTimestamp);
}