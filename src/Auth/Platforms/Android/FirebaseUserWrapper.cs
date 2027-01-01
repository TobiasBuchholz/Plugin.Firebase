using Android.Gms.Extensions;
using Android.Runtime;
using Firebase.Auth;
using Plugin.Firebase.Auth.Platforms.Android.Extensions;
using Uri = Android.Net.Uri;
using NativeProfileChangeRequest = Firebase.Auth.UserProfileChangeRequest;
using ProfileChangeRequest = Plugin.Firebase.Auth.UserProfileChangeRequest;

namespace Plugin.Firebase.Auth.Platforms.Android;

public sealed class FirebaseUserWrapper : IFirebaseUser, IUserProfileChangeRequestHandler
{
    private readonly FirebaseUser _wrapped;

    public FirebaseUserWrapper(FirebaseUser firebaseUser)
    {
        _wrapped = firebaseUser;
    }

    public override string ToString()
    {
        return $"[{nameof(FirebaseUserWrapper)}: {nameof(Uid)}={Uid}, {nameof(Email)}={Email}]";
    }

    public Task UpdateEmailAsync(string email)
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _wrapped.UpdateEmailAsync(email));
    }

    public Task UpdatePasswordAsync(string password)
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _wrapped.UpdatePasswordAsync(password));
    }

    public async Task<IFirebaseUser> LinkWithCredentialAsync(AuthCredential credential)
    {
        var authResult = await FirebaseAuthExceptionFactory.Wrap(
            () => _wrapped.LinkWithCredentialAsync(credential.ToNative())
        );
        return FirebaseAuthInvariant.EnsureNotNull(
            authResult.User,
            "Firebase Auth returned a null user after linking a credential."
        ).ToAbstract(authResult.AdditionalUserInfo);
    }

    public async Task<IFirebaseUser> ReauthenticateAsync(AuthCredential credential)
    {
        var authResult = await FirebaseAuthExceptionFactory.Wrap(
            () => _wrapped.ReauthenticateAndRetrieveDataAsync(credential.ToNative())
        );
        return FirebaseAuthInvariant.EnsureNotNull(
            authResult.User,
            "Firebase Auth returned a null user after reauthentication."
        ).ToAbstract(authResult.AdditionalUserInfo);
    }

    public Task ReloadAsync()
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _wrapped.ReloadAsync());
    }

    public Task UpdatePhoneNumberAsync(AuthCredential credential)
    {
        return FirebaseAuthExceptionFactory.Wrap(
            () => _wrapped.UpdatePhoneNumberAsync(GetNativePhoneCredential(credential))
        );
    }

    private static PhoneAuthCredential GetNativePhoneCredential(AuthCredential credential)
    {
        return credential.ToNative() as PhoneAuthCredential
            ?? throw new ArgumentException("The credential must be a phone credential.", nameof(credential));
    }

    public Task UpdateProfileAsync(ProfileChangeRequest request)
    {
        var builder = new NativeProfileChangeRequest.Builder();
        if(request.UpdatesDisplayName) {
            builder.SetDisplayName(request.DisplayName);
        }
        if(request.UpdatesPhotoUrl) {
            builder.SetPhotoUri(request.PhotoUrl == null ? null : Uri.Parse(request.PhotoUrl));
        }

        var nativeRequest = builder.Build();
        return FirebaseAuthExceptionFactory.Wrap(() => _wrapped.UpdateProfileAsync(nativeRequest));
    }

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

    public Task SendEmailVerificationAsync(ActionCodeSettings? actionCodeSettings = null)
    {
        return FirebaseAuthExceptionFactory.Wrap(
            () => _wrapped.SendEmailVerificationAsync(actionCodeSettings?.ToNative()!)
        );
    }

    public Task UnlinkAsync(string providerId)
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _wrapped.UnlinkAsync(providerId));
    }

    public Task DeleteAsync()
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _wrapped.DeleteAsync());
    }

    public async Task<IAuthTokenResult> GetIdTokenResultAsync(bool forceRefresh = false)
    {
        var result = await FirebaseAuthExceptionFactory.Wrap(
            async () => (await _wrapped.GetIdToken(forceRefresh)).JavaCast<GetTokenResult>()
        );
        return result.ToAbstract();
    }

    public string Uid => _wrapped.Uid;
    public string? DisplayName => _wrapped.DisplayName;
    public string? Email => _wrapped.Email;
    public string? PhotoUrl => _wrapped.PhotoUrl?.ToString();
    public string ProviderId => _wrapped.ProviderId;
    public bool IsEmailVerified => _wrapped.IsEmailVerified;
    public bool IsAnonymous => _wrapped.IsAnonymous;
    public IEnumerable<ProviderInfo>? ProviderInfos =>
        _wrapped.ProviderData?.Select(x => x.ToAbstract());
    public UserMetadata? Metadata => _wrapped.Metadata?.ToAbstract();
}