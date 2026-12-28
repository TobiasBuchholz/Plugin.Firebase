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
    public async Task returns_null_for_native_null_response_after_another_null_wrapper_is_created()
    {
        await AssertReturnsNullAsync();

        // new NSNull() registers another managed object for the native singleton, as writing a null field to
        // Firestore does, so the next response is not the same managed object as NSNull.Null
        using var otherNull = new NSNull();

        await AssertReturnsNullAsync();
    }

    private static async Task AssertReturnsNullAsync()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("returnNullPayload");

        Assert.Null(await callable.CallAsync());
    }
}