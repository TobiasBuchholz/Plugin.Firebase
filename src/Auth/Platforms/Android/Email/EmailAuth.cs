using Firebase.Auth;
using Plugin.Firebase.Auth.Platforms.Android.Extensions;

namespace Plugin.Firebase.Auth.Platforms.Android.Email;

public sealed class EmailAuth
{
    public async Task<AuthResult> CreateUserAsync(string email, string password)
    {
        var result = await FirebaseAuth.Instance.CreateUserWithEmailAndPasswordAsync(
            email,
            password
        );
        return result.ToAbstract();
    }
}