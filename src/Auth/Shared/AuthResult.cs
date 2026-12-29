namespace Plugin.Firebase.Auth;

/// <summary>
/// The result of a sign-in, link or reauthentication. Mirrors the native
/// <see href="https://firebase.google.com/docs/reference/android/com/google/firebase/auth/AuthResult">AuthResult</see>
/// on Android and
/// <see href="https://firebase.google.com/docs/reference/swift/firebaseauth/api/reference/Classes/AuthDataResult">AuthDataResult</see>
/// on iOS.
/// </summary>
public sealed class AuthResult
{
    /// <summary>
    /// Creates a new <c>AuthResult</c> instance.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="additionalUserInfo">The additional user info.</param>
    /// <param name="credential">The credential.</param>
    public AuthResult(
        IFirebaseUser? user,
        AdditionalUserInfo? additionalUserInfo = null,
        AuthCredential? credential = null)
    {
        User = user;
        AdditionalUserInfo = additionalUserInfo;
        Credential = credential;
    }

    /// <summary>
    /// Gets the user. The native SDK declares it nullable on Android. On iOS it is never <c>null</c>.
    /// </summary>
    public IFirebaseUser? User { get; }

    /// <summary>
    /// Gets the additional user info.
    /// </summary>
    /// <remarks>
    /// On iOS it is <c>null</c> after linking an email or phone credential, and after an anonymous sign-in that returns the
    /// anonymous user who is already signed in.
    /// </remarks>
    public AdditionalUserInfo? AdditionalUserInfo { get; }

    /// <summary>
    /// Gets the credential the identity provider returned, or <c>null</c> when the native result has none, for example
    /// after a sign-in with an email address, a phone number or a custom token.
    /// </summary>
    public AuthCredential? Credential { get; }
}
