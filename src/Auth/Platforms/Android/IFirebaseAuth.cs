using Firebase.Auth;

namespace Plugin.Firebase.Auth;

public partial interface IFirebaseAuth
{
    /// <summary>
    /// Signs in using a native Firebase Auth credential.
    /// </summary>
    /// <param name="credential">The native Android Firebase Auth credential.</param>
    /// <returns>The signed in <c>IFirebaseUser</c> object.</returns>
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

    /// <summary>
    /// Verifies a phone number like <see cref="VerifyPhoneNumberAsync(string)"/>, with the native resend token in and
    /// out, as in the native <c>PhoneAuthProvider.verifyPhoneNumber</c>.
    /// </summary>
    /// <remarks>
    /// With a token, Firebase starts a new verification and sends a new code. If an earlier call for the number is still
    /// pending, its task is canceled, because Firebase reports nothing further to it. Until the new code is sent,
    /// sign-in keeps using the previous one.
    /// </remarks>
    /// <param name="phoneNumber">The phone number to be verified.</param>
    /// <param name="forceResendingToken">
    /// The token an earlier call for this number returned, to request a new code, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The token Firebase delivered with the sent code, or <c>null</c> if the call completed without one.
    /// </returns>
    /// <exception cref="NotSupportedException">
    /// Thrown by an implementation that does not provide this method. The plugin's own implementation does.
    /// </exception>
    Task<PhoneAuthProvider.ForceResendingToken?> VerifyPhoneNumberAsync(
        string phoneNumber,
        PhoneAuthProvider.ForceResendingToken? forceResendingToken)
        => throw new NotSupportedException("This IFirebaseAuth implementation does not implement VerifyPhoneNumberAsync with a resend token.");
}