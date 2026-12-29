using Plugin.Firebase.Auth;

namespace Plugin.Firebase.UnitTests.Auth;

public sealed class AuthResultTests
{
    [Fact]
    public void holds_values()
    {
        var profile = new Dictionary<string, object?> { ["login"] = "bruce", ["company"] = null };
        var info = new AdditionalUserInfo(true, "github.com", profile, "bruce");
        var credential = new AuthCredential(new object(), "github.com");

        var sut = new AuthResult(null, info, credential);

        Assert.Null(sut.User);
        Assert.Same(info, sut.AdditionalUserInfo);
        Assert.Same(credential, sut.Credential);
        Assert.True(info.IsNewUser);
        Assert.Equal("github.com", info.ProviderId);
        Assert.Same(profile, info.Profile);
        Assert.Equal("bruce", info.Username);
    }

    [Fact]
    public void optional_values_are_null_by_default()
    {
        var sut = new AuthResult(null);
        var info = new AdditionalUserInfo(false);

        Assert.Null(sut.AdditionalUserInfo);
        Assert.Null(sut.Credential);
        Assert.False(info.IsNewUser);
        Assert.Null(info.ProviderId);
        Assert.Null(info.Profile);
        Assert.Null(info.Username);
    }
}
