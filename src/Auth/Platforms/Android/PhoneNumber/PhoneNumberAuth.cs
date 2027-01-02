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
        var callOrder = _verifications.NextCallOrder();
        return StartOnMainThread(() => Start(activity, phoneNumber, callOrder));
    }

    /// <summary>
    /// Starts the verification on the main thread, where the native SDK delivers its callbacks and Android reports
    /// activity stops. <paramref name="getActivity"/> runs there too, so a call from another thread uses the activity
    /// that is current when the verification starts. Calls keep the order in which they were made: one that is still
    /// waiting for the main thread doesn't replace a later call that has already started there, and doesn't look up
    /// the activity either.
    /// </summary>
    internal Task VerifyPhoneNumberAsync(Func<Activity> getActivity, string phoneNumber)
    {
        var callOrder = _verifications.NextCallOrder();
        return StartOnMainThread(() => {
            if(_verifications.GetTaskIfSuperseded(phoneNumber, callOrder) is { } superseded) {
                return superseded;
            }

            // The app supplies the locator. Only Firebase failures belong in the Auth exception wrapper.
            var activity = getActivity();
            return FirebaseAuthExceptionFactory.WrapCall(() => Start(activity, phoneNumber, callOrder));
        });
    }

    /// <summary>
    /// Runs <paramref name="start"/> now if the caller is on the main thread, otherwise posts it there without waiting.
    /// </summary>
    internal static Task StartOnMainThread(Func<Task> start)
    {
        var mainLooper = Looper.MainLooper!;
        return CallbackThreadStart.Run(
            // Looper.IsCurrentThread needs API 23
            isOnCallbackThread: mainLooper.Equals(Looper.MyLooper()),
            post: new Handler(mainLooper).Post,
            start
        );
    }

    private Task Start(Activity activity, string phoneNumber, long callOrder)
    {
        return _verifications.Start(phoneNumber, activity, (request, resendToken) => {
            // each native call gets its own callbacks, bound to its request
            var callbacks = new PhoneVerificationStateChangeCallbacks(
                onCodeSent: x => request.OnCodeSent(x.VerificationId, x.forceResendingToken),
                onVerificationCompleted: request.OnVerificationCompleted,
                onVerificationFailed: exception =>
                    request.OnVerificationFailed(FirebaseAuthExceptionFactory.Create(exception)),
                onCodeAutoRetrievalTimeOut: request.OnCodeAutoRetrievalTimeOut
            );
            var options = PhoneAuthOptions
                .NewBuilder()
                .SetPhoneNumber(phoneNumber)
                .SetTimeout(Long.ValueOf(60), TimeUnit.Seconds!)
                .SetActivity(activity)
                .SetCallbacks(callbacks);
            if(resendToken is not null) {
                // With a resend token, native skips its per-number session reuse and starts a new verification. The
                // tracker only passes it for a new request, not when it repeats the native call of a pending one.
                options.SetForceResendingToken(resendToken);
            }

            // Registered before the native call, on the main thread, which also reports the stops: no stop can fall
            // between registering and the end of this call. No lambda in here may capture the activity: the callbacks
            // and the continuation can outlive it.
            var stopListener = new ActivityStopListener(activity, request.OnHostStopped);
            stopListener.Register();
            try {
                PhoneAuthProvider.VerifyPhoneNumber(options.Build());
            } catch {
                stopListener.Unregister();
                throw;
            }
            request.Task.ContinueWith(
                static (_, listener) => ((ActivityStopListener) listener!).Unregister(),
                stopListener,
                TaskScheduler.Default
            );
        }, callOrder);
    }

    public Task<PhoneAuthCredential> GetCredentialAsync(string verificationCode)
    {
        return Task.FromResult(
            _verifications.GetCredential(verificationCode, PhoneAuthProvider.GetCredential)
        );
    }
}