using Firebase.Auth;
using NativeActionCodeSettings = Firebase.Auth.ActionCodeSettings;
using NativeAuthCredential = Firebase.Auth.AuthCredential;
using NativePhoneAuthProvider = Firebase.Auth.PhoneAuthProvider;

namespace Plugin.Firebase.Auth.Platforms.Android.Extensions;

public static class FirebaseAuthExtensions
{
    public static FirebaseUserWrapper ToAbstract(this FirebaseUser @this)
    {
        return new FirebaseUserWrapper(@this);
    }

    public static AuthResult ToAbstract(this IAuthResult @this)
    {
        return new AuthResult(
            @this.User?.ToAbstract(),
            @this.AdditionalUserInfo?.ToAbstract(),
            @this.Credential?.ToAbstract()
        );
    }

    public static AdditionalUserInfo ToAbstract(this IAdditionalUserInfo @this)
    {
        return new AdditionalUserInfo(
            @this.IsNewUser,
            @this.ProviderId,
            @this.Profile?.ToDictionary()!,
            @this.Username
        );
    }

    public static ProviderInfo ToAbstract(this IUserInfo @this)
    {
        return new ProviderInfo(
            @this.Uid,
            @this.ProviderId,
            @this.DisplayName,
            @this.Email,
            @this.PhoneNumber,
            @this.PhotoUrl?.ToString()
        );
    }

    public static NativeActionCodeSettings? ToNative(this ActionCodeSettings @this)
    {
        var builder = NativeActionCodeSettings.NewBuilder();

        if(@this.Url is not null) {
            builder.SetUrl(@this.Url);
        }

        builder.SetHandleCodeInApp(@this.HandleCodeInApp);
        builder.SetIOSBundleId(@this.IOSBundleId);

        if(@this.AndroidPackageName is not null) {
            builder.SetAndroidPackageName(
                @this.AndroidPackageName,
                @this.AndroidInstallIfNotAvailable,
                @this.AndroidMinimumVersion
            );
        }

        return builder.Build();
    }

    /// <summary>
    /// Wraps a native Android credential for shared code.
    /// </summary>
    /// <param name="this">The native credential, for example one built with a token from another sign-in SDK.</param>
    public static AuthCredential ToAbstract(this NativeAuthCredential @this)
    {
        return new AuthCredential(@this, @this.Provider, @this.SignInMethod);
    }

    /// <summary>
    /// Returns the native Android credential that <paramref name="this"/> holds.
    /// </summary>
    /// <param name="this">The credential to unwrap.</param>
    public static NativeAuthCredential ToNative(this AuthCredential @this)
    {
        return (NativeAuthCredential) @this.Native;
    }

    /// <summary>
    /// Wraps a native Android resend token for shared code.
    /// </summary>
    /// <param name="this">The native token.</param>
    public static PhoneAuthResendToken ToAbstract(this NativePhoneAuthProvider.ForceResendingToken @this)
    {
        return new PhoneAuthResendToken(@this);
    }

    /// <summary>
    /// Returns the native Android resend token that <paramref name="this"/> holds.
    /// </summary>
    /// <param name="this">The token to unwrap.</param>
    public static NativePhoneAuthProvider.ForceResendingToken ToNative(this PhoneAuthResendToken @this)
    {
        return (NativePhoneAuthProvider.ForceResendingToken) @this.Native;
    }

    public static UserMetadata ToAbstract(this IFirebaseUserMetadata @this)
    {
        return new UserMetadata(
            DateTimeOffset.FromUnixTimeMilliseconds(@this.CreationTimestamp),
            DateTimeOffset.FromUnixTimeMilliseconds(@this.LastSignInTimestamp)
        );
    }

    public static IAuthTokenResult ToAbstract(this GetTokenResult @this)
    {
        return new AuthTokenResultWrapper(@this);
    }
}