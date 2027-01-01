using Plugin.Firebase.Auth;

namespace Plugin.Firebase.UnitTests.Auth;

public sealed class AuthCredentialTests
{
    [Fact]
    public void holds_native_credential_and_its_values()
    {
        var native = new object();

        var sut = new AuthCredential(native, "password", "emailLink");

        Assert.Same(native, sut.Native);
        Assert.Equal("password", sut.Provider);
#pragma warning disable CA1416
        Assert.Equal("emailLink", sut.SignInMethod);
#pragma warning restore CA1416
    }

    [Fact]
    public void sign_in_method_is_null_when_native_has_none()
    {
        var sut = new AuthCredential(new object(), "password");

#pragma warning disable CA1416
        Assert.Null(sut.SignInMethod);
#pragma warning restore CA1416
    }

    [Fact]
    public void provider_factories_throw_in_reference_assembly()
    {
        Assert.Throws<NotImplementedException>(() => EmailAuthProvider.GetCredential("ada@test.com", "123456"));
        Assert.Throws<NotImplementedException>(() => EmailAuthProvider.GetCredentialWithLink("ada@test.com", "https://link"));
        Assert.Throws<NotImplementedException>(() => PhoneAuthProvider.GetCredential("id", "123456"));
    }
}
