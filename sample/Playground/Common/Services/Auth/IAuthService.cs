using Plugin.Firebase.Auth;

namespace Playground.Common.Services.Auth;

public interface IAuthService
{
    IObservable<Unit> SignAnonymously();
    IObservable<Unit> SignInWithEmailAndPassword(string email, string password);
    IObservable<Unit> SendSignInLink(string toEmail);
    IObservable<Unit> SignInWithEmailLink(string email, string link);
    IObservable<PhoneVerificationResult> VerifyPhoneNumber(string phoneNumber);
    IObservable<Unit> SignInWithCredential(AuthCredential credential);
    IObservable<Unit> LinkWithEmailAndPassword(string email, string password);
    IObservable<Unit> LinkWithCredential(AuthCredential credential);
    IObservable<Unit> UnlinkProvider(string providerId);
    IObservable<Unit> SignOut();
    IObservable<Unit> SendPasswordResetEmail();

    bool IsSignInWithEmailLink(string link);
    IFirebaseUser CurrentUser { get; }

    IObservable<IFirebaseUser> CurrentUserTicks { get; }
    IObservable<bool> IsSignedInTicks { get; }
    IObservable<bool> IsSignInRunningTicks { get; }
}