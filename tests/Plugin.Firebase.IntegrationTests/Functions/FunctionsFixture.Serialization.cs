using System.Text.Json;
using Plugin.Firebase.Functions;

namespace Plugin.Firebase.IntegrationTests.Functions;

public sealed partial class FunctionsFixture
{
    [Fact]
    public async Task returns_json_text_for_the_caller_to_parse()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("convertToLeet");
        var result = await callable.CallAsync(new Dictionary<string, object?> { ["input_value"] = 123 });

        using var json = JsonDocument.Parse(Assert.IsType<string>(result));
        Assert.Equal(123, json.RootElement.GetProperty("input_value").GetInt64());
        Assert.Equal(1337, json.RootElement.GetProperty("output_value").GetInt64());
    }

    [Fact]
    public async Task returns_native_maps_and_lists()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("returnObjectPayload");
        var result = await callable.CallAsync(new Dictionary<string, object?> { ["input_value"] = 123 });

        var response = Assert.IsAssignableFrom<IDictionary<string, object?>>(result);
        Assert.Equal(123L, response["input_value"]);
        Assert.Equal(1337L, response["output_value"]);
        Assert.Equal("object response", response["message"]);
        Assert.Equal(true, response["is_valid"]);
        var nested = Assert.IsAssignableFrom<IDictionary<string, object?>>(response["nested"]);
        Assert.Equal("nested response", nested["name"]);
        Assert.Equal(2L, nested["count"]);
        FunctionsAssertions.ArrayItems(response["items"]);
        Assert.Equal(new object[] { "alpha", "beta" }, Assert.IsAssignableFrom<IList<object?>>(response["tags"]));
        Assert.Equal(new object[] { 3L, 5L, 8L }, Assert.IsAssignableFrom<IList<object?>>(response["scores"]));
    }

    [Fact]
    public async Task returns_a_native_array_without_request_data()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("returnArrayPayload");

        FunctionsAssertions.ArrayItems(await callable.CallAsync());
    }

    [Theory]
    [InlineData("returnStringPayload", "callable-string")]
    [InlineData("returnEscapedStringPayload", "escaped \"quote\" and backslash \\\\ path")]
    [InlineData("returnNumberPayload", 42L)]
    [InlineData("returnBooleanPayload", true)]
    [InlineData("returnNullPayload", null)]
    public async Task returns_native_scalar_values(string function, object? expected)
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable(function);

        Assert.Equal(expected, await callable.CallAsync());
    }

    [EmulatorBackendFact]
    public async Task preserves_a_wrapped_unsigned_integer_at_the_signed_limit()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("returnWrappedUInt64");
        var result = await callable.CallAsync("9223372036854775807");

        var fields = Assert.IsAssignableFrom<IDictionary<string, object?>>(result);
        Assert.Equal(long.MaxValue, Assert.IsType<long>(fields["count"]));
    }

    [EmulatorBackendFact]
    public async Task preserves_quotes_and_escapes_in_a_json_string_literal()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("returnJsonStringLiteralPayload");

        Assert.Equal("\"escaped \\\"quote\\\" and backslash \\\\ path\"", await callable.CallAsync());
    }
}