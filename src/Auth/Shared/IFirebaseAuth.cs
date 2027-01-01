using System.Runtime.Versioning;

namespace Plugin.Firebase.Auth;

/// <summary>
/// Manages authentication for Firebase apps.
/// </summary>
public interface IFirebaseAuth : IDisposable
{
    /// <summary>
    /// Verifies a phone number by sending a code to it, for signing in, linking or updating the phone number.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The task completes when the code has been sent. Create a credential from the returned ID and the code with
    /// <see cref="PhoneAuthProvider.GetCredential"/>, and pass it to <see cref="SignInWithCredentialAsync"/>,
    /// <see cref="IFirebaseUser.LinkWithCredentialAsync"/> or <see cref="IFirebaseUser.UpdatePhoneNumberAsync"/>. The
    /// task faults with
    /// <see cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseAuthException"/> when verification fails.
    /// </para>
    /// <para>
    /// iOS starts a new request on every call. On Android every call reaches the native
    /// <see href="https://firebase.google.com/docs/reference/android/com/google/firebase/auth/PhoneAuthProvider">PhoneAuthProvider</see>
    /// with a timeout of 60 seconds. The overload with a timeout takes a different one.
    /// </para>
    /// <para>
    /// Android: until the number's verification completes, fails or times out, a repeat call sends no new SMS and gets
    /// that verification's task, pending or completed, with the earlier verification ID. This also holds after a
    /// sign-in has used the ID, and Firebase rejects a used ID as invalid. To get a new code, pass the
    /// <see cref="PhoneVerificationResult.ResendToken"/> to the overload that takes it.
    /// </para>
    /// <para>
    /// Android: Firebase can report nothing at all, for example if the activity stops before the code is sent. The task
    /// then faults with <see cref="TimeoutException"/> when the timeout has elapsed since the call that started the
    /// verification. That time includes app verification, such as a reCAPTCHA challenge. After a missed answer Firebase
    /// accepts no new request for the number for about 120 seconds, and calls in that time fault with
    /// <see cref="TimeoutException"/> too.
    /// </para>
    /// <para>
    /// Android: the task also completes if Firebase verifies the number without sending a code. The result then has no
    /// <see cref="PhoneVerificationResult.VerificationId"/>, and <see cref="PhoneVerificationResult.RetrievedCredential"/>
    /// has the credential.
    /// </para>
    /// <para>
    /// Android delivers the verification callbacks on the main thread, and the plugin starts the native verification
    /// there too. A call from another thread returns its task right away and the verification starts once the main
    /// thread is free, with the activity that is current then. Await the task instead of blocking the UI thread on it
    /// (for example with <c>Wait()</c> or <c>Result</c>), which deadlocks.
    /// </para>
    /// </remarks>
    /// <param name="phoneNumber">The phone number to be verified.</param>
    /// <returns>The verification ID, and on Android the resend token and the credential Android retrieves itself.</returns>
    Task<PhoneVerificationResult> VerifyPhoneNumberAsync(string phoneNumber);

    /// <summary>
    /// Verifies a phone number like <see cref="VerifyPhoneNumberAsync(string)"/>, with the timeout and resend token of
    /// the native
    /// <see href="https://firebase.google.com/docs/reference/android/com/google/firebase/auth/PhoneAuthOptions.Builder">PhoneAuthOptions</see>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// With a token, Firebase starts a new verification and sends a new code. If the task of the verification it
    /// replaces is still pending, it is canceled, because Firebase reports nothing further to it.
    /// Wait for a call with a token to complete before making the next one. If two follow each other at once, Firebase
    /// can report both codes to the first, and the second then faults with <see cref="TimeoutException"/>.
    /// </para>
    /// <para>
    /// Without a token, a call for a number whose verification hasn't ended gets that verification's task, also if its
    /// timeout is different. The timeout of the call that started the verification still applies.
    /// </para>
    /// </remarks>
    /// <param name="phoneNumber">The phone number to be verified.</param>
    /// <param name="timeout">
    /// How long Android waits for the SMS to read the code itself, in whole seconds. The native SDK rejects values over
    /// 120 seconds. It is also the time after which a verification without a native answer faults with
    /// <see cref="TimeoutException"/>. <see cref="TimeSpan.Zero"/> turns off SMS retrieval; the task then faults after
    /// 60 seconds without an answer.
    /// </param>
    /// <param name="resendToken">
    /// The <see cref="PhoneVerificationResult.ResendToken"/> of an earlier call for this number, to request a new code,
    /// or <c>null</c>.
    /// </param>
    /// <returns>The verification ID, the resend token and the credential Android retrieves itself.</returns>
    /// <exception cref="NotSupportedException">Thrown on iOS.</exception>
    [SupportedOSPlatform("android")]
    Task<PhoneVerificationResult> VerifyPhoneNumberAsync(
        string phoneNumber,
        TimeSpan timeout,
        PhoneAuthResendToken? resendToken = null);

