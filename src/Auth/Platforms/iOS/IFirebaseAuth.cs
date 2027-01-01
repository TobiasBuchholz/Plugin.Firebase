using Firebase.Auth;

namespace Plugin.Firebase.Auth;

public partial interface IFirebaseAuth
{
    /// <summary>
    /// Signs in using a native Firebase Auth credential.
    /// </summary>
    /// <param name="credential">The native iOS Firebase Auth credential.</param>
    /// <returns>The signed in <c>IFirebaseUser</c> object.</returns>
    /// <remarks>
    /// <c>EmailAuthProvider.GetCredentialFromPassword</c> creates the credential before sign-in.
    /// This method wraps sign-in errors reported by Firebase as <c>NSError</c>.
    /// </remarks>
    /// <exception cref="NotSupportedException">
    /// Thrown by an implementation that does not provide this method. The plugin's own implementation does.
    /// </exception>
    Task<IFirebaseUser> SignInWithCredentialAsync(AuthCredential credential)
        => throw new NotSupportedException("This IFirebaseAuth implementation does not implement SignInWithCredentialAsync.");

    /// <summary>
    /// Links the signed in user with a native Firebase Auth credential.
    /// </summary>
    /// <param name="credential">The native iOS Firebase Auth credential.</param>
    /// <returns>The signed in <c>IFirebaseUser</c> object.</returns>
    /// <exception cref="NotSupportedException">
    /// Thrown by an implementation that does not provide this method. The plugin's own implementation does.
    /// </exception>
    Task<IFirebaseUser> LinkWithCredentialAsync(AuthCredential credential)
        => throw new NotSupportedException("This IFirebaseAuth implementation does not implement LinkWithCredentialAsync.");
}