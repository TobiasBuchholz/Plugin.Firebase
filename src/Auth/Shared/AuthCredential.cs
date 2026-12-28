using System.Runtime.Versioning;

namespace Plugin.Firebase.Auth;

/// <summary>
/// Holds a native Firebase Auth credential, so that shared code can sign in, link and reauthenticate with it.
/// </summary>
/// <remarks>
/// Get one from <see cref="EmailAuthProvider"/> or <see cref="PhoneAuthProvider"/>. In platform code, the
/// <c>ToAbstract()</c> extension method wraps a native credential, for example one built with a token from the Google,
/// Facebook or Apple sign-in SDK, and <c>ToNative()</c> returns the native credential. Both are in
/// <c>Plugin.Firebase.Auth.Platforms.Android.Extensions</c> and <c>Plugin.Firebase.Auth.Platforms.iOS.Extensions</c>.
/// </remarks>
public sealed class AuthCredential
{
    internal AuthCredential(object native, string provider, string? signInMethod = null)
    {
        Native = native;
        Provider = provider;
#pragma warning disable CA1416 // null on iOS
        SignInMethod = signInMethod;
#pragma warning restore CA1416
    }

    /// <summary>
    /// The native credential: a <c>Firebase.Auth.AuthCredential</c> of the platform's binding.
    /// </summary>
    internal object Native { get; }

    /// <summary>
    /// The ID of the identity provider the credential is for, such as <c>password</c> or <c>phone</c>.
    /// </summary>
    public string Provider { get; }

    /// <summary>
    /// The sign-in method the credential is for, such as <c>password</c> or <c>emailLink</c>. <c>null</c> on iOS, where
    /// the native credential has no such member.
    /// </summary>
    [SupportedOSPlatform("android")]
    public string? SignInMethod { get; }
}
