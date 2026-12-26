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

            // Registered first, so a stop during the native call isn't missed. No lambda in here may capture the activity:
            // the callbacks and the continuation can outlive it.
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
        });
    }

    public Task<PhoneAuthCredential> GetCredentialAsync(string verificationCode)
    {
        return Task.FromResult(
            _verifications.GetCredential(verificationCode, PhoneAuthProvider.GetCredential)
        );
    }
}