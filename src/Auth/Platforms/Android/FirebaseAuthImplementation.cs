using Android.Gms.Extensions;
using Firebase.Auth;
using Plugin.Firebase.Auth.Platforms.Android.Email;
using Plugin.Firebase.Auth.Platforms.Android.Extensions;
using Plugin.Firebase.Auth.Platforms.Android.PhoneNumber;
using Plugin.Firebase.Core;
using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Core.Platforms.Android;
using CrossActionCodeSettings = Plugin.Firebase.Auth.ActionCodeSettings;

namespace Plugin.Firebase.Auth;

public sealed class FirebaseAuthImplementation : DisposableBase, IFirebaseAuth
{
    private readonly FirebaseAuth _firebaseAuth;
    private readonly EmailAuth _emailAuth;
    private readonly PhoneNumberAuth _phoneNumberAuth;

    public FirebaseAuthImplementation()
    {
        _firebaseAuth = FirebaseAuth.Instance;
        _emailAuth = new EmailAuth();
        _phoneNumberAuth = new PhoneNumberAuth();

        // apply the default app language for sending emails 
        _firebaseAuth.UseAppLanguage();
    }

    public async Task VerifyPhoneNumberAsync(string phoneNumber)
    {
        // The activity is looked up on the main thread when the verification starts. It isn't captured here: this await
        // lasts until the verification ends, which can be minutes after the activity stopped.
        await FirebaseAuthExceptionFactory.Wrap(
            () => _phoneNumberAuth.VerifyPhoneNumberAsync(GetActivity, phoneNumber)
        );
    }

    /// <inheritdoc/>
    public PhoneAuthProvider.ForceResendingToken? GetForceResendingToken(string phoneNumber)
    {
        return _phoneNumberAuth.GetForceResendingToken(phoneNumber);
    }

    /// <inheritdoc/>
    public async Task VerifyPhoneNumberAsync(
        string phoneNumber,
        PhoneAuthProvider.ForceResendingToken forceResendingToken)
    {
        ArgumentNullException.ThrowIfNull(forceResendingToken);
        await FirebaseAuthExceptionFactory.Wrap(
            () => _phoneNumberAuth.VerifyPhoneNumberAsync(GetActivity, phoneNumber, forceResendingToken)
        );
    }

    private static Activity GetActivity()
    {
        var activityLocator = CrossFirebase.ActivityLocator;
        if(activityLocator is null) {
            throw new InvalidOperationException("ActivityLocator is null.");
        }
        return activityLocator() ?? throw new InvalidOperationException("Activity is null.");
    }

    public async Task<IFirebaseUser> SignInWithCustomTokenAsync(string token)
    {
        var authResult = await FirebaseAuthExceptionFactory.Wrap(
            () => _firebaseAuth.SignInWithCustomTokenAsync(token)
        );
        return FirebaseAuthInvariant.EnsureNotNull(
            authResult.User,
            "Firebase Auth returned a null user after sign-in with a custom token."
        ).ToAbstract(authResult.AdditionalUserInfo);
    }

    public async Task<IFirebaseUser> SignInWithPhoneNumberVerificationCodeAsync(string verificationCode)
    {
        var credential = await _phoneNumberAuth.GetCredentialAsync(verificationCode);
        return await SignInWithCredentialAsync(credential);
    }

    /// <inheritdoc/>
    public async Task<IFirebaseUser> SignInWithCredentialAsync(AuthCredential credential)
    {
        var authResult = await FirebaseAuthExceptionFactory.Wrap(
            () => _firebaseAuth.SignInWithCredentialAsync(credential)
        );
        return FirebaseAuthInvariant.EnsureNotNull(
            authResult.User,
            "Firebase Auth returned a null user after sign-in with a credential."
        ).ToAbstract(authResult.AdditionalUserInfo);
    }

    public async Task<IFirebaseUser> SignInWithEmailAndPasswordAsync(string email, string password)
    {
        var credential = await _emailAuth.GetCredentialAsync(email, password);
        return await SignInWithCredentialAsync(credential);
    }

