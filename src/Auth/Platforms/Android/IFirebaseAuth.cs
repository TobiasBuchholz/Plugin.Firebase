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
    /// Returns the native resend token of the last code sent to a phone number.
    /// </summary>
    /// <param name="phoneNumber">The phone number, exactly as passed to <see cref="VerifyPhoneNumberAsync(string)"/>.</param>
    /// <returns>The native token, or <c>null</c> until a code was sent to that number.</returns>
    /// <exception cref="NotSupportedException">
    /// Thrown by an implementation that does not provide this method. The plugin's own implementation does.
    /// </exception>
    PhoneAuthProvider.ForceResendingToken? GetForceResendingToken(string phoneNumber)
        => throw new NotSupportedException("This IFirebaseAuth implementation does not implement GetForceResendingToken.");

    /// <summary>
    /// Requests a new verification code for a phone number that already received one.
    /// </summary>
    /// <remarks>
    /// Every call starts a new native verification. The task completes and fails as described for
    /// <see cref="VerifyPhoneNumberAsync(string)"/>. Until the new code is sent, sign-in keeps using the previous code.
    /// </remarks>
    /// <param name="phoneNumber">The phone number to be verified.</param>
    /// <param name="forceResendingToken">The native token from <see cref="GetForceResendingToken"/>.</param>
    /// <exception cref="NotSupportedException">
    /// Thrown by an implementation that does not provide this method. The plugin's own implementation does.
    /// </exception>
    Task VerifyPhoneNumberAsync(string phoneNumber, PhoneAuthProvider.ForceResendingToken forceResendingToken)
        => throw new NotSupportedException("This IFirebaseAuth implementation does not implement VerifyPhoneNumberAsync with a resend token.");
}