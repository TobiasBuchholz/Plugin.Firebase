using Android.OS;
using Firebase.Auth;
using Java.Lang;
using Java.Util.Concurrent;
using Plugin.Firebase.Auth.Internal;

namespace Plugin.Firebase.Auth.Platforms.Android.PhoneNumber;

public sealed class PhoneNumberAuth
{
    private readonly PhoneNumberVerificationTracker<PhoneAuthCredential, PhoneAuthProvider.ForceResendingToken>
        _verifications = new();

    public Task VerifyPhoneNumberAsync(Activity activity, string phoneNumber)
    {
        return VerifyPhoneNumberAsync(() => activity, phoneNumber);
    }

    /// <summary>
    /// Starts the verification on the main thread, where the native SDK delivers its callbacks.
    /// <paramref name="getActivity"/> runs there too, so a call from another thread uses the activity that is current
    /// when the verification starts. Every call reaches the native SDK, which decides whether it starts a new
    /// verification or joins the one it has for the number. With <paramref name="forceResendingToken"/> it always
    /// starts a new one.
    /// </summary>
    internal Task<PhoneAuthProvider.ForceResendingToken?> VerifyPhoneNumberAsync(
        Func<Activity> getActivity,
        string phoneNumber,
        PhoneAuthProvider.ForceResendingToken? forceResendingToken = null)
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

    private Task<PhoneAuthProvider.ForceResendingToken?> Start(
        Activity activity,
        string phoneNumber,
        PhoneAuthProvider.ForceResendingToken? forceResendingToken,
        long callOrder)
    {
        return _verifications.Start(phoneNumber, forceResend: forceResendingToken is not null, verification => {
            // Each native call gets its own callbacks. The native SDK reports to those of a joined call only if it
            // dropped the earlier ones.
            var callbacks = new PhoneVerificationStateChangeCallbacks(
                onCodeSent: x => verification.OnCodeSent(x.VerificationId, x.forceResendingToken),
                onVerificationCompleted: verification.OnVerificationCompleted,
                onVerificationFailed: exception =>
                    verification.OnVerificationFailed(FirebaseAuthExceptionFactory.Create(exception)),
                onCodeAutoRetrievalTimeOut: verification.OnCodeAutoRetrievalTimeOut
            );
            var options = PhoneAuthOptions
                .NewBuilder()
                .SetPhoneNumber(phoneNumber)
                .SetTimeout(Long.ValueOf(60), TimeUnit.Seconds!)
                .SetActivity(activity)
                .SetCallbacks(callbacks);
            if(forceResendingToken is not null) {
                options.SetForceResendingToken(forceResendingToken);
            }
            PhoneAuthProvider.VerifyPhoneNumber(options.Build());
        }, callOrder);
    }

    /// <summary>
    /// Call this before <paramref name="credential"/> is passed to the native SDK for sign-in or link.
    /// </summary>
    internal void OnCredentialUsed(AuthCredential credential)
    {
        if(credential is PhoneAuthCredential) {
            _verifications.OnCredentialUsed();
        }
    }

    public Task<PhoneAuthCredential> GetCredentialAsync(string verificationCode)
    {
        return Task.FromResult(
            _verifications.GetCredential(verificationCode, PhoneAuthProvider.GetCredential)
        );
    }
}