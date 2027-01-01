using Firebase.Auth;
using Plugin.Firebase.Core.Platforms.iOS.Extensions;
using NativeActionCodeSettings = Firebase.Auth.ActionCodeSettings;
using NativeAdditionalUserInfo = Firebase.Auth.AdditionalUserInfo;
using NativeAuthCredential = Firebase.Auth.AuthCredential;
using NativeUserMetadata = Firebase.Auth.UserMetadata;

namespace Plugin.Firebase.Auth.Platforms.iOS.Extensions;

/// <summary>
/// Provides extension methods for converting between native iOS Firebase Auth types and cross-platform types.
/// </summary>
public static class FirebaseAuthExtensions
{
    /// <summary>
    /// Converts a native iOS Firebase User to a cross-platform FirebaseUserWrapper.
    /// </summary>
    /// <param name="this">The native iOS Firebase User to convert.</param>
    /// <returns>A cross-platform FirebaseUserWrapper instance.</returns>
    public static FirebaseUserWrapper ToAbstract(this User @this)
    {
        return new FirebaseUserWrapper(@this);
    }

    /// <summary>
    /// Converts a native iOS AuthDataResult to a cross-platform AuthResult.
    /// </summary>
    /// <param name="this">The native iOS auth data result to convert.</param>
    /// <returns>A cross-platform AuthResult instance.</returns>
    public static AuthResult ToAbstract(this AuthDataResult @this)
    {
        return new AuthResult(
            @this.User.ToAbstract(),
            @this.AdditionalUserInfo?.ToAbstract(),
            @this.Credential?.ToAbstract()
        );
    }

    /// <summary>
    /// Converts native iOS additional user info to a cross-platform AdditionalUserInfo.
    /// </summary>
    /// <param name="this">The native iOS additional user info to convert.</param>
    /// <returns>A cross-platform AdditionalUserInfo instance.</returns>
    public static AdditionalUserInfo ToAbstract(this NativeAdditionalUserInfo @this)
    {
        return new AdditionalUserInfo(
            @this.IsNewUser,
            @this.ProviderId,
            @this.Profile?.ToDictionary()!,
            @this.Username
        );
    }

    /// <summary>
    /// Converts a native iOS Firebase IUserInfo to a cross-platform ProviderInfo.
    /// </summary>
    /// <param name="this">The native iOS Firebase user info to convert.</param>
    /// <returns>A cross-platform ProviderInfo instance.</returns>
    public static ProviderInfo ToAbstract(this IUserInfo @this)
    {
        return new ProviderInfo(
            @this.Uid,
            @this.ProviderId,
            @this.DisplayName,
            @this.Email,
            @this.PhoneNumber,
            @this.PhotoUrl?.AbsoluteString
        );
    }

    /// <summary>
    /// Converts cross-platform ActionCodeSettings to native iOS ActionCodeSettings.
    /// </summary>
    /// <param name="this">The cross-platform ActionCodeSettings to convert.</param>
    /// <returns>A native iOS ActionCodeSettings instance.</returns>
    public static NativeActionCodeSettings ToNative(this ActionCodeSettings @this)
    {
        var settings = new NativeActionCodeSettings();
        if(@this.Url is not null) {
            settings.Url = new NSUrl(@this.Url);
        }
        settings.HandleCodeInApp = @this.HandleCodeInApp;
        if(@this.IOSBundleId is not null) {
            settings.IOSBundleId = @this.IOSBundleId;
        }
        if(@this.AndroidPackageName is not null) {
            settings.SetAndroidPackageName(
                @this.AndroidPackageName,
                @this.AndroidInstallIfNotAvailable,
                @this.AndroidMinimumVersion
            );
        }
        return settings;
    }

    /// <summary>
    /// Wraps a native iOS credential for shared code.
    /// </summary>
    /// <param name="this">The native credential, for example one built with a token from another sign-in SDK.</param>
    /// <returns>A credential that holds the native one.</returns>
    public static AuthCredential ToAbstract(this NativeAuthCredential @this)
    {
        return new AuthCredential(@this, @this.Provider);
    }

    /// <summary>
    /// Returns the native iOS credential that <paramref name="this"/> holds.
    /// </summary>
    /// <param name="this">The credential to unwrap.</param>
    /// <returns>The native iOS credential.</returns>
    public static NativeAuthCredential ToNative(this AuthCredential @this)
    {
        return (NativeAuthCredential) @this.Native;
    }

    /// <summary>
    /// Converts native iOS Firebase UserMetadata to cross-platform UserMetadata.
    /// </summary>
    /// <param name="this">The native iOS Firebase user metadata to convert.</param>
    /// <returns>A cross-platform UserMetadata instance.</returns>
    public static UserMetadata ToAbstract(this NativeUserMetadata @this)
    {
        return new UserMetadata(
            @this.CreationDate?.ToDateTimeOffset() ?? DateTimeOffset.MinValue,
            @this.LastSignInDate?.ToDateTimeOffset() ?? DateTimeOffset.MinValue
        );
    }

    /// <summary>
    /// Converts native iOS Firebase AuthTokenResult to a cross-platform IAuthTokenResult.
    /// </summary>
    /// <param name="this">The native iOS Firebase auth token result to convert.</param>
    /// <returns>A cross-platform IAuthTokenResult wrapper.</returns>
    public static IAuthTokenResult ToAbstract(this AuthTokenResult @this)
    {
        return new AuthTokenResultWrapper(@this);
    }
}