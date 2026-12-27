using Firebase.Installations;
using Plugin.Firebase.Core.Platforms.iOS.Extensions;

namespace Plugin.Firebase.Installations;

internal sealed class InstallationTokenResultWrapper(InstallationsAuthTokenResult result) : IInstallationTokenResult
{
    public string Token => result.AuthToken;
    public DateTimeOffset? ExpirationDate => result.ExpirationDate.ToDateTimeOffset();
    public DateTimeOffset? TokenCreationTimestamp => null;
    public TimeSpan? TokenLifetime => null;
}