using Firebase.Auth;
using NativeAuthCredential = Firebase.Auth.AuthCredential;
using NativeEmailAuthProvider = Firebase.Auth.EmailAuthProvider;

namespace Plugin.Firebase.Auth.Platforms.Android.Email;

public sealed class EmailAuth
{
    public Task<NativeAuthCredential> GetCredentialAsync(string email, string password)
    {
        return Task.FromResult(NativeEmailAuthProvider.GetCredential(email, password));
    }

    public async Task<IFirebaseUser> CreateUserAsync(string email, string password)
    {
        var result = await FirebaseAuth.Instance.CreateUserWithEmailAndPasswordAsync(
            email,
            password
        );
        return new FirebaseUserWrapper(result.User!);
    }
}