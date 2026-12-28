using Plugin.Firebase.Auth;
using Plugin.Firebase.Functions;

namespace Plugin.Firebase.IntegrationTests.Functions;

public sealed partial class FunctionsFixture
{
    [Fact]
    public async Task exposes_unauthenticated_callable_context()
    {
        await CrossFirebaseAuth.Current.SignOutAsync();

        var result = await CrossFirebaseFunctions.Current
            .GetHttpsCallable("echoAuthContext")
            .CallAsync(new Dictionary<string, object?> { ["input_value"] = 321 });

        var response = Assert.IsAssignableFrom<IDictionary<string, object?>>(result);

        Assert.False(Assert.IsType<bool>(response["has_auth"]));
        Assert.Null(response["uid"]);
        Assert.Null(response["token_email"]);
        Assert.Equal(321L, response["input_value"]);
    }


    [Fact]
    public async Task exposes_authenticated_callable_context()
    {
        var auth = CrossFirebaseAuth.Current;
        var email = IntegrationTestData.UniqueEmail("functions-auth-context");

        await using var user = await AuthTestUserScope.CreateWithEmailAndPasswordAsync(auth, email);
        var result = await CrossFirebaseFunctions.Current
            .GetHttpsCallable("echoAuthContext")
            .CallAsync(new Dictionary<string, object?> { ["input_value"] = 654 });

        var response = Assert.IsAssignableFrom<IDictionary<string, object?>>(result);

        Assert.True(Assert.IsType<bool>(response["has_auth"]));
        Assert.Equal(user.User.Uid, response["uid"]);
        Assert.Equal(email, response["token_email"]);
        Assert.Equal(654L, response["input_value"]);
    }

}