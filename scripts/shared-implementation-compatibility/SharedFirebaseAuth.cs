using Plugin.Firebase.Auth;

namespace SharedImplementationCompatibility;

/// <summary>
/// Implements every member of <c>IFirebaseAuth</c> that exists for net10.0. Platform-only members can't be added here;
/// they need a default body in the interface.
/// </summary>
public sealed class SharedFirebaseAuth : IFirebaseAuth
{
    public Task VerifyPhoneNumberAsync(string phoneNumber) => throw new NotImplementedException();
    public Task<IFirebaseUser> CreateUserAsync(string email, string password) => throw new NotImplementedException();
    public Task<IFirebaseUser> SignInWithCustomTokenAsync(string token) => throw new NotImplementedException();
    public Task<IFirebaseUser> SignInWithPhoneNumberVerificationCodeAsync(string verificationCode) => throw new NotImplementedException();
    public Task<IFirebaseUser> SignInWithEmailAndPasswordAsync(string email, string password) => throw new NotImplementedException();
    public Task<IFirebaseUser> SignInWithEmailLinkAsync(string email, string link) => throw new NotImplementedException();
    public Task<IFirebaseUser> SignInAnonymouslyAsync() => throw new NotImplementedException();
    public Task<IFirebaseUser> LinkWithPhoneNumberVerificationCodeAsync(string verificationCode) => throw new NotImplementedException();
    public Task<IFirebaseUser> LinkWithEmailAndPasswordAsync(string email, string password) => throw new NotImplementedException();
    public Task SendSignInLink(string toEmail, ActionCodeSettings actionCodeSettings) => throw new NotImplementedException();
    public Task SignOutAsync() => throw new NotImplementedException();
    public bool IsSignInWithEmailLink(string link) => throw new NotImplementedException();
    public Task SendPasswordResetEmailAsync() => throw new NotImplementedException();
    public Task SendPasswordResetEmailAsync(string email) => throw new NotImplementedException();
    public Task ReloadCurrentUserAsync() => throw new NotImplementedException();
    public string? LanguageCode { set => throw new NotImplementedException(); }
    public void UseAppLanguage() => throw new NotImplementedException();
    public void UseEmulator(string host, int port) => throw new NotImplementedException();
    public IDisposable AddAuthStateListener(Action<IFirebaseAuth> listener) => throw new NotImplementedException();
    public IFirebaseUser? CurrentUser => throw new NotImplementedException();
    public void Dispose() => throw new NotImplementedException();
}