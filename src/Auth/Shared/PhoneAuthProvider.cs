#if ANDROID
using Plugin.Firebase.Auth.Platforms.Android.Extensions;
#elif IOS
using Plugin.Firebase.Auth.Platforms.iOS.Extensions;
#endif

namespace Plugin.Firebase.Auth;

/// <summary>
/// Creates credentials for the phone number provider, like the native <c>PhoneAuthProvider</c>
/// (<see href="https://firebase.google.com/docs/reference/android/com/google/firebase/auth/PhoneAuthProvider">Android</see>,
/// <see href="https://firebase.google.com/docs/reference/swift/firebaseauth/api/reference/Classes/PhoneAuthProvider">iOS</see>).
/// </summary>
public static class PhoneAuthProvider
{
    /// <summary>
    /// Creates a credential from the ID of a phone number verification and the code sent for it.
    /// </summary>
    /// <remarks>
    /// Android rejects an empty verification ID or code here. iOS accepts them, and the call that uses the credential
    /// fails.
    /// </remarks>
    /// <param name="verificationId">The <see cref="PhoneVerificationResult.VerificationId"/> that <see cref="IFirebaseAuth.VerifyPhoneNumberAsync(string)"/> returned.</param>
    /// <param name="verificationCode">The code from the SMS.</param>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseAuthException">
    /// Android: the native SDK rejects an argument.
    /// </exception>
    public static AuthCredential GetCredential(string verificationId, string verificationCode)
    {
#if ANDROID
        return FirebaseAuthExceptionFactory.WrapCall(
            () => global::Firebase.Auth.PhoneAuthProvider.GetCredential(verificationId, verificationCode).ToAbstract()
        );
#elif IOS
        return global::Firebase.Auth.PhoneAuthProvider.DefaultInstance
            .GetCredential(verificationId, verificationCode)
            .ToAbstract();
#else
        throw CrossFirebaseAuth.NotImplementedInReferenceAssembly();
#endif
    }
}