    /// <summary>
    /// Tries to create a new user account with the given email address and password. If successful, it also signs the user in into the app.
    /// </summary>
    /// <param name="email">The user’s email address.</param>
    /// <param name="password">The user’s password.</param>
    /// <returns>The signed in <c>IFirebaseUser</c> object.</returns>
    Task<IFirebaseUser> CreateUserAsync(string email, string password);

    /// <summary>
    /// Asynchronously signs in to Firebase with the given Auth token.
    /// </summary>
    /// <param name="token">A self-signed custom auth token.</param>
    /// <returns>The signed in <c>IFirebaseUser</c> object.</returns>
    Task<IFirebaseUser> SignInWithCustomTokenAsync(string token);

    /// <summary>
    /// Signs in with a credential.
    /// </summary>
    /// <param name="credential">
    /// The credential, for example from <see cref="EmailAuthProvider"/> or <see cref="PhoneAuthProvider"/>.
    /// </param>
    /// <returns>The signed in <c>IFirebaseUser</c> object.</returns>
    Task<IFirebaseUser> SignInWithCredentialAsync(AuthCredential credential);

    /// <summary>
    /// Signs in using an email address and password.
    /// </summary>
    /// <param name="email">The user’s email address.</param>
    /// <param name="password">The user’s password.</param>
    /// <returns>The signed in <c>IFirebaseUser</c> object.</returns>
    Task<IFirebaseUser> SignInWithEmailAndPasswordAsync(string email, string password);

    /// <summary>
    /// Signs in using an email address and email sign-in link.
    /// </summary>
    /// <param name="email">The user’s email address.</param>
    /// <param name="link">The email sign-in link.</param>
    /// <returns>The signed in <c>IFirebaseUser</c> object.</returns>
    Task<IFirebaseUser> SignInWithEmailLinkAsync(string email, string link);

    /// <summary>
    /// Asynchronously creates and becomes an anonymous user. If there is already an anonymous user signed in, that user will
    /// be returned instead. If there is any other existing user signed in, that user will be signed out.
    /// </summary>
    /// <returns>The signed in <c>IFirebaseUser</c> object.</returns>
    Task<IFirebaseUser> SignInAnonymouslyAsync();

    /// <summary>
    /// Sends a sign in with email link to provided email address.
    /// </summary>
    /// <param name="toEmail">The email address of the user.</param>
    /// <param name="actionCodeSettings">An <c>ActionCodeSettings</c> object containing settings related to handling action codes.</param>
    Task SendSignInLink(string toEmail, ActionCodeSettings actionCodeSettings);

    /// <summary>
    /// Signs out the current user.
    /// </summary>
    Task SignOutAsync();

    /// <summary>
    /// Checks if link is an email sign-in link.
    /// </summary>
    /// <param name="link">The email sign-in link.</param>
    bool IsSignInWithEmailLink(string link);

    /// <summary>
    /// Sends authenticated user an email with a link to reset his password.
    /// </summary>
    Task SendPasswordResetEmailAsync();

    /// <summary>
    /// Sends registered user an email with a link to reset his password.
    /// </summary>
    /// <param name="email">The registered user email.</param>
    Task SendPasswordResetEmailAsync(string email);

    /// <summary>
    /// Sets the language used by Firebase Auth for user-facing flows such as Auth-generated emails/SMS (password reset, email verification, phone auth).
    /// Call this before invoking an API that triggers the flow, then reset by calling <see cref="UseAppLanguage"/>.
    /// </summary>
    /// <param name="value">A BCP-47 language code (e.g. "fr", "en-GB"), or null to clear.</param>
    string? LanguageCode { set; }

    /// <summary>
    /// Uses the app language for Firebase Auth user-facing flows.
    /// </summary>
    void UseAppLanguage();

    /// <summary>
    /// Modify this FirebaseAuth instance to communicate with the Firebase Authentication emulator.
    /// Note: this must be called before this instance has been used to do any operations.
    /// </summary>
    /// <param name="host">The emulator host (for example, 10.0.2.2 on android and localhost on iOS)</param>
    /// <param name="port">The emulator port (for example, 9099)</param>
    void UseEmulator(string host, int port);

    /// <summary>
    /// Registers a listener for authentication state changes.
    /// </summary>
    /// <param name="listener">Action invoked.</param>
    /// <returns>A token that detaches the listener when disposed.</returns>
    IDisposable AddAuthStateListener(Action<IFirebaseAuth> listener);

    /// <summary>
    /// The currently signed in <c>IFirebaseUser</c> object or <c>null</c> if the user is signed out.
    /// </summary>
    IFirebaseUser? CurrentUser { get; }
}