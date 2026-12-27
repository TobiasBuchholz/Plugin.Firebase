using System.Text.Json;
using Plugin.Firebase.Functions;
using NSNull = Foundation.NSNull;

namespace Plugin.Firebase.IntegrationTests.Functions;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.Functions)]
[Preserve(AllMembers = true)]
public sealed class FunctionsIosFixture
{
    [IosFact]
    public async Task returns_default_for_native_null_response_after_another_null_wrapper_is_created()
    {
        await AssertReturnsDefaultForNullAsync();

        // new NSNull() registers another managed object for the native singleton, as writing a null field to
        // Firestore does, so the next response is not the same managed object as NSNull.Null
        using var otherNull = new NSNull();

        await AssertReturnsDefaultForNullAsync();
    }

    private static async Task AssertReturnsDefaultForNullAsync()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("returnNullPayload");

        Assert.Null(await callable.CallAsync<string>());
        Assert.Equal(0, await callable.CallAsync<long>());
        Assert.Equal(JsonValueKind.Undefined, (await callable.CallAsync<JsonElement>()).ValueKind);
    }
}