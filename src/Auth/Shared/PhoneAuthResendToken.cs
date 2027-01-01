namespace Plugin.Firebase.Auth;

/// <summary>
/// Holds the native
/// <see href="https://firebase.google.com/docs/reference/android/com/google/firebase/auth/PhoneAuthProvider.ForceResendingToken">ForceResendingToken</see>
/// that Android delivers with a sent code, so that shared code can request a new one.
/// </summary>
/// <remarks>
/// Get one from <see cref="PhoneVerificationResult.ResendToken"/>. In Android code, <c>ToAbstract()</c> and
/// <c>ToNative()</c> in <c>Plugin.Firebase.Auth.Platforms.Android.Extensions</c> convert from and to the native token.
/// </remarks>
public sealed class PhoneAuthResendToken
{
    internal PhoneAuthResendToken(object native)
    {
        Native = native;
    }

    /// <summary>
    /// The native token: a <c>Firebase.Auth.PhoneAuthProvider.ForceResendingToken</c> of the Android binding.
    /// </summary>
    internal object Native { get; }
}
