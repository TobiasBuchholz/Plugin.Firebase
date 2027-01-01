using System.Runtime.Versioning;

namespace Plugin.Firebase.Auth;

/// <summary>
/// What Firebase reported for a phone number verification.
/// </summary>
public sealed class PhoneVerificationResult
{
    internal PhoneVerificationResult(
        string? verificationId,
        PhoneAuthResendToken? resendToken = null,
        Task<AuthCredential?>? retrievedCredential = null)
    {
        VerificationId = verificationId;
#pragma warning disable CA1416 // null on iOS
        ResendToken = resendToken;
        RetrievedCredential = retrievedCredential;
#pragma warning restore CA1416
    }

    /// <summary>
    /// The ID to pass to <see cref="PhoneAuthProvider.GetCredential"/> together with the code from the SMS. <c>null</c>
    /// if Android verified the number without sending a code. <see cref="RetrievedCredential"/> then has the credential.
    /// </summary>
    public string? VerificationId { get; }

    /// <summary>
    /// The token that requests a new code for the number. <c>null</c> if no code was sent, and on iOS.
    /// </summary>
    [SupportedOSPlatform("android")]
    public PhoneAuthResendToken? ResendToken { get; }

    /// <summary>
    /// A task for the credential that Android creates itself, by verifying the number without a code or by reading the
    /// SMS. <c>null</c> on iOS.
    /// </summary>
    /// <remarks>
    /// Completes with the credential when the native SDK calls <c>onVerificationCompleted</c>. Completes with
    /// <c>null</c> when the native SDK reports the timeout or a failure, when the timeout passed to the native SDK has
    /// elapsed since the call that started the verification, or when a call with a resend token replaces the
    /// verification.
    /// </remarks>
    [SupportedOSPlatform("android")]
    public Task<AuthCredential?>? RetrievedCredential { get; }
}
