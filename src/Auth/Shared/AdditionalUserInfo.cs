namespace Plugin.Firebase.Auth;

/// <summary>
/// Additional information about the user of an <see cref="AuthResult"/>. Mirrors the native
/// <see href="https://firebase.google.com/docs/reference/android/com/google/firebase/auth/AdditionalUserInfo">AdditionalUserInfo</see>
/// on Android and
/// <see href="https://firebase.google.com/docs/reference/swift/firebaseauth/api/reference/Classes/AdditionalUserInfo">AdditionalUserInfo</see>
/// on iOS.
/// </summary>
public sealed class AdditionalUserInfo
{
    /// <summary>
    /// Creates a new <c>AdditionalUserInfo</c> instance.
    /// </summary>
    /// <param name="isNewUser">Whether the user is new.</param>
    /// <param name="providerId">The ID of the identity provider.</param>
    /// <param name="profile">The profile data from the identity provider.</param>
    /// <param name="username">The username at the identity provider.</param>
    public AdditionalUserInfo(
        bool isNewUser,
        string? providerId = null,
        IDictionary<string, object?>? profile = null,
        string? username = null)
    {
        IsNewUser = isNewUser;
        ProviderId = providerId;
        Profile = profile;
        Username = username;
    }

    /// <summary>
    /// Gets whether the user is new.
    /// </summary>
    public bool IsNewUser { get; }

    /// <summary>
    /// Gets the ID of the identity provider, for example <c>google.com</c>.
    /// </summary>
    /// <remarks>
    /// Without data from an identity provider, for example after a sign-in with an email address and password, it is
    /// <c>null</c> on Android. iOS returns the ID of the sign-in provider, such as <c>password</c> or <c>phone</c>, and
    /// an empty string after an anonymous or custom token sign-in.
    /// </remarks>
    public string? ProviderId { get; }

    /// <summary>
    /// Gets the profile data from the identity provider, or <c>null</c> when there is none.
    /// </summary>
    /// <remarks>
    /// The values are converted like <see cref="IAuthTokenResult.Claims"/>: strings, booleans, numbers, lists,
    /// dictionaries and <c>null</c>. The .NET type of a number depends on the platform.
    /// </remarks>
    public IDictionary<string, object?>? Profile { get; }

    /// <summary>
    /// Gets the username at the identity provider, for example for GitHub and Twitter, or <c>null</c>.
    /// </summary>
    public string? Username { get; }
}
