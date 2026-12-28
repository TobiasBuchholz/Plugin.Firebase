#if ANDROID
using Plugin.Firebase.Auth.Platforms.Android.Extensions;
#elif IOS
using Plugin.Firebase.Auth.Platforms.iOS.Extensions;
#endif

namespace Plugin.Firebase.Auth;

/// <summary>
/// Creates credentials for the email address and password provider and for email link sign-in, like the native
/// <c>EmailAuthProvider</c>
/// (<see href="https://firebase.google.com/docs/reference/android/com/google/firebase/auth/EmailAuthProvider">Android</see>,
/// <see href="https://firebase.google.com/docs/reference/swift/firebaseauth/api/reference/Classes/EmailAuthProvider">iOS</see>).
/// </summary>
public static class EmailAuthProvider
{
    /// <summary>
    /// Creates a credential from an email address and password.
    /// </summary>
    /// <remarks>
    /// Android rejects an empty email address or password here. iOS accepts them, and the call that uses the credential
    /// fails.
    /// </remarks>
    /// <param name="email">The user's email address.</param>
    /// <param name="password">The user's password.</param>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseAuthException">
    /// Android: the native SDK rejects an argument.
    /// </exception>
    public static AuthCredential GetCredential(string email, string password)
    {
#if ANDROID
        return FirebaseAuthExceptionFactory.WrapCall(
            () => global::Firebase.Auth.EmailAuthProvider.GetCredential(email, password).ToAbstract()
        );
#elif IOS
        return global::Firebase.Auth.EmailAuthProvider.GetCredentialFromPassword(email, password).ToAbstract();
#else
        throw CrossFirebaseAuth.NotImplementedInReferenceAssembly();
#endif
    }

    /// <summary>
    /// Creates a credential from an email address and an email sign-in link.
    /// </summary>
    /// <remarks>
    /// Check the link with <see cref="IFirebaseAuth.IsSignInWithEmailLink"/> first. Android rejects a link that isn't a
    /// sign-in link here. iOS accepts it, and the native SDK then terminates the app when the credential is used.
    /// </remarks>
    /// <param name="email">The user's email address.</param>
    /// <param name="link">The email sign-in link.</param>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseAuthException">
    /// Android: the native SDK rejects an argument.
    /// </exception>
    public static AuthCredential GetCredentialWithLink(string email, string link)
    {
#if ANDROID
        return FirebaseAuthExceptionFactory.WrapCall(
            () => global::Firebase.Auth.EmailAuthProvider.GetCredentialWithLink(email, link).ToAbstract()
        );
#elif IOS
        return global::Firebase.Auth.EmailAuthProvider.GetCredentialFromLink(email, link).ToAbstract();
#else
        throw CrossFirebaseAuth.NotImplementedInReferenceAssembly();
#endif
    }
}
