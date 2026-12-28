using Plugin.Firebase.Functions;

namespace Plugin.Firebase.IntegrationTests.Functions;

public sealed partial class FunctionsFixture
{
    [Theory]
    [InlineData("hello")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("42")]
    [InlineData("\"hello\"")]
    [InlineData("{\"key\":\"value\"}")]
    [InlineData("[1,2,3]")]
    [InlineData("  padded text  ")]
    [InlineData("")]
    [InlineData("line\nbreak \"quoted\" é \\ slash")]
    public async Task preserves_literal_strings_in_both_directions(string text)
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("echoRequestData");

        Assert.Equal(text, await callable.CallAsync(text));
    }

    [Fact]
    public async Task sends_null_when_data_is_omitted_or_null()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("echoRequestData");

        Assert.Null(await callable.CallAsync());
        Assert.Null(await callable.CallAsync(null));
    }

    [Fact]
    public async Task sends_scalar_values()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("echoRequestData");

        Assert.Equal(42L, await callable.CallAsync(42));
        Assert.Equal(9_007_199_254_740_991L, await callable.CallAsync(9_007_199_254_740_991L));
        Assert.Equal(42.5, await callable.CallAsync(42.5));
        Assert.Equal(true, await callable.CallAsync(true));
    }

    [Fact]
    public async Task keeps_numbers_distinct_from_booleans_in_lists()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("echoRequestData");
        var values = new List<object?> {
            false, true, 0, 1, (sbyte) -2, (byte) 3, (short) -4, (ushort) 5,
            uint.MaxValue, -6L, 7UL, 1.5f, -2.25, "null", null
        };

        var result = Assert.IsAssignableFrom<IList<object?>>(await callable.CallAsync(values));

        Assert.Equal(new object?[] {
            false, true, 0L, 1L, -2L, 3L, -4L, 5L, 4_294_967_295L, -6L, 7L, 1.5, -2.25, "null", null
        }, result);
    }

    [Fact]
    public async Task preserves_nested_nulls_and_collection_shapes()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("echoRequestData");
        var shared = new Dictionary<string, int?> { ["b"] = null };
        var request = new Dictionary<string, object?> {
            ["a"] = null,
            ["inner"] = shared,
            ["items"] = new object?[] { null, shared, new[] { "text" } },
            ["empty_map"] = new Dictionary<string, int>(),
            ["empty_list"] = Array.Empty<int>()
        };

        var result = Assert.IsAssignableFrom<IDictionary<string, object?>>(await callable.CallAsync(request));

        Assert.Null(result["a"]);
        Assert.Null(Assert.IsAssignableFrom<IDictionary<string, object?>>(result["inner"])["b"]);
        var items = Assert.IsAssignableFrom<IList<object?>>(result["items"]);
        Assert.Null(items[0]);
        Assert.Null(Assert.IsAssignableFrom<IDictionary<string, object?>>(items[1])["b"]);
        Assert.Equal("text", Assert.Single(Assert.IsAssignableFrom<IList<object?>>(items[2])));
        Assert.Empty(Assert.IsAssignableFrom<IDictionary<string, object?>>(result["empty_map"]));
        Assert.Empty(Assert.IsAssignableFrom<IList<object?>>(result["empty_list"]));
    }

    [Fact]
    public async Task rejects_unsupported_values_before_calling_the_function()
    {
        var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("doesNotExist");
        var cycle = new List<object?>();
        cycle.Add(cycle);

        foreach(var value in new object[] {
            new { Name = "model" }, new Dictionary<int, string> { [1] = "value" },
            ulong.MaxValue, double.NaN, float.PositiveInfinity, 1m, 'a', new int[1, 1], cycle
        }) {
            await Assert.ThrowsAsync<ArgumentException>(() => callable.CallAsync(new[] { value }));
        }
    }
}