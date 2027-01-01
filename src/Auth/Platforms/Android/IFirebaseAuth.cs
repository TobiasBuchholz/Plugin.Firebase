using Firebase.Auth;

namespace Plugin.Firebase.Auth;

public partial interface IFirebaseAuth
{
    /// <summary>
    /// Signs in using a native Firebase Auth credential.
    /// </summary>
    /// <param name="credential">The native Android Firebase Auth credential.</param>
    /// <returns>The signed in <c>IFirebaseUser</c> object.</returns>
    /// <remarks>
    /// Create the credential before calling this method. Android's <c>EmailAuthProvider.GetCredential</c>
    /// throws <c>Java.Lang.IllegalArgumentException</c> directly for an empty email or password.
    /// Only failures during sign-in are wrapped by this method.
    /// </remarks>
    /// <exception cref="NotSupportedException">
    /// Thrown by an implementation that does not provide this method. The plugin's own implementation does.
    /// </exception>
    Task<IFirebaseUser> SignInWithCredentialAsync(AuthCredential credential)
        => throw new NotSupportedException("This IFirebaseAuth implementation does not implement SignInWithCredentialAsync.");

    /// <summary>
    /// Links the signed in user with a native Firebase Auth credential.
    /// </summary>
    /// <param name="credential">The native Android Firebase Auth credential.</param>
    /// <returns>The signed in <c>IFirebaseUser</c> object.</returns>
    /// <exception cref="NotSupportedException">
    /// Thrown by an implementation that does not provide this method. The plugin's own implementation does.
    /// </exception>
    Task<IFirebaseUser> LinkWithCredentialAsync(AuthCredential credential)
        => throw new NotSupportedException("This IFirebaseAuth implementation does not implement LinkWithCredentialAsync.");
}