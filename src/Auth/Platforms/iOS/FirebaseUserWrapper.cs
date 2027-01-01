using Firebase.Auth;
using Plugin.Firebase.Auth.Platforms.iOS.Extensions;
using ProfileChangeRequest = Plugin.Firebase.Auth.UserProfileChangeRequest;

namespace Plugin.Firebase.Auth.Platforms.iOS;

/// <summary>
/// Wraps a native iOS Firebase User for cross-platform access.
/// </summary>
public sealed class FirebaseUserWrapper : IFirebaseUser, IUserProfileChangeRequestHandler
{
    private readonly User _wrapped;

    /// <summary>
    /// Initializes a new instance wrapping the specified native Firebase user.
    /// </summary>
    /// <param name="firebaseUser">The native iOS Firebase User to wrap.</param>
    public FirebaseUserWrapper(User firebaseUser)
    {
        _wrapped = firebaseUser;
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return $"[{nameof(FirebaseUserWrapper)}: {nameof(Uid)}={Uid}, {nameof(Email)}={Email}]";
    }

    /// <inheritdoc/>
    public Task UpdateEmailAsync(string email)
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _wrapped.UpdateEmailAsync(email));
    }

    /// <inheritdoc/>
    public Task UpdatePasswordAsync(string password)
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _wrapped.UpdatePasswordAsync(password));
    }

    /// <inheritdoc/>
    public async Task<IFirebaseUser> LinkWithCredentialAsync(AuthCredential credential)
    {
        var authResult = await FirebaseAuthExceptionFactory.Wrap(
            () => _wrapped.LinkAsync(credential.ToNative())
        );
        return FirebaseAuthInvariant.EnsureNotNull(
            authResult.User,
            "Firebase Auth returned a null user after linking a credential."
        ).ToAbstract(authResult.AdditionalUserInfo);
    }

    /// <inheritdoc/>
    public async Task<IFirebaseUser> ReauthenticateAsync(AuthCredential credential)
    {
        var authResult = await FirebaseAuthExceptionFactory.Wrap(
            () => _wrapped.ReauthenticateAsync(credential.ToNative())
        );
        return FirebaseAuthInvariant.EnsureNotNull(
            authResult.User,
            "Firebase Auth returned a null user after reauthentication."
        ).ToAbstract(authResult.AdditionalUserInfo);
    }

    /// <inheritdoc/>
    public Task ReloadAsync()
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _wrapped.ReloadAsync());
    }

    /// <inheritdoc/>
    public Task UpdatePhoneNumberAsync(AuthCredential credential)
    {
        return FirebaseAuthExceptionFactory.Wrap(
            () => _wrapped.UpdatePhoneNumberCredentialAsync(GetNativePhoneCredential(credential))
        );
    }

    private static PhoneAuthCredential GetNativePhoneCredential(AuthCredential credential)
    {
        return credential.ToNative() as PhoneAuthCredential
            ?? throw new ArgumentException("The credential must be a phone credential.", nameof(credential));
    }

    /// <inheritdoc/>
    public Task UpdateProfileAsync(ProfileChangeRequest request)
    {
        var nativeRequest = _wrapped.ProfileChangeRequest();
        if(request.UpdatesDisplayName) {
            nativeRequest.DisplayName = request.DisplayName;
        }
        if(request.UpdatesPhotoUrl) {
            nativeRequest.PhotoUrl = request.PhotoUrl == null ? null : new NSUrl(request.PhotoUrl);
        }

        return FirebaseAuthExceptionFactory.Wrap(() => nativeRequest.CommitChangesAsync());
    }

    /// <inheritdoc/>
    [Obsolete("Use UpdateProfileAsync(UserProfileChangeRequest request) to distinguish omitted, null, and empty string values.")]
    public Task UpdateProfileAsync(string? displayName = "", string? photoUrl = "")
    {
        var builder = new ProfileChangeRequest.Builder();
        if(displayName != "") {
            builder.SetDisplayName(displayName);
        }
        if(photoUrl != "") {
            builder.SetPhotoUrl(photoUrl);
        }

        return UpdateProfileAsync(builder.Build());
    }

    /// <inheritdoc/>
    public Task SendEmailVerificationAsync(ActionCodeSettings? actionCodeSettings = null)
    {
        return FirebaseAuthExceptionFactory.Wrap(
            () => actionCodeSettings == null
                ? _wrapped.SendEmailVerificationAsync()
                : _wrapped.SendEmailVerificationAsync(actionCodeSettings.ToNative())
        );
    }

    /// <inheritdoc/>
    public Task UnlinkAsync(string providerId)
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _wrapped.UnlinkAsync(providerId));
    }

    /// <inheritdoc/>
    public Task DeleteAsync()
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _wrapped.DeleteAsync());
    }

    /// <inheritdoc/>
    public async Task<IAuthTokenResult> GetIdTokenResultAsync(bool forceRefresh = false)
    {
        var result = await FirebaseAuthExceptionFactory.Wrap(
            () => _wrapped.GetIdTokenResultAsync(forceRefresh)
        );
        return result.ToAbstract();
    }

    /// <inheritdoc/>
    public string Uid => _wrapped.Uid;

    /// <inheritdoc/>
    public string? DisplayName => _wrapped.DisplayName;

    /// <inheritdoc/>
    public string? Email => _wrapped.Email;

    /// <inheritdoc/>
    public string? PhotoUrl => _wrapped.PhotoUrl?.AbsoluteString;

    /// <inheritdoc/>
    public string ProviderId => _wrapped.ProviderId;

    /// <inheritdoc/>
    public bool IsEmailVerified => _wrapped.IsEmailVerified;

    /// <inheritdoc/>
    public bool IsAnonymous => _wrapped.IsAnonymous;

    /// <inheritdoc/>
    public IEnumerable<ProviderInfo>? ProviderInfos =>
        _wrapped.ProviderData?.Select(x => x.ToAbstract());

    /// <inheritdoc/>
    public UserMetadata? Metadata => _wrapped.Metadata?.ToAbstract();
}