    public Task<IFirebaseUser> CreateUserAsync(string email, string password)
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _emailAuth.CreateUserAsync(email, password));
    }

    public async Task<IFirebaseUser> SignInWithEmailLinkAsync(string email, string link)
    {
        await FirebaseAuthExceptionFactory.Wrap(async () => {
            await _firebaseAuth.SignInWithEmailLink(email, link);
        });
        return FirebaseAuthInvariant.EnsureNotNull(
            _firebaseAuth.CurrentUser,
            "Firebase Auth returned a null current user after email-link sign-in."
        ).ToAbstract();
    }

    public async Task<IFirebaseUser> SignInAnonymouslyAsync()
    {
        var authResult = await FirebaseAuthExceptionFactory.Wrap(
            () => _firebaseAuth.SignInAnonymouslyAsync()
        );
        return FirebaseAuthInvariant.EnsureNotNull(
            authResult.User,
            "Firebase Auth returned a null user after anonymous sign-in."
        ).ToAbstract(authResult.AdditionalUserInfo);
    }

    public async Task<IFirebaseUser> LinkWithPhoneNumberVerificationCodeAsync(string verificationCode)
    {
        var credential = await _phoneNumberAuth.GetCredentialAsync(verificationCode);
        return await LinkWithCredentialAsync(credential);
    }

    /// <inheritdoc/>
    public async Task<IFirebaseUser> LinkWithCredentialAsync(AuthCredential credential)
    {
        var currentUser = _firebaseAuth.CurrentUser;
        if(currentUser is null) {
            throw new FirebaseException("CurrentUser is null. You need to be logged in to use this feature.");
        }

        var authResult = await FirebaseAuthExceptionFactory.Wrap(
            () => currentUser.LinkWithCredentialAsync(credential)
        );
        return FirebaseAuthInvariant.EnsureNotNull(
            authResult.User,
            "Firebase Auth returned a null user after linking a credential."
        ).ToAbstract(authResult.AdditionalUserInfo);
    }

    public async Task<IFirebaseUser> LinkWithEmailAndPasswordAsync(string email, string password)
    {
        var credential = await _emailAuth.GetCredentialAsync(email, password);
        return await LinkWithCredentialAsync(credential);
    }

    public async Task SendSignInLink(string toEmail, CrossActionCodeSettings actionCodeSettings)
    {
        var nativeActionCodeSettings = actionCodeSettings.ToNative();
        if(nativeActionCodeSettings is null) {
            throw new InvalidOperationException("ActionCodeSettings.ToNative() returned null.");
        }

        await FirebaseAuthExceptionFactory.Wrap(async () => {
            await _firebaseAuth.SendSignInLinkToEmail(toEmail, nativeActionCodeSettings);
        });
    }

    public Task SignOutAsync()
    {
        try {
            _firebaseAuth.SignOut();
            return Task.CompletedTask;
        } catch(Exception e) when(FirebaseAuthExceptionFactory.IsNativeAuthException(e)) {
            throw FirebaseAuthExceptionFactory.Create(e);
        }
    }

    public bool IsSignInWithEmailLink(string link)
    {
        try {
            return _firebaseAuth.IsSignInWithEmailLink(link);
        } catch(Exception e) when(FirebaseAuthExceptionFactory.IsNativeAuthException(e)) {
            throw FirebaseAuthExceptionFactory.Create(e);
        }
    }

    public Task SendPasswordResetEmailAsync()
    {
        var currentUser = _firebaseAuth.CurrentUser;
        if(currentUser is null) {
            throw new FirebaseException("CurrentUser is null. You need to be logged in to use this feature.");
        }

        var email = currentUser.Email;
        if(email is null) {
            throw new FirebaseException("CurrentUser.Email is null.");
        }

        return FirebaseAuthExceptionFactory.Wrap(() => _firebaseAuth.SendPasswordResetEmailAsync(email));
    }

    public Task SendPasswordResetEmailAsync(string email)
    {
        return FirebaseAuthExceptionFactory.Wrap(() => _firebaseAuth.SendPasswordResetEmailAsync(email));
    }

    [Obsolete("Use CurrentUser.ReloadAsync() after checking CurrentUser is not null.")]
    public async Task ReloadCurrentUserAsync()
    {
        var currentUser = _firebaseAuth.CurrentUser;
        if(currentUser is null) {
            throw new FirebaseException(
                "CurrentUser is null. You need to be logged in to use this feature."
            );
        }

        await FirebaseAuthExceptionFactory.Wrap(() => currentUser.ReloadAsync());
    }

    public string? LanguageCode {
        set => _firebaseAuth.LanguageCode = value;
    }

    public void UseAppLanguage()
    {
        _firebaseAuth.UseAppLanguage();
    }

    public void UseEmulator(string host, int port)
    {
        _firebaseAuth.UseEmulator(host, port);
    }

    public IDisposable AddAuthStateListener(Action<IFirebaseAuth> listener)
    {
        var authStateListener = new AuthStateListener(_ => listener.Invoke(this));
        _firebaseAuth.AddAuthStateListener(authStateListener);
        return new DisposableWithAction(() => _firebaseAuth.RemoveAuthStateListener(authStateListener));
    }

    public IFirebaseUser? CurrentUser => _firebaseAuth.CurrentUser?.ToAbstract();

    private class AuthStateListener : Java.Lang.Object, FirebaseAuth.IAuthStateListener
    {
        private readonly Action<FirebaseAuth> _onAuthStateChanged;

        public AuthStateListener(Action<FirebaseAuth> onAuthStateChanged)
        {
            _onAuthStateChanged = onAuthStateChanged;
        }

        public void OnAuthStateChanged(FirebaseAuth auth)
        {
            _onAuthStateChanged.Invoke(auth);
        }
    }
}