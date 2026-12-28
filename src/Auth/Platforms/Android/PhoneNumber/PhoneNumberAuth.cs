using Android.OS;
using Firebase.Auth;
using Java.Lang;
using Java.Util.Concurrent;
using Plugin.Firebase.Auth.Internal;
using NativePhoneAuthProvider = Firebase.Auth.PhoneAuthProvider;

namespace Plugin.Firebase.Auth.Platforms.Android.PhoneNumber;

public sealed class PhoneNumberAuth
{
    // passed to the native SDK, which has no default for it, and used as the deadline of the task
    private const long TimeoutSeconds = 60;

    private readonly PhoneNumberVerificationTracker<
        PhoneAuthCredential,
        NativePhoneAuthProvider.ForceResendingToken,
        PhoneVerificationStateChangeCallbacks
    > _verifications = new(TimeProvider.System, TimeSpan.FromSeconds(TimeoutSeconds));

    public Task VerifyPhoneNumberAsync(Activity activity, string phoneNumber)
    {
        return VerifyPhoneNumberAsync(() => activity, phoneNumber);
    }

    /// <summary>
    /// Starts the verification on the main thread, where the native SDK delivers its callbacks.
    /// <paramref name="getActivity"/> runs there too, so a call from another thread uses the activity that is current
    /// when the verification starts. Every call reaches the native SDK. Without
    /// <paramref name="forceResendingToken"/> it passes the callbacks of the number's current verification.
    /// </summary>
    internal Task<NativePhoneAuthProvider.ForceResendingToken?> VerifyPhoneNumberAsync(
        Func<Activity> getActivity,
        string phoneNumber,
        NativePhoneAuthProvider.ForceResendingToken? forceResendingToken = null)
    {
        var callOrder = _verifications.NextCallOrder();
        return StartOnMainThread(() => Start(getActivity(), phoneNumber, forceResendingToken, callOrder));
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

    private Task<NativePhoneAuthProvider.ForceResendingToken?> Start(
        Activity activity,
        string phoneNumber,
        NativePhoneAuthProvider.ForceResendingToken? forceResendingToken,
        long callOrder)
    {
        return _verifications.Start(
            phoneNumber,
            forceResend: forceResendingToken is not null,
            createCallbacks: verification => new PhoneVerificationStateChangeCallbacks(
                onCodeSent: x => verification.OnCodeSent(x.VerificationId, x.forceResendingToken),
                onVerificationCompleted: verification.OnVerificationCompleted,
                onVerificationFailed: exception =>
                    verification.OnVerificationFailed(FirebaseAuthExceptionFactory.Create(exception)),
                onCodeAutoRetrievalTimeOut: _ => verification.OnTimeout()
            ),
            startNativeVerification: callbacks => {
                var options = PhoneAuthOptions
                    .NewBuilder()
                    .SetPhoneNumber(phoneNumber)
                    .SetTimeout(Long.ValueOf(TimeoutSeconds), TimeUnit.Seconds!)
                    .SetActivity(activity)
                    .SetCallbacks(callbacks);
                if(forceResendingToken is not null) {
                    options.SetForceResendingToken(forceResendingToken);
                }
                NativePhoneAuthProvider.VerifyPhoneNumber(options.Build());
            },
            callOrder);
    }

    public Task<PhoneAuthCredential> GetCredentialAsync(string verificationCode)
    {
        return Task.FromResult(
            _verifications.GetCredential(verificationCode, NativePhoneAuthProvider.GetCredential)
        );
    }
}