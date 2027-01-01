using Android.OS;
using Firebase.Auth;
using Java.Lang;
using Java.Util.Concurrent;
using Plugin.Firebase.Auth.Internal;
using Plugin.Firebase.Auth.Platforms.Android.Extensions;
using NativePhoneAuthProvider = Firebase.Auth.PhoneAuthProvider;

namespace Plugin.Firebase.Auth.Platforms.Android.PhoneNumber;

public sealed class PhoneNumberAuth
{
    // the native SDK requires a timeout and has no default for it
    internal static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);

    private readonly PhoneNumberVerificationTracker<PhoneVerificationStateChangeCallbacks> _verifications =
        new(TimeProvider.System);

    /// <summary>
    /// Verifies a phone number like <see cref="IFirebaseAuth.VerifyPhoneNumberAsync(string)"/>, with the given activity.
    /// </summary>
    /// <param name="activity">The activity that the native SDK uses for app verification.</param>
    /// <param name="phoneNumber">The phone number to be verified.</param>
    /// <returns>What Firebase reported first.</returns>
    public Task<PhoneVerificationResult> VerifyPhoneNumberAsync(Activity activity, string phoneNumber)
    {
        return VerifyPhoneNumberAsync(() => activity, phoneNumber, DefaultTimeout);
    }

    /// <summary>
    /// Starts the verification on the main thread, where the native SDK delivers its callbacks.
    /// <paramref name="getActivity"/> runs there too, so a call from another thread uses the activity that is current
    /// when the verification starts. Every call reaches the native SDK. Without <paramref name="resendToken"/> it
    /// passes the callbacks of the number's current verification.
    /// </summary>
    internal Task<PhoneVerificationResult> VerifyPhoneNumberAsync(
        Func<Activity> getActivity,
        string phoneNumber,
        TimeSpan timeout,
        PhoneAuthResendToken? resendToken = null)
    {
        return StartOnMainThread(() => Start(getActivity(), phoneNumber, timeout, resendToken?.ToNative()));
    }

    /// <summary>
    /// Runs <paramref name="start"/> now if the caller is on the main thread, otherwise posts it there without waiting.
    /// </summary>
    internal static Task<T> StartOnMainThread<T>(Func<Task<T>> start)
    {
        var mainLooper = Looper.MainLooper!;
        return CallbackThreadStart.Run(
            // Looper.IsCurrentThread needs API 23
            isOnCallbackThread: mainLooper.Equals(Looper.MyLooper()),
            post: new Handler(mainLooper).Post,
            start
        );
    }

    private Task<PhoneVerificationResult> Start(
        Activity activity,
        string phoneNumber,
        TimeSpan timeout,
        NativePhoneAuthProvider.ForceResendingToken? forceResendingToken)
    {
        // the native SDK counts whole seconds
        var timeoutSeconds = (long) timeout.TotalSeconds;
        return _verifications.Start(
            phoneNumber,
            TimeSpan.FromSeconds(timeoutSeconds),
            forceResend: forceResendingToken is not null,
            createCallbacks: verification => new PhoneVerificationStateChangeCallbacks(
                onCodeSent: x => verification.OnCodeSent(x.VerificationId, x.forceResendingToken.ToAbstract()),
                onVerificationCompleted: credential => verification.OnVerificationCompleted(credential.ToAbstract()),
                onVerificationFailed: exception =>
                    verification.OnVerificationFailed(FirebaseAuthExceptionFactory.Create(exception)),
                onCodeAutoRetrievalTimeOut: _ => verification.OnTimeout()
            ),
            startNativeVerification: callbacks => {
                var options = PhoneAuthOptions
                    .NewBuilder()
                    .SetPhoneNumber(phoneNumber)
                    .SetTimeout(Long.ValueOf(timeoutSeconds), TimeUnit.Seconds!)
                    .SetActivity(activity)
                    .SetCallbacks(callbacks);
                if(forceResendingToken is not null) {
                    options.SetForceResendingToken(forceResendingToken);
                }
                NativePhoneAuthProvider.VerifyPhoneNumber(options.Build());
            });
    }
}
