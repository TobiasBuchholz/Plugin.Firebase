using Plugin.Firebase.Functions;
using NSNull = Foundation.NSNull;

namespace Plugin.Firebase.IntegrationTests.Functions;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.Functions)]
[Preserve(AllMembers = true)]
public sealed class FunctionsIosFixture
{
    [EmulatorBackendIosFact]
    public async Task rejects_a_wrapped_unsigned_integer_that_would_round_as_a_double()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("returnWrappedUInt64");

        // 2^63 + 1 would round down to 2^63 as a double.
        await Assert.ThrowsAsync<OverflowException>(() => callable.CallAsync("9223372036854775809"));
    }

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